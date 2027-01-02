using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Checks integer pantry consumption over active intervals, project and delivery boundaries, and absent time.</summary>
public sealed class SupplySettlementTests
{
    /// <summary>Timber in the synthetic upkeep catalog.</summary>
    private static readonly ItemId _wood = new("wood");

    /// <summary>Bread in the synthetic upkeep catalog.</summary>
    private static readonly ItemId _boards = new("boards");

    /// <summary>Eight continuous hours for 33 residents and eight communal eaters uses 132 timber and 64 bread, regardless of split.</summary>
    [Fact]
    public void Advance_EightWorkingHours_SplitKeepsTheSameConsumptionAndCoverage()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data =>
        {
            data.Upkeep!.FoundingGraceSeconds = 0;
            data.Upkeep.HallCapacities = [210, 270];
        }));

        // Working research and construction overlap, so their durations count only once.
        CityState WorkingCity() => City(clock: 0,
            buildings: [Idle(1, "depot", 0, 0), Idle(2, "hut", 1, 0, level: 3), Idle(3, "hut", 2, 0, level: 3),
                Idle(4, "hut", 3, 0, level: 3), Idle(5, "hut", 4, 0, level: 3), Constructing(6, "lumber_camp", 5, 0, 0, 30_000)],
            activeResearch: new ActiveResearch(new ResearchId("boots"), 0, 30_000),
            supplies: new SupplyState(timberStock: 132, breadStock: 64));

        CityState whole = WorkingCity();
        CityState split = WorkingCity();
        SettlementReport all = Simulator.Advance(whole, content, 28_800);
        SettlementReport[] pieces =
        [
            Simulator.Advance(split, content, 123),
            Simulator.Advance(split, content, 1_000),
            Simulator.Advance(split, content, 17_836),
            Simulator.Advance(split, content, 9_841),
        ];

        Assert.Equal(132, all.UpkeepConsumed[_wood]);
        Assert.Equal(64, all.UpkeepConsumed[_boards]);
        Assert.Equal(132, pieces.Sum(piece => piece.UpkeepConsumed.GetValueOrDefault(_wood)));
        Assert.Equal(64, pieces.Sum(piece => piece.UpkeepConsumed.GetValueOrDefault(_boards)));
        Assert.Equal(whole.Clock, split.Clock);
        Assert.Equal((0L, 0L, 0L, 0L), Pantry(whole));
        Assert.Equal(Pantry(whole), Pantry(split));
        Assert.Empty(all.Consumed);
    }

    /// <summary>Grace starts when work starts, ignores idle time and walking, and is used only once across projects.</summary>
    [Fact]
    public void Advance_FoundingGrace_UsesOnlyWorkingSeconds()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data => data.Upkeep!.FoundingGraceSeconds = 5));
        Building hall = Constructing(1, "depot", 0, 0, 0, 4);
        CityState city = City(clock: 0, purse: 100, buildings: [hall, Idle(2, "lumber_camp", 1, 0, store: [("wood", 1)])]);
        Assert.Empty(Simulator.Advance(city, content, 4).UpkeepConsumed);
        Assert.Equal(4, city.Supplies.GraceSecondsUsed);
        Simulator.Advance(city, content, 50);
        Assert.True(Amount.TryParse("all", out Amount? all));
        RulesAssert.Ok(TripRules.StartTrip(city, content, 2, hall.Id, _wood, all!));
        Simulator.Advance(city, content, Assert.Single(city.Trips).ArrivesAt - city.Clock);
        Assert.Equal(4, city.Supplies.GraceSecondsUsed);
        Assert.Equal(1, city.Supplies.TimberStock);

        RulesAssert.Ok(CityRules.UpgradeBuilding(city, content, hall.Id));
        Assert.Empty(Simulator.Advance(city, content, 1).UpkeepConsumed);
        Assert.Equal(5, city.Supplies.GraceSecondsUsed);
        Assert.Equal(1, Simulator.Advance(city, content, 1).UpkeepConsumed[_wood]);
        Assert.Equal(7_195, city.Supplies.TimberCoverage);
    }

    /// <summary>A cottage completed at second two adds its three residents only for the next interval.</summary>
    [Fact]
    public void Advance_CottageCompletes_AccruesEarlierSecondsAtTheOldDemand()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data =>
        {
            data.Upkeep!.FoundingGraceSeconds = 0;
            data.Upkeep.TimberResidentSeconds = 7;
        }));
        CityState city = City(clock: 0,
            buildings: [Idle(1, "depot", 0, 0), Constructing(2, "hut", 1, 0, 0, 2), Constructing(3, "lumber_camp", 2, 0, 0, 100)],
            supplies: new SupplyState(timberStock: 3, breadStock: 2));

        SettlementReport report = Simulator.Advance(city, content, 3);

        Assert.Equal(8, CityQueries.WorkersProvided(city, content));
        Assert.Equal(3, report.UpkeepConsumed[_wood]);
        Assert.False(report.UpkeepConsumed.ContainsKey(_boards));
        Assert.Equal((0L, 2L, 3L, 0L), Pantry(city));
    }

    /// <summary>Depletion and refill at the same second do not use the delivery retroactively or build a debt.</summary>
    [Fact]
    public void Advance_DeliveryAtTheDepletionSecond_LeavesTheNewUnitReadyForWork()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data =>
        {
            data.Upkeep!.FoundingGraceSeconds = 0;
            data.Upkeep.TimberResidentSeconds = 7;
        }));
        Building hall = Idle(1, "depot", 0, 0, store: [("wood", 3)]);
        Building camp = Idle(2, "lumber_camp", 1, 0, store: [("wood", 10)]);
        CityState city = City(clock: 0, buildings: [hall, camp, Constructing(3, "lumber_camp", 2, 0, 0, 180_000)],
            trips: [Trip(1, camp.Id, hall.Id, "wood", 1, 0, 2)], supplies: new SupplyState(timberStock: 1));

        SettlementReport boundary = Simulator.Advance(city, content, 2);

        Assert.Equal(1, boundary.UpkeepConsumed[_wood]);
        Assert.Equal(1, boundary.Moved[_wood]);
        Assert.Equal((1L, 0L, 0L, 0L), Pantry(city));
        Assert.Empty(Simulator.Advance(city, content, 0).UpkeepConsumed);
        Assert.Equal(1, Simulator.Advance(city, content, 1).UpkeepConsumed[_wood]);
        Assert.Equal(2, city.Supplies.TimberCoverage);

        Assert.Empty(Simulator.Advance(city, content, 172_800, absentFrom: city.Clock).UpkeepConsumed);
        Assert.Equal((0L, 0L, 0L, 0L), Pantry(city));
        Assert.Equal(5, CityQueries.WorkersProvided(city, content));
        Assert.Equal(10, camp.GetStock(_wood));
        Assert.Equal(3, hall.GetStock(_wood));
        Assert.Equal(13, CityQueries.Total(city, content, _wood));
        Assert.Equal(3, city.Buildings.Count);
    }

    /// <summary>Restored paid bread coverage stays intact when no cottage exceeds its own food allowance.</summary>
    [Fact]
    public void Advance_NoCommunalEaters_DoesNotSpendOrUseBreadCoverage()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data => data.Upkeep!.FoundingGraceSeconds = 0));
        CityState city = City(clock: 100, buildings: [Idle(1, "depot", 0, 0), Idle(2, "hut", 1, 0, level: 2),
                Idle(3, "hut", 2, 0), Constructing(4, "lumber_camp", 3, 0, 100, 8_000)],
            supplies: new SupplyState(breadStock: 1, breadCoverage: 27));

        Assert.Empty(Simulator.Advance(city, content, 3_600).UpkeepConsumed);
        Assert.Equal((0L, 1L, 0L, 27L), Pantry(city));
    }

    /// <summary>Integer consumption stays exact when resident-seconds exceed the signed clock range.</summary>
    [Fact]
    public void Advance_LargeCoverageAndDuration_ConsumesInWholeUnitsWithoutOverflow()
    {
        const long unit = 1_000_000_000_000;
        const long elapsed = 2_000_000_000_000_000_001;
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data =>
        {
            data.Upkeep!.FoundingGraceSeconds = 0;
            data.Upkeep.TimberResidentSeconds = unit;
            data.Upkeep.HallCapacities = [20_000_000, 20_000_000];
        }));
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), Constructing(2, "lumber_camp", 1, 0, 0, long.MaxValue)],
            supplies: new SupplyState(timberStock: 20_000_000));

        SettlementReport report = Simulator.Advance(city, content, elapsed);

        Assert.Equal(10_000_001, report.UpkeepConsumed[_wood]);
        Assert.Equal(9_999_999, city.Supplies.TimberStock);
        Assert.Equal(unit - 5, city.Supplies.TimberCoverage);
    }

    /// <summary>Compares stored and paid supply amounts as one tuple across settlements.</summary>
    private static (long Timber, long Bread, long TimberCoverage, long BreadCoverage) Pantry(CityState city) =>
        (city.Supplies.TimberStock, city.Supplies.BreadStock, city.Supplies.TimberCoverage, city.Supplies.BreadCoverage);
}
