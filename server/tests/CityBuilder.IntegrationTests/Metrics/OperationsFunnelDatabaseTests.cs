extern alias MetricsTool;

using CityBuilder.Domain.Metrics;
using CityBuilder.Infrastructure.Content;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation.Content;
using MetricsTool::CityBuilder.MetricsReport;
using Microsoft.EntityFrameworkCore;

namespace CityBuilder.IntegrationTests.Metrics;

/// <summary>
/// Operations funnel, retention, and stalls verification (M1-13 part C): populates a real PostgreSQL fixture database with a known
/// cohort of 5 players and asserts that the read-only metrics loader and <see cref="TutorialSummary"/> return the exact hand-computed
/// counts for registered players, every Chapter 1 tutorial goal, Chapter 1 completion, Day 1 / 3 / 7 retention, and stalls by reason.
/// </summary>
/// <param name="server">The run's PostgreSQL 18.6 container.</param>
[Trait("Category", "Integration")]
public sealed class OperationsFunnelDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>Day 0 registration timestamp in UTC (Monday 2026-12-01 10:00Z).</summary>
    private static readonly DateTimeOffset _day0 = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    /// <summary>Report clock: Day 9 UTC (every Day 1, 3, and 7 window for the Day 0 cohort has fully closed).</summary>
    private static readonly DateTimeOffset _reportNow = _day0.AddDays(9);

    /// <summary>
    /// On a 5-player fixture database, <see cref="TutorialSummary.Build"/> and the Era I <c>checkpoints.json</c> funnel return the exact
    /// hand-computed counts for registration, each Chapter 1 tutorial goal, Chapter 1 claim, Day 1/3/7 retention, and stalls by reason.
    /// </summary>
    [Fact]
    public async Task OperationsMetrics_OnFixtureDatabase_ReturnsHandComputedFunnelRetentionAndStalls()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string repoRoot = FindRepositoryRoot();
        GameContent content = ContentFileLoader.Load(Path.Combine(repoRoot, "server", "content", "era1-content.json"));
        ChapterDefinition chapter1 = Assert.Single(content.Chapters, chapter => chapter.Number == 1);
        string[] chapter1Goals = [.. chapter1.Goals.Select(goal => goal.Id.Value)];
        Assert.Equal(8, chapter1Goals.Length);

        await SeedFixtureAsync(chapter1Goals, cancellationToken);

        await using CityBuilderDbContext readDb = Database.CreateContext();
        MetricsData data = await MetricsLoader.LoadAsync(
            readDb,
            new LoadFilter(From: null, To: null, Exclude: []),
            cancellationToken);

        ReportContext context = ReportContext.Create(data, _reportNow, leftAfterDays: 2, minSample: 1);
        TutorialSummaryReport summary = TutorialSummary.Build(context, content);

        // Registered players
        Assert.Equal(5, summary.Registered);

        // Each Chapter 1 tutorial goal (hand-computed: goal 0 -> 4, goals 1..2 -> 3, goals 3..7 -> 2)
        Assert.Equal(chapter1Goals.Length, summary.TutorialGoals.Count);
        Assert.Equal(4, summary.TutorialGoals[0].Players);
        Assert.Equal(3, summary.TutorialGoals[1].Players);
        Assert.Equal(3, summary.TutorialGoals[2].Players);
        for (int index = 3; index < chapter1Goals.Length; index++)
        {
            Assert.Equal(2, summary.TutorialGoals[index].Players);
        }

        // Claimed all of Chapter 1 (players 1 and 2, even though player 2 claimed goals out of order)
        Assert.Equal(2, summary.ClaimedChapter1);
        Assert.Equal(400, summary.ClaimedChapter1Rate.Tenths);

        // Day 1, Day 3, Day 7 retention across the 5 eligible Day 0 players: 3/5 (60.0%), 2/5 (40.0%), 1/5 (20.0%)
        Assert.Equal(3, summary.Retention.Count);
        Assert.Equal((1, 5, 3, 600), (summary.Retention[0].Day, summary.Retention[0].EligiblePlayers, summary.Retention[0].ReturnedPlayers, summary.Retention[0].Rate.Tenths));
        Assert.Equal((3, 5, 2, 400), (summary.Retention[1].Day, summary.Retention[1].EligiblePlayers, summary.Retention[1].ReturnedPlayers, summary.Retention[1].Rate.Tenths));
        Assert.Equal((7, 5, 1, 200), (summary.Retention[2].Day, summary.Retention[2].EligiblePlayers, summary.Retention[2].ReturnedPlayers, summary.Retention[2].Rate.Tenths));

        // Stalls by reason: INSUFFICIENT_RESOURCE (2 players, 3 times), NO_FREE_BUILDER (1 player, 2 times), INVALID_PLACEMENT (1 player, 1 time)
        Assert.Equal(3, summary.StallsByReason.Count);
        Assert.Equal(("INSUFFICIENT_RESOURCE", 2, 3L), (summary.StallsByReason[0].Reason, summary.StallsByReason[0].Players, summary.StallsByReason[0].Times));
        Assert.Equal(("NO_FREE_BUILDER", 1, 2L), (summary.StallsByReason[1].Reason, summary.StallsByReason[1].Players, summary.StallsByReason[1].Times));
        Assert.Equal(("INVALID_PLACEMENT", 1, 1L), (summary.StallsByReason[2].Reason, summary.StallsByReason[2].Players, summary.StallsByReason[2].Times));

        // Checkpoint file loads against Era I content and includes the Chapter 1 tutorial funnel
        CheckpointFile checkpointFile = CheckpointFile.Load(
            Path.Combine(repoRoot, "server", "analytics", "era1-checkpoints.json"), content);
        IReadOnlyList<FunnelTable> funnels = Funnels.Build(context, checkpointFile);
        FunnelTable tutorialFunnel = Assert.Single(funnels, funnel => funnel.Name == "Chapter 1 tutorial");
        Assert.Equal(5, tutorialFunnel.Steps[0].Reached);
        Assert.Equal(4, tutorialFunnel.Steps[1].Reached);
    }

    /// <summary>Seeds the 5-player fixture cohort into PostgreSQL with deterministic timestamps, goal claims, sessions, and refusals.</summary>
    /// <param name="chapter1Goals">The 8 Chapter 1 goal ids in content order.</param>
    /// <param name="cancellationToken">Cancels the database writes.</param>
    private async Task SeedFixtureAsync(string[] chapter1Goals, CancellationToken cancellationToken)
    {
        await using CityBuilderDbContext db = Database.CreateContext();
        Guid[] playerIds =
        [
            Guid.Parse("11111111-0000-4000-8000-000000000001"),
            Guid.Parse("11111111-0000-4000-8000-000000000002"),
            Guid.Parse("11111111-0000-4000-8000-000000000003"),
            Guid.Parse("11111111-0000-4000-8000-000000000004"),
            Guid.Parse("11111111-0000-4000-8000-000000000005"),
        ];

        DateTimeOffset[] lastSeen =
        [
            _day0.AddDays(7).AddHours(2),
            _day0.AddDays(3).AddHours(2),
            _day0.AddDays(1).AddHours(2),
            _day0.AddMinutes(20),
            _day0.AddMinutes(5),
        ];

        for (int index = 0; index < playerIds.Length; index++)
        {
            Guid playerId = playerIds[index];
            Guid cityId = Guid.Parse($"22222222-0000-4000-8000-00000000000{index + 1}");
            long lastSeenUnix = lastSeen[index].ToUnixTimeSeconds();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO players (id, dev_name, created_at) VALUES ({playerId}, {$"fixture_{index + 1}"}, {_day0});",
                cancellationToken);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO cities (id, player_id, era, clock_seconds, last_settled_unix, last_seen_unix, next_building_id, purse, state_version, content_version, created_at, updated_at) VALUES ({cityId}, {playerId}, 1, 60, {lastSeenUnix}, {lastSeenUnix}, 2, 800, 1, 'era1-1', {_day0}, {lastSeen[index]});",
                cancellationToken);
            await AddEventAsync(db, playerId, PlayerEventTypes.PlayerCreated, null, null, 0, _day0, cancellationToken);
            await AddEventAsync(db, playerId, PlayerEventTypes.SessionStart, null, null, 0, _day0, cancellationToken);
        }

        // Player 1: all 8 goals in order, returns D1, D3, D7.
        for (int g = 0; g < chapter1Goals.Length; g++)
        {
            await AddEventAsync(db, playerIds[0], "command.claim-goal-reward", chapter1Goals[g], PlayerEventTypes.OutcomeAccepted, (g + 1) * 30, _day0.AddMinutes(g + 1), cancellationToken);
        }

        await AddEventAsync(db, playerIds[0], PlayerEventTypes.SessionStart, null, null, 1000, _day0.AddDays(1).AddHours(1), cancellationToken);
        await AddEventAsync(db, playerIds[0], PlayerEventTypes.SessionStart, null, null, 2000, _day0.AddDays(3).AddHours(1), cancellationToken);
        await AddEventAsync(db, playerIds[0], PlayerEventTypes.SessionStart, null, null, 3000, _day0.AddDays(7).AddHours(1), cancellationToken);

        // Player 2: all 8 goals in reverse order, returns D1 and D3, 2 INSUFFICIENT_RESOURCE refusals.
        for (int g = chapter1Goals.Length - 1; g >= 0; g--)
        {
            await AddEventAsync(db, playerIds[1], "command.claim-goal-reward", chapter1Goals[g], PlayerEventTypes.OutcomeAccepted, (8 - g) * 30, _day0.AddMinutes(8 - g), cancellationToken);
        }

        await AddEventAsync(db, playerIds[1], "command.place-building", "sawmill", "INSUFFICIENT_RESOURCE", 300, _day0.AddMinutes(15), cancellationToken);
        await AddEventAsync(db, playerIds[1], "command.upgrade-building", "house", "INSUFFICIENT_RESOURCE", 320, _day0.AddMinutes(16), cancellationToken);
        await AddEventAsync(db, playerIds[1], PlayerEventTypes.SessionStart, null, null, 1000, _day0.AddDays(1).AddHours(1), cancellationToken);
        await AddEventAsync(db, playerIds[1], PlayerEventTypes.SessionStart, null, null, 2000, _day0.AddDays(3).AddHours(1), cancellationToken);

        // Player 3: first 3 goals, returns D1 only, 2 NO_FREE_BUILDER + 1 INSUFFICIENT_RESOURCE.
        for (int g = 0; g < 3; g++)
        {
            await AddEventAsync(db, playerIds[2], "command.claim-goal-reward", chapter1Goals[g], PlayerEventTypes.OutcomeAccepted, (g + 1) * 30, _day0.AddMinutes(g + 1), cancellationToken);
        }

        await AddEventAsync(db, playerIds[2], "command.place-building", "house", "NO_FREE_BUILDER", 200, _day0.AddMinutes(10), cancellationToken);
        await AddEventAsync(db, playerIds[2], "command.place-building", "house", "NO_FREE_BUILDER", 210, _day0.AddMinutes(11), cancellationToken);
        await AddEventAsync(db, playerIds[2], "command.place-building", "sawmill", "INSUFFICIENT_RESOURCE", 220, _day0.AddMinutes(12), cancellationToken);
        await AddEventAsync(db, playerIds[2], PlayerEventTypes.SessionStart, null, null, 1000, _day0.AddDays(1).AddHours(1), cancellationToken);

        // Player 4: only first goal, 1 INVALID_PLACEMENT, never returns.
        await AddEventAsync(db, playerIds[3], "command.claim-goal-reward", chapter1Goals[0], PlayerEventTypes.OutcomeAccepted, 30, _day0.AddMinutes(2), cancellationToken);
        await AddEventAsync(db, playerIds[3], "command.place-building", "woodcutter", "INVALID_PLACEMENT", 60, _day0.AddMinutes(5), cancellationToken);

        // Player 5: zero goals, never returns.
    }

    /// <summary>Inserts a single row into <c>player_events</c>.</summary>
    /// <param name="db">The test database context.</param>
    /// <param name="playerId">The acting player's id.</param>
    /// <param name="eventType">The event type name.</param>
    /// <param name="detail">Optional content detail id.</param>
    /// <param name="outcome">Optional command outcome.</param>
    /// <param name="cityClock">City clock in whole seconds.</param>
    /// <param name="createdAt">Event timestamp in UTC.</param>
    /// <param name="cancellationToken">Cancels the insert.</param>
    private static Task AddEventAsync(
        CityBuilderDbContext db,
        Guid playerId,
        string eventType,
        string? detail,
        string? outcome,
        long cityClock,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO player_events (player_id, event_type, detail, outcome, value, city_clock, created_at) VALUES ({playerId}, {eventType}, {detail}, {outcome}, {null}, {cityClock}, {createdAt});",
            cancellationToken);

    /// <summary>Walks upward from the test binary directory to find the repository root containing <c>AGENTS.md</c>.</summary>
    /// <returns>The repository root directory path.</returns>
    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "AGENTS.md")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root containing AGENTS.md.");
    }
}
