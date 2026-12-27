using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// Demolishing a building (M1-06; <c>22</c> → Ownership, <c>04</c> sections 8, 18 and 19): <see cref="CityRules.DemolishBuilding"/> gives
/// back the content's share of the coins paid for it (the fixture: 500 ‰, rounded down), loses the goods inside only when confirmed, frees
/// its workers, and leaves no trip, line, route stop or load that names it. Fixture numbers: a lumber camp costs 20 gold and its level 2 30
/// more; a workshop 40 gold and 10 wood, its cycle takes 2 wood; a depot 15 gold; a post 25 gold; a hut gives 3 workers.
/// </summary>
public sealed class DemolishBuildingTests
{
    /// <summary>The wood item of the fixture.</summary>
    private static readonly ItemId _wood = new("wood");

    /// <summary>Half of the coins paid for a level-2 lumber camp (20 + 30) come back, rounded down, and the building is gone.</summary>
    [Fact]
    public void Demolish_RefundsTheShareOfTheCoinsPaid()
    {
        CityState city = City(purse: 3, buildings: [Idle(1, "lumber_camp", 0, 0, level: 2)]);

        RulesAssert.Moved(CityRules.DemolishBuilding(city, TestContent, 1, confirmLoss: false), spent: "", refunded: "gold=25");

        Assert.Equal((28L, 0), (city.Purse, city.Buildings.Count));
    }

    /// <summary>A refund rounds down: a depot (15 gold) gives 7 back.</summary>
    [Fact]
    public void Demolish_RefundRoundsDown() =>
        RulesAssert.Moved(CityRules.DemolishBuilding(City(buildings: [Idle(1, "depot", 0, 0)]), TestContent, 1, false), spent: "", refunded: "gold=7");

    /// <summary>Content without a refund share gives nothing back.</summary>
    [Fact]
    public void Demolish_WithoutARefundShare_GivesNothingBack()
    {
        GameContent content = ContentAssert.Valid(ContentFixture.ValidWith(data =>
        {
            Extend(data);
            data.Rules!.DemolishRefundPermille = null;
        }));

        RulesAssert.Moved(CityRules.DemolishBuilding(City(buildings: [Idle(1, "depot", 0, 0)]), content, 1, false), spent: "", refunded: "");
    }

    /// <summary>Goods in the store refuse the demolition unless the loss is confirmed; confirmed, they are lost (spent, for the ledger).</summary>
    [Fact]
    public void Demolish_WithGoodsInside_IsRefusedUnlessConfirmed()
    {
        RulesAssert.Rejected(
            MutationErrorCode.GoodsInside,
            City(buildings: [Idle(1, "lumber_camp", 0, 0, store: [("wood", 7)])]),
            city => CityRules.DemolishBuilding(city, TestContent, 1, false));

        CityState confirmed = City(buildings: [Idle(1, "lumber_camp", 0, 0, store: [("wood", 7)])]);
        RulesAssert.Moved(CityRules.DemolishBuilding(confirmed, TestContent, 1, true), spent: "wood=7", refunded: "gold=10");
        Assert.Equal(0, CityQueries.Total(confirmed, TestContent, _wood));
    }

    /// <summary>A running cycle's inputs come back and are lost with the store: refunded, then spent, so the ledger shows both.</summary>
    [Fact]
    public void Demolish_Producing_LosesTheCycleInputsToo()
    {
        CityState city = City(buildings:
        [
            Idle(1, "hut", 0, 4),
            Producing(2, "workshop", 0, 0, 1, 1, 990, 90, 90, 990, 1080, store: [("wood", 3)]),
        ]);

        RulesAssert.Moved(CityRules.DemolishBuilding(city, TestContent, 2, true), spent: "wood=5", refunded: "gold=20 wood=2");
    }

    /// <summary>Its workers become free.</summary>
    [Fact]
    public void Demolish_FreesItsWorkers()
    {
        CityState city = City(buildings: [Idle(1, "hut", 0, 4), Idle(2, "lumber_camp", 0, 0, workers: 2)]);
        Assert.Equal(1, CityQueries.FreeWorkers(city, TestContent));

        RulesAssert.Ok(CityRules.DemolishBuilding(city, TestContent, 2, false));

        Assert.Equal(3, CityQueries.FreeWorkers(city, TestContent));
    }

