using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Exercises the hall's separate four-unit pantry through resident trips and ordinary courier routes.</summary>
public sealed class SupplyDeliveryTests
{
    /// <summary>Fixture wood is the timber upkeep good.</summary>
    private static readonly ItemId _wood = new("wood");

    /// <summary>A resident can use the normal all-stock trip to supply the pantry even with no ordinary wood slot.</summary>
    [Fact]
    public void StartTrip_HallHasNoOrdinaryTimberSlot_AcceptsTimberForUpkeep()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data =>
        {
            ContentFixture.Level(data, "depot", 1).Storage!.Remove("wood");
            ContentFixture.Level(data, "depot", 2).Storage!.Remove("wood");
        }));
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 1, 0, store: [("wood", 3)])]);
        RulesAssert.Ok(TripRules.StartTrip(city, content, 2, 1, _wood, All()));

        SettlementReport report = Simulator.Advance(city, content, Assert.Single(city.Trips).ArrivesAt);
        Assert.Equal(3, city.Supplies.TimberStock);
        Assert.Equal(3, report.Moved[_wood]);
        Assert.Empty(report.Delivered);
        Assert.Equal(0, city.Buildings[0].GetStock(_wood));
        Assert.Equal(3, CityQueries.Total(city, content, _wood));
    }

    /// <summary>The hall's waiting upgrade takes its two units first and only the surplus goes into the pantry.</summary>
    [Fact]
    public void Advance_LastUpgradeMaterials_PantryReceivesOnlySurplus()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data =>
            ContentFixture.Level(data, "depot", 2).UpgradeCost!["wood"] = 2));
        Building hall = Idle(1, "depot", 0, 0);
        CityState city = City(clock: 0, purse: 100, buildings: [hall, Idle(2, "lumber_camp", 1, 0, store: [("wood", 6)])]);
        RulesAssert.Ok(CityRules.UpgradeBuilding(city, content, hall.Id));
        RulesAssert.Ok(TripRules.StartTrip(city, content, 2, hall.Id, _wood, All()));

        SettlementReport report = Simulator.Advance(city, content, Assert.Single(city.Trips).ArrivesAt);

        Assert.Equal(BuildingPhase.Upgrading, hall.Phase);
        Assert.Empty(hall.Needs);
        Assert.Equal(2, report.Delivered[_wood]);
        Assert.Equal(4, report.Moved[_wood]);
        Assert.Equal(4, city.Supplies.TimberStock);
        Assert.Equal(0, hall.GetStock(_wood));
        Assert.Equal(4, CityQueries.Total(city, content, _wood));
        RulesAssert.Rejected(MutationErrorCode.NothingToCarry, city, c => TripRules.StartTrip(c, content, hall.Id, 2, _wood, All()));
    }

    /// <summary>The current hall level controls available space and excess goods return to the sender.</summary>
    [Fact]
    public void Advance_FullPantry_ReturnsOverflowUntilTheHallUpgradeCompletes()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep());
        Building hall = Idle(1, "depot", 0, 0);
        Building camp = Idle(2, "lumber_camp", 1, 0, store: [("wood", 12)]);
        CityState city = City(clock: 0, purse: 100, buildings: [hall, camp]);
        RulesAssert.Ok(CityRules.UpgradeBuilding(city, content, hall.Id));
        RulesAssert.Ok(TripRules.StartTrip(city, content, camp.Id, hall.Id, _wood, All()));

        long arrives = Assert.Single(city.Trips).ArrivesAt;
        Assert.True(arrives < hall.PhaseEndsAt);
        Simulator.Advance(city, content, arrives);
        Assert.Equal(4, city.Supplies.TimberStock);
        Trip returning = Assert.Single(city.Trips);
        Assert.Equal(TripLeg.ToSource, returning.Leg);
        Assert.Equal(2, returning.Quantity);
        Simulator.Advance(city, content, Math.Max(returning.ArrivesAt, hall.PhaseEndsAt!.Value) - city.Clock);
        Assert.Equal(2, hall.Level);
        Assert.Equal(8, camp.GetStock(_wood));

        RulesAssert.Ok(TripRules.StartTrip(city, content, camp.Id, hall.Id, _wood, All()));
        Simulator.Advance(city, content, Assert.Single(city.Trips).ArrivesAt - city.Clock);
        Assert.Equal(10, city.Supplies.TimberStock);
        Assert.Equal(0, hall.GetStock(_wood));
        Assert.Equal(12, CityQueries.Total(city, content, _wood));
    }

    /// <summary>A courier route uses the same pantry and keeps the portion that did not fit.</summary>
    [Fact]
    public void Advance_CourierPut_DepositsBreadAndKeepsExcess()
    {
        GameContent content = ContentAssert.Valid(UpkeepContentTests.WithUpkeep());
        Building hall = Idle(1, "depot", 0, 0);
        Building source = Idle(2, "workshop", 1, 0);
        Building post = Idle(3, "post", 2, 0, workers: 1);
        Courier courier = Walking(post.Id, 1, 2, 0, 4, load: ("boards", source.Id, 5));
        CityState city = City(clock: 0, buildings: [hall, source, post], couriers: [courier],
            routes: [RouteOf(post.Id, 1, (source.Id, [(true, "boards", "all")]), (hall.Id, [(false, "boards", "all")]))]);
        ItemId bread = new("boards");

        SettlementReport report = Simulator.Advance(city, content, 4);

        Assert.Equal(4, city.Supplies.BreadStock);
        Assert.Equal(4, report.Moved[bread]);
        Assert.Equal(1, courier.CarriedOf(bread));
        Assert.Equal(0, hall.GetStock(bread));
        Assert.Equal(5, CityQueries.Total(city, content, bread));
    }

    /// <summary>The standard all-stock amount preset used for supply trips in the fixture.</summary>
    private static Amount All()
    {
        Assert.True(Amount.TryParse("all", out Amount? all));
        return all!;
    }
}
