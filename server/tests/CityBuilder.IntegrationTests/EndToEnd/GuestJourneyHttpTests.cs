using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Audit;
using CityBuilder.Application.Cities;
using CityBuilder.Infrastructure.Content;
using CityBuilder.IntegrationTests.Golden;
using CityBuilder.IntegrationTests.Persistence;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.EndToEnd;

/// <summary>Follows a new guest across two API hosts on one isolated PostgreSQL database.</summary>
/// <param name="server">The shared test database server.</param>
[Trait("Category", "Integration")]
public sealed class GuestJourneyHttpTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The guest returns at the end of day ten to collect every reward.</summary>
    private const long _tenDays = 10 * 86400;

    /// <summary>Only successful commands belong in the persisted receipt set.</summary>
    private readonly List<Guid> _requests = [];

    /// <summary>The same guest finds the Charter after restart, claims every goal and reconciles every ledger row.</summary>
    /// <returns>Completes after the database audit.</returns>
    [Fact]
    public async Task Play_TenDaysWithRestart_PreservesCharterClaimsAndReceipts()
    {
        GameContent content = ContentFileLoader.Load(GuestJourneyTests.ContentPath);
        Guid id;
        JsonNode before;
        await using (var first = Host(Factory))
        {
            using GoldenHttpPlayer guest = await GoldenHttpPlayer.GuestAsync(first);
            id = guest.PlayerId;
            CityAggregate starter = await LoadAsync(first, id);
            Assert.Equal(0, starter.State.Clock);
            var (steps, end) = new CharterPlayer(content).Play(OrderSeed.Of(starter.CityId), PostgresApiFactory.Start.ToUnixTimeSeconds(), guest: true);
            Assert.True(end.Clock < _tenDays);
            await ReplayAsync(first, id, steps);
            Factory.Clock.SetUtcNow(PostgresApiFactory.Start.AddSeconds(end.Clock));
            using GoldenHttpPlayer returning = await GoldenHttpPlayer.GuestAsync(first);
            Assert.Equal(id, returning.PlayerId);
            before = await returning.GetCityAsync();
            CityAggregate stored = await LoadAsync(first, id);
            long now = Factory.Clock.GetUtcNow().ToUnixTimeSeconds();
            var expected = new CityAggregate(starter.CityId, id, end, stored.ResearchCompletedAt, now, stored.StateVersion, content.ContentVersion, now);
            Assert.Equal(SampleCities.Describe(expected), SampleCities.Describe(stored));
            Assert.True(stored.State.Chronicle.OrdersFulfilled > 0);
            Assert.Contains(CharterPlayer.Charter.Value, before["city"]!["research"]!["completed"]!.AsArray().Select(node => (string)node!));
        }

        await using var restart = new PostgresApiFactory(Database);
        restart.Clock.SetUtcNow(Factory.Clock.GetUtcNow());
        await using var second = Host(restart);
        using (GoldenHttpPlayer same = await GoldenHttpPlayer.GuestAsync(second))
        {
            Assert.Equal(id, same.PlayerId);
            Assert.True(JsonNode.DeepEquals(before["city"], (await same.GetCityAsync())["city"]));
        }

        restart.Clock.SetUtcNow(PostgresApiFactory.Start.AddSeconds(_tenDays));
        using GoldenHttpPlayer player = await GoldenHttpPlayer.GuestAsync(second);
        Assert.Equal(id, player.PlayerId);
        await ClaimAsync(second, player, content);
        await using var db = Database.CreateContext();
        Guid[] receipts = await db.CommandReceipts.Where(row => row.PlayerId == id)
            .Select(row => row.RequestId).ToArrayAsync(TestContext.Current.CancellationToken);
        Assert.Equal(_requests.Order(), receipts.Order());
        await using AsyncServiceScope scope = second.Services.CreateAsyncScope();
        LedgerAuditReport report = await scope.ServiceProvider.GetRequiredService<LedgerAuditor>().AuditAllAsync(TestContext.Current.CancellationToken);
        Assert.Equal(1, report.CitiesAudited);
        Assert.True(report.IsClean, string.Join(Environment.NewLine, report.Mismatches));
    }

    /// <summary>Uses the frozen rules on both hosts.</summary>
    /// <param name="factory">The host with a controllable clock.</param>
    /// <returns>A configured test host.</returns>
    private static WebApplicationFactory<Program> Host(PostgresApiFactory factory) =>
        // Ten minutes of game time pass per turn, but both guest limiters count wall time.
        factory.WithWebHostBuilder(builder => builder
            .UseSetting("Content:FilePath", GuestJourneyTests.ContentPath)
            .UseSetting("RateLimits:GuestAuth:Limit", "2000")
            .UseSetting("RateLimits:GuestAuthPerDevice:Limit", "2000"));

    /// <summary>Plays only accepted turns, leaving the server idle between visits.</summary>
    /// <param name="host">The first API host.</param>
    /// <param name="id">The original guest.</param>
    /// <param name="steps">The planner's visits.</param>
    /// <returns>Completes on the last command.</returns>
    private async Task ReplayAsync(WebApplicationFactory<Program> host, Guid id, IReadOnlyList<(long Time, LoopAct[] Acts)> steps)
    {
        foreach ((long time, LoopAct[] acts) in steps)
        {
            Factory.Clock.SetUtcNow(PostgresApiFactory.Start.AddSeconds(time));
            using GoldenHttpPlayer player = await GoldenHttpPlayer.GuestAsync(host);
            Assert.Equal(id, player.PlayerId);
            foreach (LoopAct act in acts)
            {
                Guid requestId = Guid.NewGuid();
                var (command, payload) = EraOneLoop.Request(act, requestId);
                var (status, body) = await player.SendAsync(command, payload);
                Assert.True(status == HttpStatusCode.OK, $"t={time} {act}: {(int)status} {body}");
                _requests.Add(requestId);
            }
        }
    }

    /// <summary>Matches the snapshot's reward total to every persisted goal claim.</summary>
    /// <param name="host">The restarted host.</param>
    /// <param name="player">The returning guest.</param>
    /// <param name="content">The frozen reward definitions.</param>
    /// <returns>Completes after checking the stored claims.</returns>
    private async Task ClaimAsync(WebApplicationFactory<Program> host, GoldenHttpPlayer player, GameContent content)
    {
        JsonNode snapshot = await player.GetCityAsync();
        Assert.Equal(6, (int)snapshot["city"]!["chronicle"]!["openChapter"]!);
        long purse = (long)snapshot["city"]!["purse"]!;
        GoalDefinition[] goals = [.. content.Chapters.SelectMany(chapter => chapter.Goals)];
        foreach (GoalDefinition goal in goals)
        {
            Guid requestId = Guid.NewGuid();
            var (status, body) = await player.SendAsync("claim-goal-reward", new { requestId, goalId = goal.Id.Value });
            Assert.Equal(HttpStatusCode.OK, status);
            _requests.Add(requestId);
            purse += goal.Coins;
            Assert.Equal(purse, (long)body!["city"]!["purse"]!);
        }

        CityState state = (await LoadAsync(host, player.PlayerId)).State;
        Assert.Equal(_tenDays, state.Clock);
        Assert.Equal(purse, state.Purse);
        Assert.Equal(goals.Select(goal => goal.Id).Order(), state.Chronicle.Goals.Select(goal => goal.Id).Order());
        Assert.All(state.Chronicle.Goals, goal => Assert.Equal(_tenDays, goal.ClaimedAt));
    }
}