    /// <summary>
    /// The refusals, in the order of <c>04</c> section 8: unknown; upgrading, or with an upgrade waiting or queued;
    /// a type that can't be demolished; a house whose workers can't leave; the science building while a research runs.
    /// </summary>
    [Fact]
    public void Demolish_Refusals()
    {
        RulesAssert.Rejected(MutationErrorCode.BuildingNotFound, City(buildings: [Idle(1, "depot", 0, 0)]), city => Demolish(city, 9));
        RulesAssert.Rejected(MutationErrorCode.BuildingBusy, City(buildings: [Upgrading(1, "depot", 0, 0, 1, 0, 990, 2000)]), city => Demolish(city, 1));
        RulesAssert.Rejected(
            MutationErrorCode.BuildingBusy,
            City(buildings: [Idle(1, "lumber_camp", 0, 0, needs: [("boards", 2)])]),
            city => Demolish(city, 1));
        RulesAssert.Rejected(
            MutationErrorCode.BuildingBusy,
            City(buildings: [Idle(1, "depot", 0, 0, queuedOrder: 1)], nextQueuedOrder: 2),
            city => Demolish(city, 1));
        RulesAssert.Rejected(
            MutationErrorCode.InsufficientWorkers,
            City(buildings: [Idle(1, "hut", 0, 4), Idle(2, "lumber_camp", 0, 0, workers: 1)]),
            city => Demolish(city, 1));
        RulesAssert.Rejected(
            MutationErrorCode.ResearchInProgress,
            City(buildings: [Idle(1, "school", 0, 0)], activeResearch: new ActiveResearch(new ResearchId("carpentry"), 990, 1090)),
            city => Demolish(city, 1));

        GameContent fixedDepot = ContentAssert.Valid(ContentFixture.ValidWith(data =>
        {
            Extend(data);
            ContentFixture.Building(data, "depot").Demolishable = false;
        }));
        RulesAssert.Rejected(
            MutationErrorCode.NotDemolishable,
            City(buildings: [Idle(1, "depot", 0, 0)]),
            city => CityRules.DemolishBuilding(city, fixedDepot, 1, true));
    }

    /// <summary>Removing an unfinished hut releases its plot without requiring the residents it has yet to provide.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Demolish_UnfinishedHut_RefundsAndFreesItsPlot(bool queued)
    {
        Building site = queued ? Queued(1, "hut", 0, 4, 1) : Constructing(1, "hut", 0, 4, 990, 2000);
        CityState city = City(buildings: [site], nextQueuedOrder: 2);
        Assert.Equal(0, CityQueries.FreeWorkers(city, TestContent));

        RulesAssert.Ok(Demolish(city, 1));

        Assert.Empty(city.Buildings);
        Assert.Equal(0, CityQueries.BuildersBusy(city));
        Assert.Equal(0, CityQueries.FreeWorkers(city, TestContent));
    }

    /// <summary>A house whose workers can leave (enough free workers) is demolished.</summary>
    [Fact]
    public void Demolish_HouseWithFreeWorkers_IsDemolished()
    {
        CityState city = City(buildings: [Idle(1, "hut", 0, 4), Idle(2, "hut", 1, 4), Idle(3, "lumber_camp", 0, 0, workers: 2)]);

        RulesAssert.Ok(Demolish(city, 1));

        Assert.Equal(1, CityQueries.FreeWorkers(city, TestContent));
    }

    /// <summary>A trip from the building ends at once: its load is lost with the building's goods, and its worker is free.</summary>
    [Fact]
    public void Demolish_TripFromIt_EndsAndItsLoadIsLost()
    {
        CityState city = TripCity();
        RulesAssert.Rejected(MutationErrorCode.GoodsInside, TripCity(), c => Demolish(c, 2));

        RulesAssert.Moved(Demolish(city, 2, confirm: true), spent: "wood=4", refunded: "gold=10");

        Assert.Empty(city.Trips);
        Assert.Equal(3, CityQueries.FreeWorkers(city, TestContent));
    }

