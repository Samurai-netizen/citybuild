using CityBuilder.Application.Cities;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.State;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.Application.Tests.Cities.SettleFixture;

namespace CityBuilder.Application.Tests.Cities;

/// <summary>
/// The ledger rows of a settlement (<c>04</c> section 11, <c>06</c> <c>ledger_entries</c>) over the sawmill city of
/// <see cref="SettleFixture.SawmillRepository"/>, settled at clock 120: the woodcutter makes a log every 60 s from 180 on into its own store (1
/// log there), and the sawmill turns 2 logs of its own store (482) into a plank every 120 s, its running cycle ending at 240. Every balance is
/// the city's total of the item (CR-0008): 1 + 482 = 483 logs before.
/// </summary>
public sealed class SettleCityLedgerTests
{
    /// <summary>The sawmill's building id: it is the third building placed.</summary>
    private const int _sawmillId = 3;

    /// <summary>
    /// After an hour (to clock 3720) the woodcutter made 60 logs (180, 240, …, 3720), the sawmill took 60 (30 starts, 240 to 3720) and made
    /// 30 planks (240 to 3720). Per item in ordinal order there is one row per direction, produced before consumed, each balance running on
    /// from the total before: logs 483 → 543 → 483, planks 0 → 30. Logs made and used in one window never show a balance below 0.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_LogsMadeAndUsedInOneWindow_WritesProducedThenConsumedPerItem()
    {
        InMemoryCityRepository repository = SawmillRepository();
        FakeTimeProvider clock = ClockAtLastSettled();
        clock.Advance(TimeSpan.FromHours(1));

        SettleCityResult result = await UseCase(repository, clock).ExecuteAsync(PlayerId, TestContext.Current.CancellationToken);

        Assert.Equal(
            [
                (Logs.Value, 60L, 543L, LedgerReason.SettlementProduced),
                (Logs.Value, -60L, 483L, LedgerReason.SettlementConsumed),
                (Planks.Value, 30L, 30L, LedgerReason.SettlementProduced),
            ],
            repository.LastLedger!.Select(entry => (entry.Item.Value, entry.Delta, entry.BalanceAfter, entry.Reason)));
        Assert.Equal(483, Total(result.City.State, Logs));
        Assert.Equal(30, Total(result.City.State, Planks));
    }

    /// <summary>Opening a pantry unit writes a separate debit and reconciles the remaining delivered stock.</summary>
    [Fact]
    public async Task ExecuteAsync_UpkeepOnly_WritesItsOwnLedgerReason()
    {
        GameContentData data = ContentData();
        data.Buildings!.Add(new BuildingData
        {
            Id = "hall",
            Name = "Hall",
            Kind = "warehouse",
            Era = 1,
            AvailableAtStart = true,
            MaxPerCity = 1,
            Demolishable = false,
            Cost = new(),
            BuildSeconds = 10,
            Levels = [new BuildingLevelData { Level = 1, Storage = new() { ["logs"] = 10 } }],
        });
        data.Founding = new FoundingData { Hall = "hall", Cottage = "cottage", Founders = 5, CottageLimits = [3] };
        data.Upkeep = new UpkeepData
        {
            Timber = "logs",
            Bread = "planks",
            TimberResidentSeconds = 7_200,
            BreadResidentSeconds = 3_600,
            CottageSelfFedResidents = 5,
            FoundingGraceSeconds = 0,
            HallCapacities = [10],
        };
        GameContent content = Build(data);
        var hall = new Building(1, new BuildingTypeId("hall"), 0, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var city = new CityState(0, 1, 2, 100, [hall], [], new ActiveResearch(Forestry, 0, ResearchSeconds),
            supplies: new SupplyState(timberStock: 2));
        InMemoryCityRepository repository = RepositoryWith(city, contentVersion: content.ContentVersion);
        FakeTimeProvider clock = ClockAtLastSettled();
        clock.Advance(TimeSpan.FromSeconds(1));
        var settle = new SettleCity(new RunnerPerRequest(repository), new FixedContent(content), clock, Presence, Sessions);

        SettleCityResult result = await settle.ExecuteAsync(PlayerId, TestContext.Current.CancellationToken);

        LedgerEntry row = Assert.Single(repository.LastLedger!);
        Assert.Equal((Logs, -1L, 1L), (row.Item, row.Delta, row.BalanceAfter));
        Assert.Equal(LedgerReason.SettlementUpkeepConsumed, row.Reason);
        Assert.False(result.Settlement.IsEmpty);
        Assert.Empty(result.Settlement.Consumed);
        Assert.Equal(1, CityQueries.Total(result.City.State, content, Logs));
    }

    /// <summary>Every row of a settlement refers to it (<c>ref_type</c> <c>settlement</c>, <c>ref_id</c> its id); each settlement has its own id.</summary>
    [Fact]
    public async Task ExecuteAsync_AnyLedgerRow_ReferencesItsSettlement()
    {
        InMemoryCityRepository repository = SawmillRepository();
        FakeTimeProvider clock = ClockAtLastSettled();
        SettleCity settle = UseCase(repository, clock);

        clock.Advance(TimeSpan.FromHours(1));
        SettleCityResult first = await settle.ExecuteAsync(PlayerId, TestContext.Current.CancellationToken);
        IReadOnlyList<LedgerEntry> firstRows = repository.LastLedger!;
        clock.Advance(TimeSpan.FromHours(1));
        SettleCityResult second = await settle.ExecuteAsync(PlayerId, TestContext.Current.CancellationToken);

        Assert.NotEqual(first.Settlement.Id, second.Settlement.Id);
        Assert.All(firstRows, entry => Assert.Equal((Settlement.LedgerRefType, first.Settlement.Id.ToString()), (entry.RefType, entry.RefId)));
        Assert.All(repository.LastLedger!, entry => Assert.Equal((Settlement.LedgerRefType, second.Settlement.Id.ToString()), (entry.RefType, entry.RefId)));
    }

    /// <summary>
    /// After 30 days, with no cap (CR-0008, <c>04</c> section 2), the woodcutter filled its store (999 more logs, to 1 000) and the sawmill
    /// used up its 482 logs in 241 cycles, making 242 planks with the cycle that was running. The closing zero-length advance starts nothing,
    /// as the sawmill has no logs left, and the ledger ends logs at 1 000, the city's total (all in the woodcutter's store).
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ThirtyDays_LedgersEveryTotalTheWindowChanged()
    {
        const long thirtyDays = 30 * 86_400;
        InMemoryCityRepository repository = SawmillRepository();
        FakeTimeProvider clock = ClockAtLastSettled();
        clock.Advance(TimeSpan.FromSeconds(thirtyDays));

        SettleCityResult result = await UseCase(repository, clock).ExecuteAsync(PlayerId, TestContext.Current.CancellationToken);

        Assert.Equal(999, result.Settlement.Produced[Logs]);
        Assert.Equal(SawmillLogs, result.Settlement.Consumed[Logs]);
        Assert.Equal(242, result.Settlement.Produced[Planks]);
        Building sawmill = result.City.State.Buildings.Single(building => building.Id == _sawmillId);
        Assert.Equal(BuildingPhase.Idle, sawmill.Phase);
        Assert.Equal(
            [(Logs.Value, 999L, 1482L), (Logs.Value, -482L, 1000L), (Planks.Value, 242L, 242L)],
            repository.LastLedger!.Select(entry => (entry.Item.Value, entry.Delta, entry.BalanceAfter)));
        Assert.Equal((1000L, 0L), (Total(result.City.State, Logs), sawmill.GetStock(Logs)));
    }
}
