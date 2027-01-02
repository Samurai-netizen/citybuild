using CityBuilder.Application.Cities;
using CityBuilder.Application.Content;
using CityBuilder.Application.Persistence;
using CityBuilder.Application.Players;
using CityBuilder.Domain.Commands;
using CityBuilder.Domain.Ledger;
using CityBuilder.Domain.Players;
using CityBuilder.Infrastructure.Content;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static CityBuilder.IntegrationTests.Persistence.SampleCities;

namespace CityBuilder.IntegrationTests.Persistence;

/// <summary>
/// The server's repositories and unit of work on PostgreSQL: a city written in one request scope (one context) is what a later scope, or a
/// context of the test's own, reads back, in every table; a loaded city's changes merge; a stale state version is refused. A city is loaded
/// for update only inside a transaction (M0-22), so the loads here begin one; the transaction runner itself is tested in
/// <see cref="CityTransactionDatabaseTests"/>.
/// </summary>
/// <param name="server">The run's PostgreSQL server.</param>
[Trait("Category", "Integration")]
public sealed class CityRepositoryDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The request id of the sample command.</summary>
    private static readonly Guid _requestId = new("a3c5e000-0000-4000-8000-000000000001");

    /// <summary>
    /// The starter city of the real content (its era and stock, clock 0, no buildings or research), saved for a new player with its
    /// starting grant, loads in a new scope with every value equal and state version 1; the ledger holds one grant, the purse's coins (CR-0008).
    /// </summary>
    [Fact]
    public async Task LoadForUpdateAsync_SavedStarterCity_IsTheStarterCity()
    {
        GameContent content = Factory.Services.GetRequiredService<IContentProvider>().Content;
        var starter = new CityAggregate(
            CityId, PlayerId, CityFactory.CreateStarterCity(content), [], Factory.Clock.GetUtcNow().ToUnixTimeSeconds(), 0, content.ContentVersion);
        long purse = starter.State.Purse;
        LedgerEntry[] grants = [new LedgerEntry(content.Currency, purse, purse, LedgerReason.StartingGrant)];
        await AddPlayerAsync();

        await SaveAsync(starter, grants, receipt: null);

        CityAggregate loaded = await LoadAsync();
        Assert.Equal(Describe(Saved(starter)), Describe(loaded));
        Assert.True(loaded.State.Purse > 0);
        await using CityBuilderDbContext db = Database.CreateContext();
        Assert.Equal(
            [(content.Currency.ToString(), purse, purse, "STARTING_GRANT")],
            (await db.LedgerEntries.OrderBy(row => row.Id).ToListAsync(TestContext.Current.CancellationToken))
                .Select(row => (row.ItemId, row.Delta, row.BalanceAfter, row.Reason)));
    }

    /// <summary>
    /// The full sample city (every phase, a frozen cycle, completed and running research, era 2) loads in a new scope with every value
    /// equal and the next state version.
    /// </summary>
    [Fact]
    public async Task LoadForUpdateAsync_SavedFullCity_IsTheSameCity()
    {
        await AddPlayerAsync();

        await SaveAsync(Full(), [], receipt: null);

        Assert.Equal(Describe(Saved(Full())), Describe(await LoadAsync()));
    }

    /// <summary>A founded city saved mid-interval preserves the exact crew, coverage, research and resulting events.</summary>
    [Fact]
    public async Task LoadForUpdateAsync_FoundingCityBetweenEvents_ContinuesTheSameSettlement()
    {
        GameContent content = ContentFileLoader.Load(Path.Combine(AppContext.BaseDirectory, "content", "era1-founding-content.json"));
        var hall = new Building(1, new BuildingTypeId("town_hall"), 12, 12, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        long crewWork = content.ConstructionCrews!.WorkUnitsPerSecond(2, underShortage: true) * 20;
        var project = new Building(2, new BuildingTypeId("house"), 13, 12, 1, 0, BuildingPhase.Constructing, 100, 120, 0, 0, 0, 0,
            constructionWorkers: 2, constructionWorkRemaining: crewWork, constructionSegmentStartedAt: 100,
            constructionUnderShortage: true);
        var science = new Building(3, new BuildingTypeId("scriptorium"), 14, 12, 1, 1, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var active = new ActiveResearch(new ResearchId("trade_charter"), 100, 201, needs: null,
            work: new ResearchWork(100, 100, 75, 1, speedPermille: 750, remainingFraction: 250));
        ItemId logs = new("logs");
        var chronicle = new ChronicleState(0, [], [], [], 0, 0, false,
            suppliesDelivered: [new(logs, 8)], upkeepConsumed: [new(logs, 3)]);
        var state = new CityState(101, 1, 4, 1000, [hall, project, science], [], active, chronicle: chronicle,
            supplies: new SupplyState(timberStock: 5, breadStock: 1, timberCoverage: 23, breadCoverage: 41, graceSecondsUsed: 50));
        Assert.True(CityRules.StartResearch(state, content, new ResearchId("stone_cutting")).IsOk);
        long now = Factory.Clock.GetUtcNow().ToUnixTimeSeconds();
        var original = new CityAggregate(CityId, PlayerId, state, [], now, 0, content.ContentVersion);
        await AddPlayerAsync();
        await SaveAsync(original, [], receipt: null);

        CityAggregate loaded = await LoadAsync();

        Assert.Equal(content.ContentVersion, loaded.ContentVersion);
        Assert.Equal(2, loaded.State.Buildings[1].ConstructionWorkers);
        Assert.Equal(project.ConstructionWorkRemaining, loaded.State.Buildings[1].ConstructionWorkRemaining);
        Assert.Equal(project.ConstructionSegmentStartedAt, loaded.State.Buildings[1].ConstructionSegmentStartedAt);
        Assert.True(loaded.State.Buildings[1].ConstructionUnderShortage);
        Assert.Equal(5, loaded.State.Supplies.TimberStock);
        Assert.Equal(1, loaded.State.Supplies.BreadStock);
        Assert.Equal(23, loaded.State.Supplies.TimberCoverage);
        Assert.Equal(41, loaded.State.Supplies.BreadCoverage);
        Assert.Equal(50, loaded.State.Supplies.GraceSecondsUsed);
        Assert.Equal(8, loaded.State.Chronicle.SuppliesDelivered[logs]);
        Assert.Equal(3, loaded.State.Chronicle.UpkeepConsumed[logs]);
        Assert.Equal(active.Work!.SpeedPermille, loaded.State.ActiveResearch!.Work!.SpeedPermille);
        Assert.Equal(active.Work.RemainingFraction, loaded.State.ActiveResearch.Work.RemainingFraction);
        Assert.Equal(state.PreparedResearch!.Id, loaded.State.PreparedResearch!.Id);
        Assert.Equal(state.PreparedResearch.Needs.ToArray(), loaded.State.PreparedResearch.Needs.ToArray());

        SettlementReport expected = original.Advance(content, 19);
        SettlementReport actual = loaded.Advance(content, 19);
        Assert.Equal(2, Assert.Single(expected.CompletedBuildings));
        Assert.Equal(expected.CompletedBuildings, actual.CompletedBuildings);
        Assert.Equal(expected.UpkeepConsumed, actual.UpkeepConsumed);
        Assert.Equal(state.Buildings[1].Phase, loaded.State.Buildings[1].Phase);
        Assert.Equal(state.Supplies.TimberCoverage, loaded.State.Supplies.TimberCoverage);

        CancellationToken token = TestContext.Current.CancellationToken;
        await InTransactionAsync(async services =>
        {
            ICityRepository repository = services.GetRequiredService<ICityRepository>();
            CityAggregate tracked = await repository.LoadForUpdateAsync(PlayerId, token);
            tracked.Advance(content, 19);
            repository.Save(tracked, [], receipt: null);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(token);
        });

        CityAggregate savedAgain = await LoadAsync();
        Assert.Equal(loaded.State.Clock, savedAgain.State.Clock);
        Assert.Equal(loaded.State.Buildings[1].ConstructionWorkRemaining, savedAgain.State.Buildings[1].ConstructionWorkRemaining);
        Assert.Equal(loaded.State.Supplies.TimberCoverage, savedAgain.State.Supplies.TimberCoverage);
        Assert.Equal(loaded.State.PreparedResearch!.Needs.ToArray(), savedAgain.State.PreparedResearch!.Needs.ToArray());
    }

    /// <summary>The restored city retains the permanent Hall form, epilogue baseline, and fractional work.</summary>
    [Fact]
    public async Task LoadForUpdateAsync_CharteredCity_KeepsItsFormAndCounters()
    {
        ItemId logs = new("logs");
        var baseline = new CharterGoalBaseline(1, [new(logs, 2)], [new('A', 1)]);
        var chronicle = new ChronicleState(7, [], [], [], 2, 0, false, upkeepConsumed: [new(logs, 3)], charterBaseline: baseline);
        var hall = new Building(1, new BuildingTypeId("town_hall"), 12, 12, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var producer = new Building(2, new BuildingTypeId("woodcutter"), 13, 12, 1, 1, BuildingPhase.Producing,
            1, 19, 0, 10, 8, 2, cycleSpeedPermille: 500, laborRemainingFraction: 500);
        var survey = new SurveyState(queue: [new SurveyTile(15, 15)], workDone: 1, workFraction: 500);
        var city = new CityState(3, 1, 3, 200, [hall, producer], [], null, chronicle: chronicle, survey: survey,
            charteredAt: 1, townHallTransformed: true);
        var aggregate = new CityAggregate(CityId, PlayerId, city, [], Factory.Clock.GetUtcNow().ToUnixTimeSeconds(), 0, "era1-founding-1");
        await AddPlayerAsync();
        await SaveAsync(aggregate, [], receipt: null);

        CityState restored = (await LoadAsync()).State;

        Assert.Equal(1, restored.CharteredAt);
        Assert.True(restored.TownHallTransformed);
        Assert.Equal(3, restored.Chronicle.UpkeepConsumed[logs]);
        CharterGoalBaseline saved = Assert.IsType<CharterGoalBaseline>(restored.Chronicle.CharterBaseline);
        Assert.Equal(1, saved.OrdersFulfilled);
        Assert.Equal(2, saved.UpkeepConsumed[logs]);
        Assert.Equal(1, saved.TilesDiscovered['A']);
        Assert.Equal(500, restored.Buildings[1].CycleSpeedPermille);
        Assert.Equal(500, restored.Buildings[1].LaborRemainingFraction);
        Assert.Equal(500, restored.Survey.WorkFraction);
    }

    /// <summary>The queued sample city (a queued construction and a queued upgrade, CR-0013) loads with its queued orders and next order.</summary>
    [Fact]
    public async Task LoadForUpdateAsync_SavedQueuedCity_IsTheSameCity()
    {
        await AddPlayerAsync();

        await SaveAsync(Queued(), [], receipt: null);

        Assert.Equal(Describe(Saved(Queued())), Describe(await LoadAsync()));
    }

    /// <summary>The Chronicle sample city loads with its town name and its placed decorations (M1-06).</summary>
    [Fact]
    public async Task LoadForUpdateAsync_SavedChronicledCity_IsTheSameCity()
    {
        await AddPlayerAsync();

        await SaveAsync(Chronicled(), [], receipt: null);

        Assert.Equal(Describe(Saved(Chronicled())), Describe(await LoadAsync()));
    }

    /// <summary>A renamed town with a decoration put away and another placed is that city on the next load: the old placed row is deleted (M1-06).</summary>
    [Fact]
    public async Task SaveChangesAsync_RenamedTownAndDecorationsMoved_MergesTheRows()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await AddPlayerAsync();
        await SaveAsync(Chronicled(), [], receipt: null);
        CityAggregate changed = null!;

        await InTransactionAsync(async services =>
        {
            CityAggregate loaded = await services.GetRequiredService<ICityRepository>().LoadForUpdateAsync(PlayerId, cancellationToken);
            CityState before = loaded.State;
            var state = new CityState(
                before.Clock, before.Era, before.NextBuildingId, before.Purse, [], [], null, chronicle: before.Chronicle,
                ownedDecorations: before.OwnedDecorations,
                placedDecorations: [new PlacedDecoration(new DecorationId("flag"), 1, 2), new PlacedDecoration(new DecorationId("lamp"), 6, 6)],
                townName: "Ashby");
            changed = new CityAggregate(CityId, PlayerId, state, [], loaded.LastSettledUnixSec, loaded.StateVersion, loaded.ContentVersion);
            services.GetRequiredService<ICityRepository>().Save(changed, [], receipt: null);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
        });

        Assert.Equal(Describe(Saved(changed)), Describe(await LoadAsync()));
        await using CityBuilderDbContext db = Database.CreateContext();
        Assert.Equal(
            [((short)1, (short)2), ((short)6, (short)6)],
            (await db.CityPlacedDecorations.OrderBy(row => row.X).ToListAsync(cancellationToken)).Select(row => (row.X, row.Y)));
    }

    /// <summary>The blocked sample city (walkers that wait for a path, M1-03) loads with its blocked trips and couriers.</summary>
    [Fact]
    public async Task LoadForUpdateAsync_SavedBlockedCity_IsTheSameCity()
    {
        await AddPlayerAsync();

        await SaveAsync(Blocked(), [], receipt: null);

        Assert.Equal(Describe(Saved(Blocked())), Describe(await LoadAsync()));
    }

    /// <summary>
    /// Times, labor and quantities beyond 32 bits (<see cref="SampleCities.BeyondThirtyTwoBits"/>) are stored and loaded unchanged: the city
    /// clock and last settled second, the phase times, the cycle labor, the stock and the completion clock are <c>bigint</c> on PostgreSQL.
    /// </summary>
    [Fact]
    public async Task LoadForUpdateAsync_SavedValuesBeyondThirtyTwoBits_AreTheSameValues()
    {
        await AddPlayerAsync();

        await SaveAsync(BeyondThirtyTwoBits(), [], receipt: null);

        Assert.Equal(Describe(Saved(BeyondThirtyTwoBits())), Describe(await LoadAsync()));
    }

    /// <summary>
    /// A save writes every table: a context of the test's own, outside the server, reads the city row with the server clock as both wall
    /// times, the inventory, building, research and road rows, the ledger entries in order and the receipt.
    /// </summary>
    [Fact]
    public async Task SaveChangesAsync_FullCityWithLedgerAndReceipt_WritesEveryTable()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        DateTimeOffset now = Factory.Clock.GetUtcNow();
        byte[] hash = Enumerable.Repeat((byte)7, CommandReceipt.PayloadHashLength).ToArray();
        LedgerEntry[] ledger =
        [
            new(new ItemId("coins"), -10, 250, LedgerReason.CostPlace, "command", _requestId.ToString()),
            new(new ItemId("logs"), 7, 7, LedgerReason.SettlementProduced),
        ];
        await AddPlayerAsync();

        // jsonb stores the response in its own form (one space after a colon); this one is already in that form.
        await SaveAsync(Full(), ledger, new CommandReceipt(_requestId, "place-building", hash, "{\"ok\": true}"));

        await using CityBuilderDbContext db = Database.CreateContext();
        CityRow city = await db.Cities.SingleAsync(cancellationToken);
        Assert.Equal((CityId, PlayerId, 8L, now, now), (city.Id, city.PlayerId, city.StateVersion, city.CreatedAt, city.UpdatedAt));
        Assert.Equal(250L, city.Purse);
        Assert.Equal(8, await db.CityBuildings.CountAsync(cancellationToken));
        Assert.Equal(3, await db.CityStores.CountAsync(cancellationToken));
        Assert.Equal(2, await db.CityProjectNeeds.CountAsync(cancellationToken));
        Assert.Equal(2, await db.CityTrips.CountAsync(cancellationToken)); // one on its way, one waiting (M0-C-3)
        Assert.Equal(2, await db.CityCouriers.CountAsync(cancellationToken));
        Assert.Equal(3, await db.CityCourierLoads.CountAsync(cancellationToken));
        Assert.Equal(5, await db.CityRouteActions.CountAsync(cancellationToken));
        Assert.Equal(["masonry"], await db.CityResearch.Select(row => row.ResearchId).ToListAsync(cancellationToken));
        Assert.Equal(
            [(CityId, (short)2, (short)1, (short)1), (CityId, (short)3, (short)1, (short)2), (CityId, (short)4, (short)0, (short)1)],
            (await db.CityRoads.OrderBy(row => row.X).ThenBy(row => row.Y).ToListAsync(cancellationToken))
                .Select(row => (row.CityId, row.X, row.Y, row.Level)));
        Assert.Equal(
            [
                (CityId, "coins", -10L, 250L, "COST_PLACE", (string?)"command", (string?)_requestId.ToString(), now),
                (CityId, "logs", 7L, 7L, "SETTLEMENT_PRODUCED", null, null, now),
            ],
            (await db.LedgerEntries.OrderBy(row => row.Id).ToListAsync(cancellationToken))
                .Select(row => (row.CityId, row.ItemId, row.Delta, row.BalanceAfter, row.Reason, row.RefType, row.RefId, row.CreatedAt)));
        CommandReceiptRow receipt = await db.CommandReceipts.SingleAsync(cancellationToken);
        Assert.Equal(
            (PlayerId, _requestId, "place-building", "{\"ok\": true}", now),
            (receipt.PlayerId, receipt.RequestId, receipt.CommandType, receipt.ResponseJson, receipt.CreatedAt));
        Assert.Equal(hash, receipt.PayloadHash);
    }

    /// <summary>
    /// A loaded city saved with changes is the changed city on the next load: a changed and a new item, a finished cycle, a deleted and a new
    /// building, a newly completed research, the running research gone, two removed roads, an upgraded and a new one (a new building on a removed
    /// road's tile); the used-up item stays as a row with quantity 0, the removed roads' rows are deleted.
    /// </summary>
    [Fact]
    public async Task SaveChangesAsync_LoadedCityChanged_MergesEveryTable()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await AddPlayerAsync();
        await SaveAsync(Full(), [], receipt: null);

        await InTransactionAsync(async services =>
        {
            CityAggregate loaded = await services.GetRequiredService<ICityRepository>().LoadForUpdateAsync(PlayerId, cancellationToken);
            services.GetRequiredService<ICityRepository>().Save(Later(loaded.StateVersion), [], receipt: null);
            await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
        });

        Assert.Equal(Describe(Saved(Later(stateVersion: 8))), Describe(await LoadAsync()));
        await using CityBuilderDbContext db = Database.CreateContext();
        Assert.Equal(0L, (await db.CityStores.SingleAsync(row => row.BuildingId == ProducingId, cancellationToken)).Quantity);
        Assert.False(await db.CityTrips.AnyAsync(cancellationToken));
        Assert.Equal(["planks"], await db.CityResearchNeeds.Select(row => row.ItemId).ToListAsync(cancellationToken));
        Assert.False(await db.CityBuildings.AnyAsync(row => row.BuildingId == IdleId, cancellationToken));
        Assert.Equal(
            [((short)4, (short)0, (short)2), ((short)5, (short)5, (short)1)],
            (await db.CityRoads.OrderBy(row => row.X).ToListAsync(cancellationToken)).Select(row => (row.X, row.Y, row.Level)));
    }

    /// <summary>
    /// Of two scopes that loaded the same version, the first save wins and the second fails with a concurrency conflict whose inner exception
    /// is EF's (<c>state_version</c> is the concurrency token, <c>06</c>); the stored city is the first save's. The row lock keeps two
    /// transactions from holding the same version, so the stale scope loads first and lets its transaction (and lock) go before the first
    /// save, as a write path without the lock (a bug) would.
    /// </summary>
    [Fact]
    public async Task SaveChangesAsync_StaleStateVersion_ThrowsAndKeepsTheFirstSave()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await AddPlayerAsync();
        await SaveAsync(Full(), [], receipt: null);
        await using AsyncServiceScope stale = Factory.Services.CreateAsyncScope();
        CityAggregate staleLoad;
        await using (IUnitOfWorkTransaction load = await stale.ServiceProvider.GetRequiredService<IUnitOfWork>().BeginTransactionAsync(cancellationToken))
        {
            // Committed, not rolled back: a rollback clears what the context tracks (M0-24), and the stale save needs the loaded rows.
            staleLoad = await stale.ServiceProvider.GetRequiredService<ICityRepository>().LoadForUpdateAsync(PlayerId, cancellationToken);
            await load.CommitAsync(cancellationToken);
        }

        await InTransactionAsync(async first =>
        {
            CityAggregate firstLoad = await first.GetRequiredService<ICityRepository>().LoadForUpdateAsync(PlayerId, cancellationToken);
            first.GetRequiredService<ICityRepository>().Save(Later(firstLoad.StateVersion), [], receipt: null);
            await first.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken);
        });
        await using IUnitOfWorkTransaction staleTransaction =
            await stale.ServiceProvider.GetRequiredService<IUnitOfWork>().BeginTransactionAsync(cancellationToken);
        stale.ServiceProvider.GetRequiredService<ICityRepository>().Save(staleLoad, [], receipt: null);

        ConcurrencyConflictException conflict = await Assert.ThrowsAsync<ConcurrencyConflictException>(
            () => stale.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync(cancellationToken));

        Assert.IsType<DbUpdateConcurrencyException>(conflict.InnerException);
        Assert.Equal(Describe(Saved(Later(stateVersion: 8))), Describe(await LoadAsync()));
    }

    /// <summary>Adds the sample cities' owner as a player, in a scope of its own.</summary>
    private Task AddPlayerAsync() => InScopeAsync(async services =>
    {
        services.GetRequiredService<IPlayerRepository>().Add(new Player(PlayerId, "dev1"));
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken);
    });

    /// <summary>Saves a city through the server's repository and unit of work, in a scope of its own.</summary>
    /// <param name="city">The city.</param>
    /// <param name="ledger">The ledger entries of the save.</param>
    /// <param name="receipt">The receipt of the save, if any.</param>
    private Task SaveAsync(CityAggregate city, IReadOnlyList<LedgerEntry> ledger, CommandReceipt? receipt) => InScopeAsync(async services =>
    {
        services.GetRequiredService<ICityRepository>().Save(city, ledger, receipt);
        await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync(TestContext.Current.CancellationToken);
    });

    /// <summary>
    /// Loads the sample cities' owner's city through the server's repository, in a new scope, so with a new context, inside a transaction
    /// that is rolled back after the load.
    /// </summary>
    /// <returns>The loaded city.</returns>
    private async Task<CityAggregate> LoadAsync()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        await using IUnitOfWorkTransaction transaction =
            await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().BeginTransactionAsync(cancellationToken);
        return await scope.ServiceProvider.GetRequiredService<ICityRepository>().LoadForUpdateAsync(PlayerId, cancellationToken);
    }

    /// <summary>Runs work in a new request scope inside a transaction, committed when the work returns, as the transaction runner does.</summary>
    /// <param name="work">The work, given the scope's services.</param>
    private Task InTransactionAsync(Func<IServiceProvider, Task> work) => InScopeAsync(async services =>
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using IUnitOfWorkTransaction transaction = await services.GetRequiredService<IUnitOfWork>().BeginTransactionAsync(cancellationToken);
        await work(services);
        await transaction.CommitAsync(cancellationToken);
    });

    /// <summary>Runs work in a new request scope of the server, as one request would: its own context, repositories and unit of work.</summary>
    /// <param name="work">The work, given the scope's services.</param>
    private async Task InScopeAsync(Func<IServiceProvider, Task> work)
    {
        await using AsyncServiceScope scope = Factory.Services.CreateAsyncScope();
        await work(scope.ServiceProvider);
    }
}