    /// <summary>A trip to the building ends at once: its load goes back into the source store, nothing is lost.</summary>
    [Fact]
    public void Demolish_TripToIt_LoadGoesBackToTheSource()
    {
        CityState city = TripCity();

        RulesAssert.Moved(Demolish(city, 3), spent: "", refunded: "gold=7");

        Assert.Empty(city.Trips);
        Assert.Equal(4, city.Buildings[1].GetStock(_wood));
    }

    /// <summary>
    /// A trip to the building whose source is nearly full: what fits goes back, the rest is lost with the building (it needs the
    /// confirmation), and the trip ends, so nothing names the building any more.
    /// </summary>
    [Fact]
    public void Demolish_TripToItWithAFullSource_LosesWhatDoesNotFit()
    {
        RulesAssert.Rejected(MutationErrorCode.GoodsInside, FullSourceCity(), city => Demolish(city, 3));
        CityState city = FullSourceCity();

        RulesAssert.Moved(Demolish(city, 3, confirm: true), spent: "wood=2", refunded: "gold=7");

        Assert.Empty(city.Trips);
        Assert.Equal(100, city.Buildings[1].GetStock(_wood));
    }

    /// <summary>A route stop at the building goes; the route keeps its other stops, and the courier starts again from its station.</summary>
    [Fact]
    public void Demolish_RouteStopAtIt_IsRemoved()
    {
        CityState city = CourierCity(
            [Walking(2, 1, 2, 990, 1010, 600, ("wood", 3, 5))],
            routes: [RouteOf(2, 1, (3, [(true, "wood", "all")]), (4, [(false, "wood", "all")]), (5, [(false, "wood", "all")]))]);

        RulesAssert.Ok(Demolish(city, 4));

        Assert.True(city.TryGetRoute(2, 1, out Route? route));
        Assert.Equal([3, 5], route.Stops.Select(stop => stop.BuildingId));
        Assert.Equal((CourierState.AtStation, 0), (city.Couriers[0].State, city.Couriers[0].Loads.Count));
        Assert.Equal(25, city.Buildings[2].GetStock(_wood));
    }

    /// <summary>A route left with fewer than two stops is cleared.</summary>
    [Fact]
    public void Demolish_RouteLeftWithOneStop_IsCleared()
    {
        CityState city = CourierCity([AtStation(2, 1)], routes: [RouteOf(2, 1, (3, [(true, "wood", "all")]), (4, [(false, "wood", "all")]))]);

        RulesAssert.Ok(Demolish(city, 4));

        Assert.Empty(city.Routes);
    }

    /// <summary>A route left with the same building twice in a row is cleared (no two neighbouring stops at one building, <c>04</c> section 19).</summary>
    [Fact]
    public void Demolish_RouteLeftWithRepeatedNeighbours_IsCleared()
    {
        CityState city = CourierCity(
            [AtStation(2, 1)],
            routes: [RouteOf(2, 1, (3, [(true, "wood", "all")]), (4, [(false, "wood", "all")]), (3, [(true, "wood", "all")]), (5, [(false, "wood", "all")]))]);

        RulesAssert.Ok(Demolish(city, 4));

        Assert.Empty(city.Routes);
    }

    /// <summary>A delivery line from or to the building goes; a courier whose running line went starts again from its station.</summary>
    [Fact]
    public void Demolish_LinesNamingIt_AreRemoved()
    {
        CityState city = CourierCity(
            [Walking(2, 1, 2, 990, 1010, 600, ("wood", 3, 5))],
            lines: [Line(1, 2, 1, 3, 4, "wood", 5), Line(2, 2, 1, 3, 5, "wood", 5)]);

        RulesAssert.Ok(Demolish(city, 4));

        Assert.Equal([2], city.DeliveryLines.Select(line => line.Id));
        Assert.Equal((CourierState.AtStation, 25L), (city.Couriers[0].State, city.Buildings[2].GetStock(_wood)));
    }

