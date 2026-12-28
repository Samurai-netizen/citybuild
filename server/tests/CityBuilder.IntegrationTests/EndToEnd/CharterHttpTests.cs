using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Audit;
using CityBuilder.Application.Cities;
using CityBuilder.IntegrationTests.Content;
using CityBuilder.IntegrationTests.Golden;
using CityBuilder.IntegrationTests.Persistence;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.EndToEnd;

/// <summary>
/// The M1-02 acceptance over HTTP: the scripted player of <see cref="CharterPlayer"/> plays the server's Era I content (the default
/// <c>Content:FilePath</c>) through the real API and PostgreSQL with a fake clock, from the first login to the Town Charter. Every act is
/// accepted, the stored city at the end is the engine's, the era's whole tree is complete, every goal of the Chronicle's chapters 1 to 5 is
/// completed and its reward claimed once (M1-04; all five chapters since M1-06), and the ledger auditor finds no mismatch. The script is
/// played for the stored city's order seed, since the player fulfils the merchants' cards. The player logs in again before its token
/// expires (12 hours).
/// </summary>
/// <param name="server">The run's PostgreSQL server; the test gets a fresh database on it.</param>
[Trait("Category", "Integration")]
public sealed class CharterHttpTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The player's display name; logging in again with it finds the same player.</summary>
    private const string _name = "charter";

    /// <summary>How long the player uses one login before it logs in again: well inside the token's 15-minute default lifetime.</summary>
    private const long _loginSeconds = 10 * 60;

    /// <summary>
    /// The player sends the script over HTTP: each act answers 200; at the end the stored city equals the engine's, the Town Charter and
    /// every other node of the era are complete, chapters 1 to 5 are finished and their rewards paid once, and the city's ledger reconciles.
    /// </summary>
    /// <returns>A task that completes when the run is checked.</returns>
    [Fact]
    public async Task Play_CharterScriptOverHttp_FinishesChaptersOneToFiveWithTheEnginesCity()
    {
        await using WebApplicationFactory<Program> live = Factory.WithWebHostBuilder(host => host.UseSetting("Content:FilePath", ContentFiles.RealEra1ContentPath));
        GoldenHttpPlayer player = await GoldenHttpPlayer.LoginAsync(live, _name);
        try
        {
            Guid cityId = (await LoadAsync(live, player.PlayerId)).CityId;
            (IReadOnlyList<(long Time, LoopAct[] Acts)> script, CityState engine) =
                CharterPlayer.PlayFor(OrderSeed.Of(cityId), PostgresApiFactory.Start.ToUnixTimeSeconds());
            long clock = 0;
            long loggedInAt = 0;
            foreach ((long time, LoopAct[] acts) in script)
            {
                Factory.Clock.Advance(TimeSpan.FromSeconds(time - clock));
                clock = time;
                if (time - loggedInAt >= _loginSeconds)
                {
                    player.Dispose();
                    player = await GoldenHttpPlayer.LoginAsync(live, _name);
                    loggedInAt = time;
                }

                foreach (LoopAct act in acts)
                {
                    (string command, object payload) = EraOneLoop.Request(act, Guid.NewGuid());
                    (HttpStatusCode status, JsonNode? body) = await player.SendAsync(command, payload);
                    Assert.True(status == HttpStatusCode.OK, $"t={time} {act}: {(int)status} {body?.ToJsonString()}");
                }
            }

            Factory.Clock.Advance(TimeSpan.FromSeconds(engine.Clock - clock));
            if (engine.Clock - loggedInAt >= _loginSeconds)
            {
                player.Dispose();
                player = await GoldenHttpPlayer.LoginAsync(live, _name);
            }

            JsonNode last = await player.GetCityAsync();
            Assert.Contains(CharterPlayer.Charter.Value, last["city"]!["research"]!["completed"]!.AsArray().Select(node => (string)node!));

            CityAggregate stored = await LoadAsync(live, player.PlayerId);
            long second = PostgresApiFactory.Start.ToUnixTimeSeconds() + engine.Clock;
            var expected = new CityAggregate(
                stored.CityId, stored.PlayerId, engine, stored.ResearchCompletedAt, second, stored.StateVersion, CharterPlayer.Content.ContentVersion, second);
            Assert.Equal(SampleCities.Describe(expected), SampleCities.Describe(stored));
            Assert.Equal(engine.Survey.Discovered, stored.State.Survey.Discovered);
            Assert.Equal(CharterPlayer.Content.Research.Select(node => node.Id).Order(), stored.State.CompletedResearch.Order());

            // M1-06 acceptance (from M1-04): every goal of chapters 1 to 5 is completed, the epilogue is open, and each reward is claimed once.
            JsonNode chronicle = last["city"]!["chronicle"]!;
            Assert.Equal(6, (int)chronicle["openChapter"]!);
            GoalDefinition[] goals = [.. CharterPlayer.Content.Chapters.Take(5).SelectMany(chapter => chapter.Goals)];
            long purse = (long)last["city"]!["purse"]!;
            long rewards = 0;
            var decorations = engine.OwnedDecorations.ToDictionary(pair => pair.Key.Value, pair => pair.Value);
            foreach (GoalDefinition goal in goals)
            {
                (HttpStatusCode status, JsonNode? body) = await player.SendAsync("claim-goal-reward", new { requestId = Guid.NewGuid(), goalId = goal.Id.Value });
                Assert.True(status == HttpStatusCode.OK, $"claim {goal.Id}: {(int)status} {body?.ToJsonString()}");
                rewards += goal.Coins;
                if (goal.Decoration is { } decoration)
                {
                    decorations[decoration.Value] = decorations.GetValueOrDefault(decoration.Value) + 1;
                }

                last = body!;
            }

            Assert.Equal(purse + rewards, (long)last["city"]!["purse"]!);
            Assert.Equal(
                decorations.Where(pair => pair.Value > 0).OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={pair.Value}"),
                last["city"]!["decorations"]!.AsObject().OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => $"{pair.Key}={(long)pair.Value!}"));
            Assert.Equal("Ashby on Lea", (string?)last["city"]!["townName"]);

            await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
            LedgerAuditReport report = await scope.ServiceProvider.GetRequiredService<LedgerAuditor>().AuditAllAsync(TestContext.Current.CancellationToken);
            Assert.Equal(1, report.CitiesAudited);
            Assert.True(report.IsClean, string.Join(Environment.NewLine, report.Mismatches));
        }
        finally
        {
            player.Dispose();
        }
    }
}