    /// <summary>A courier's load taken from the building is lost with it, and needs the confirmation.</summary>
    [Fact]
    public void Demolish_LoadTakenFromIt_IsLost()
    {
        RulesAssert.Rejected(
            MutationErrorCode.GoodsInside,
            CourierCity([Walking(2, 1, 2, 990, 1010, 600, ("wood", 4, 5))], routes: [Loop()]),
            city => Demolish(city, 4));
        CityState city = CourierCity([Walking(2, 1, 2, 990, 1010, 600, ("wood", 4, 5))], routes: [Loop()]);

        RulesAssert.Moved(Demolish(city, 4, confirm: true), spent: "wood=5", refunded: "gold=7");

        Assert.Empty(city.Couriers[0].Loads);
    }

    /// <summary>A demolished station's couriers give their loads back and go with its routes and lines; its workers are free.</summary>
    [Fact]
    public void Demolish_Station_RemovesItsCouriersRoutesAndLines()
    {
        CityState city = CourierCity([Walking(2, 1, 1, 990, 1010, 600, ("wood", 3, 5))], routes: [Loop()]);

        RulesAssert.Moved(Demolish(city, 2), spent: "", refunded: "gold=12");

        Assert.Equal((0, 0, 0), (city.Couriers.Count, city.Routes.Count, city.DeliveryLines.Count));
        Assert.Equal(25, city.Buildings[1].GetStock(_wood));
        Assert.Equal(3, CityQueries.FreeWorkers(city, TestContent));
    }

    /// <summary>What a demolition would give back and lose, for the confirmation (<see cref="Demolition.Preview"/>), matches what it does.</summary>
    [Fact]
    public void Preview_MatchesTheDemolition()
    {
        CityState city = TripCity();

        DemolitionPreview preview = Demolition.Preview(city, TestContent, city.Buildings[1]);

        Assert.Equal((10L, "wood=4"), (preview.Refund, string.Join(" ", preview.Lost.Select(lost => $"{lost.Item}={lost.Quantity}"))));
    }

    /// <summary>Demolishes building <paramref name="id"/> of the fixture.</summary>
    private static MutationResult Demolish(CityState city, int id, bool confirm = false) => CityRules.DemolishBuilding(city, TestContent, id, confirm);

    /// <summary>Hut 1, lumber camp 2 at (0,0) and depot 3 at (5,0), with a worker carrying 4 wood from the camp to the depot.</summary>
    private static CityState TripCity() =>
        City(buildings: [Idle(1, "hut", 0, 4), Idle(2, "lumber_camp", 0, 0), Idle(3, "depot", 5, 0)], trips: [Trip(1, 2, 3, "wood", 4, 990, 1010)]);

    /// <summary>Hut 1, lumber camp 2 holding 98 of its 100 wood, depot 3, and a worker carrying 4 wood from the camp to the depot.</summary>
    private static CityState FullSourceCity() =>
        City(
            buildings: [Idle(1, "hut", 0, 4), Idle(2, "lumber_camp", 0, 0, store: [("wood", 98)]), Idle(3, "depot", 5, 0)],
            trips: [Trip(1, 2, 3, "wood", 4, 990, 1010)]);

    /// <summary>The post's loop: take wood at the camp, put it at depot 4.</summary>
    private static Route Loop() => RouteOf(2, 1, (3, [(true, "wood", "all")]), (4, [(false, "wood", "all")]));

    /// <summary>
    /// Hut 1, post 2 with one worker, lumber camp 3 with 20 wood, depots 4 at (5,0) and 5 at (5,4), with the given couriers, routes and lines.
    /// </summary>
    private static CityState CourierCity(Courier[] couriers, Route[]? routes = null, DeliveryLine[]? lines = null) =>
        City(
            buildings:
            [
                Idle(1, "hut", 0, 4), Idle(2, "post", 2, 2, workers: 1), Idle(3, "lumber_camp", 0, 0, store: [("wood", 20)]),
                Idle(4, "depot", 5, 0), Idle(5, "depot", 5, 4),
            ],
            couriers: couriers,
            routes: routes,
            lines: lines);
}
