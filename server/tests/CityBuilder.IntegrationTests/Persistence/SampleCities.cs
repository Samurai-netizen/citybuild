using CityBuilder.Application.Cities;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;

namespace CityBuilder.IntegrationTests.Persistence;

/// <summary>
/// Cities for the persistence tests, built straight from the engine's constructors (no content needed: the mapping doesn't read it), and a
/// text form of a city so two cities compare in one assertion that shows the first difference.
/// </summary>
internal static class SampleCities
{
    /// <summary>The id of every sample city.</summary>
    public static readonly Guid CityId = new("c17e0000-0000-4000-8000-000000000001");

    /// <summary>The owner of every sample city.</summary>
    public static readonly Guid PlayerId = new("91a7e400-0000-4000-8000-000000000001");

    /// <summary>The city clock of <see cref="Full"/>.</summary>
    public const long Clock = 420;

    /// <summary>The id of the constructing building in <see cref="Full"/>.</summary>
    public const int ConstructingId = 1;

    /// <summary>The id of the upgrading building in <see cref="Full"/>.</summary>
    public const int UpgradingId = 2;

    /// <summary>The id of the idle building in <see cref="Full"/>.</summary>
    public const int IdleId = 3;

    /// <summary>The id of the producing building with workers in <see cref="Full"/>.</summary>
    public const int ProducingId = 4;

    /// <summary>The id of the producing building whose cycle is frozen (no workers, no end) in <see cref="Full"/>.</summary>
    public const int FrozenId = 5;

    /// <summary>The id of the producing building whose cycle started at clock 0 in <see cref="Full"/>.</summary>
    public const int StartedAtZeroId = 6;

    /// <summary>The id of the construction site (constructing without a timer, waiting for goods; CR-0008) in <see cref="Full"/>.</summary>
    public const int SiteId = 8;

    /// <summary>The id of the courier station with two couriers and two routes (CR-0008) in <see cref="Full"/>.</summary>
    public const int StationId = 9;

    /// <summary>
    /// A city in era 2 with something in every field: 250 coins in the purse, goods in three stores, a building in each phase (constructing,
    /// upgrading, idle with an upgrade waiting for planks, producing, a frozen cycle with a null end, a cycle started at clock 0, a construction
    /// site waiting for logs), the research <c>masonry</c> completed at clock 120 and <c>forestry</c> running, roads at (2, 1) level 1, (3, 1)
    /// level 2 and (4, 0) level 1 (given out of order), trip 1 carrying 2 logs (the next trip id 3: trip 2 has arrived), a courier station
    /// with courier 1 walking to stop 2 with logs and planks from two buildings and courier 2 resting with logs, and routes for both slots
    /// (every amount form), the next building id above the highest one, state version 7.
    /// </summary>
    public static CityAggregate Full()
    {
        Building[] buildings =
        [
            new(ConstructingId, new BuildingTypeId("cottage"), 0, 0, 1, 0, BuildingPhase.Constructing, 400, 700, 0, 0, 0, 0),
            new(UpgradingId, new BuildingTypeId("woodcutter"), 1, 0, 1, 1, BuildingPhase.Upgrading, 200, 500, 2, 0, 0, 0, Goods(("logs", 3))),
            new(IdleId, new BuildingTypeId("sawmill"), 2, 0, 2, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, Goods(("logs", 2)), Goods(("planks", 5))),
            new(ProducingId, new BuildingTypeId("woodcutter"), 3, 0, 1, 2, BuildingPhase.Producing, 300, 440, 0, 120, 80, 400, Goods(("logs", 7))),
            new(FrozenId, new BuildingTypeId("quarry"), 0, 1, 1, 0, BuildingPhase.Producing, 350, null, 0, 60, 60, 350),
            new(StartedAtZeroId, new BuildingTypeId("farm"), 1, 1, 1, 1, BuildingPhase.Producing, 0, 600, 0, 600, 600, 0),
            new(SiteId, new BuildingTypeId("sawmill"), 2, 2, 1, 0, BuildingPhase.Constructing, 0, null, 0, 0, 0, 0, null, Goods(("logs", 10))),
            new(StationId, new BuildingTypeId("courier_station"), 3, 3, 1, 2, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
        ];
        var state = new CityState(
            Clock,
            era: 2,
            nextBuildingId: 10,
            purse: 250,
            buildings,
            [new ResearchId("masonry")],
            new ActiveResearch(new ResearchId("forestry"), 300, 86_700),
            [new RoadTile(4, 0, 1), new RoadTile(2, 1, 1), new RoadTile(3, 1, 2)],
            [
                new Trip(1, ProducingId, IdleId, new ItemId("logs"), 2, 410, 430),
                // Waiting at its source with 3 logs its full store can't take yet (M0-C-3).
                new Trip(2, ProducingId, IdleId, new ItemId("logs"), 3, 380, 400, remaining: 0, leg: TripLeg.Waiting),
            ],
            nextTripId: 3,
            couriers:
            [
                new Courier(StationId, 1, CourierState.Walking, 2, 400, 430, 500,
                    [new CourierLoad(new ItemId("logs"), ProducingId, 3), new CourierLoad(new ItemId("planks"), IdleId, 1)]),
                new Courier(StationId, 2, CourierState.Resting, 0, null, null, 0, [new CourierLoad(new ItemId("logs"), UpgradingId, 2)]),
            ],
            routes:
            [
                Route(StationId, 1, (ProducingId, [(true, "logs", "half"), (true, "planks", "all")]), (IdleId, [(false, "logs", "all")])),
                Route(StationId, 2, (IdleId, [(true, "planks", "50%")]), (SiteId, [(false, "planks", "3")])),
            ]);

        return new CityAggregate(CityId, PlayerId, state, [new(new ResearchId("masonry"), 120)], 1_790_000_000, 7, "content-1", LastSeen);
    }

    /// <summary>
    /// <see cref="Full"/> later, at clock 90 000: 240 coins; the producing building finished its cycle and its logs went (its store row stays,
    /// at 0), the idle one is gone and a new one (id 7) is under construction on the tile of the road at (2, 1), which was removed; the site got
    /// 6 of its logs and holds a plank; trip 1 has arrived; the road at (3, 1) is gone, the one at (4, 0) is at level 2, and a new one lies at
    /// (5, 5); <c>forestry</c> completed at its end and <c>carpentry</c> waits for 4 planks; the station has one worker: courier 1 stands
    /// at the station with nothing, courier 2 is gone, slot 1's route has a third stop and slot 2's lost its route. Ids as in <see cref="Full"/>.
    /// </summary>
    /// <param name="stateVersion">The version the city was loaded with; <see cref="Full"/>'s 7 by default.</param>
    public static CityAggregate Later(long stateVersion = 7)
    {
        CityAggregate full = Full();
        Building[] buildings =
        [
            .. full.State.Buildings.Where(building => building.Id is not (IdleId or ProducingId or SiteId or StationId)).Select(CityCopy),
            new(StationId, new BuildingTypeId("courier_station"), 3, 3, 1, 1, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(ProducingId, new BuildingTypeId("woodcutter"), 3, 0, 1, 2, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(7, new BuildingTypeId("cottage"), 2, 1, 1, 0, BuildingPhase.Constructing, 89_000, 89_900, 0, 0, 0, 0),
            new(SiteId, new BuildingTypeId("sawmill"), 2, 2, 1, 0, BuildingPhase.Constructing, 0, null, 0, 0, 0, 0, Goods(("planks", 1)), Goods(("logs", 4))),
        ];
        var state = new CityState(
            90_000,
            full.State.Era,
            full.State.NextBuildingId,
            purse: 240,
            buildings,
            [new ResearchId("masonry"), new ResearchId("forestry")],
            new ActiveResearch(new ResearchId("carpentry"), null, null, Goods(("planks", 4))),
            [new RoadTile(4, 0, 2), new RoadTile(5, 5, 1)],
            nextTripId: 3,
            couriers: [new Courier(StationId, 1, CourierState.AtStation, 0, null, null, 500)],
            routes: [Route(StationId, 1, (ProducingId, [(true, "logs", "half")]), (7, [(false, "logs", "all")]), (SiteId, [(false, "logs", "quarter")]))]);
        KeyValuePair<ResearchId, long>[] completedAt = [new(new ResearchId("masonry"), 120), new(new ResearchId("forestry"), 86_700)];

        return new CityAggregate(
            full.CityId, full.PlayerId, state, completedAt, full.LastSettledUnixSec, stateVersion, full.ContentVersion, full.LastSeenUnixSec);
    }

    /// <summary>
    /// A city whose times, labor and quantities are all beyond 32 bits (above <see cref="int.MaxValue"/>), so only <c>bigint</c> columns keep
    /// them: city clock 5 000 000 420, a constructing building, a producing one with a cycle of 5 000 000 000 worker-seconds, a frozen one,
    /// 9 000 000 000 coins, 2 200 000 000 logs in the producer's store, <c>masonry</c> completed at 4 999 999 000 and <c>forestry</c> running,
    /// last settled at 3 000 000 000 (a server second in 2065). Ids as in <see cref="Full"/>.
    /// </summary>
    public static CityAggregate BeyondThirtyTwoBits()
    {
        const long clock = 5_000_000_420;
        Building[] buildings =
        [
            new(ConstructingId, new BuildingTypeId("cottage"), 0, 0, 1, 0, BuildingPhase.Constructing, clock - 20, clock + 3_000_000_000, 0, 0, 0, 0),
            new(ProducingId, new BuildingTypeId("woodcutter"), 3, 0, 1, 2, BuildingPhase.Producing, clock - 100, clock - 20 + 2_000_000_000, 0,
                5_000_000_000, 4_000_000_000, clock - 20, Goods(("logs", 2_200_000_000))),
            new(FrozenId, new BuildingTypeId("quarry"), 0, 1, 1, 0, BuildingPhase.Producing, clock - 50, null, 0, 4_500_000_000, 4_400_000_000,
                clock - 50),
        ];
        var state = new CityState(
            clock,
            era: 2,
            nextBuildingId: 9,
            purse: 9_000_000_000,
            buildings,
            [new ResearchId("masonry")],
            new ActiveResearch(new ResearchId("forestry"), clock - 300, clock + 2_500_000_000));

        return new CityAggregate(
            CityId, PlayerId, state, [new(new ResearchId("masonry"), 4_999_999_000)], 3_000_000_000, 7, "content-1");
    }

    /// <summary>The city as a load returns it after one save: the same values with the next state version.</summary>
    /// <param name="city">The city that was saved.</param>
    public static CityAggregate Saved(CityAggregate city) =>
        new(city.CityId, city.PlayerId, city.State, city.ResearchCompletedAt, city.LastSettledUnixSec, city.StateVersion + 1, city.ContentVersion,
            city.LastSeenUnixSec);

    /// <summary>
    /// The full city's last-seen second: 100 s before it was last settled, so a mapping that writes the settled second into
    /// <c>last_seen_unix</c> shows.
    /// </summary>
    public const long LastSeen = 1_789_999_900;

    /// <summary>The id of the queued construction in <see cref="Queued"/> (CR-0013).</summary>
    public const int QueuedConstructionId = 3;

    /// <summary>The id of the producing building whose upgrade is queued in <see cref="Queued"/> (CR-0013).</summary>
    public const int QueuedUpgradeId = 4;

    /// <summary>
    /// A city with a builder queue (CR-0013): two buildings under construction keep both builders busy, a woodcutter waits in the queue as
    /// order 5 (id 3), and the upgrade of a producing woodcutter (id 4) waits as order 4; the next queued order is 6 (orders 1 to 3 have
    /// started).
    /// </summary>
    public static CityAggregate Queued()
    {
        Building[] buildings =
        [
            new(1, new BuildingTypeId("cottage"), 0, 0, 1, 0, BuildingPhase.Constructing, 400, 700, 0, 0, 0, 0),
            new(2, new BuildingTypeId("cottage"), 1, 0, 1, 0, BuildingPhase.Constructing, 400, 800, 0, 0, 0, 0),
            new(QueuedConstructionId, new BuildingTypeId("woodcutter"), 2, 0, 1, 0, BuildingPhase.Queued, 0, null, 0, 0, 0, 0, queuedOrder: 5),
            new(QueuedUpgradeId, new BuildingTypeId("woodcutter"), 3, 0, 1, 2, BuildingPhase.Producing, 300, 440, 0, 120, 80, 400, Goods(("logs", 7)), queuedOrder: 4),
        ];
        var state = new CityState(Clock, 1, 5, 40, buildings, [], activeResearch: null, nextQueuedOrder: 6);
        return new CityAggregate(CityId, PlayerId, state, [], 1_790_000_000, 3, "content-1");
    }

    /// <summary>
    /// A city with walkers that wait for a path (M1-03): trip 1 waits at its source (nothing carried, 5 logs to fetch), trip 2 at its target
    /// with 3 logs to carry back, trip 3 at its target, empty, with 4 to fetch; the station's courier 1 waits at the woodcutter (4) for stop 2
    /// of its route, courier 2 waits at the sawmill (3) to walk home, with 2 logs.
    /// </summary>
    public static CityAggregate Blocked()
    {
        Building[] buildings =
        [
            new(IdleId, new BuildingTypeId("sawmill"), 2, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, Goods(("logs", 2))),
            new(ProducingId, new BuildingTypeId("woodcutter"), 3, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, Goods(("logs", 9))),
            new(StationId, new BuildingTypeId("courier_station"), 3, 3, 1, 2, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
        ];
        var state = new CityState(
            Clock,
            era: 1,
            nextBuildingId: 10,
            purse: 50,
            buildings,
            [],
            activeResearch: null,
            trips:
            [
                new Trip(1, ProducingId, IdleId, new ItemId("logs"), 0, 380, 400, remaining: 5, leg: TripLeg.BlockedAtSource),
                new Trip(2, ProducingId, IdleId, new ItemId("logs"), 3, 390, 410, remaining: 0, leg: TripLeg.BlockedAtTarget),
                new Trip(3, ProducingId, IdleId, new ItemId("logs"), 0, 395, 415, remaining: 4, leg: TripLeg.BlockedAtTarget),
            ],
            nextTripId: 4,
            couriers:
            [
                new Courier(StationId, 1, CourierState.Blocked, 2, null, null, 500, waitsAt: ProducingId),
                new Courier(StationId, 2, CourierState.Blocked, 0, null, null, 300, [new CourierLoad(new ItemId("logs"), ProducingId, 2)], waitsAt: IdleId),
            ],
            routes: [Route(StationId, 1, (ProducingId, [(true, "logs", "all")]), (IdleId, [(false, "logs", "all")]))]);
        return new CityAggregate(CityId, PlayerId, state, [], 1_790_000_000, 2, "content-1");
    }

    /// <summary>
    /// A city with a Chronicle (M1-04): chapter 2 open, goals <c>g_hut</c> completed at 100 and claimed at 150, <c>g_wood</c> completed at
    /// 200 and not claimed; 12 logs and 3 planks produced, with the baseline of chapter 2 at 9 logs; 3 orders and 1 caravan fulfilled; the town
    /// named Newford; the decorations <c>flag</c> (1) and <c>lamp</c> (2) owned, and <c>lamp</c> at (3,4) and <c>flag</c> at (1,2) placed (M1-06).
    /// </summary>
    public static CityAggregate Chronicled()
    {
        var chronicle = new ChronicleState(
            2,
            [new GoalRecord(new GoalId("g_wood"), 200), new GoalRecord(new GoalId("g_hut"), 100, 150)],
            Goods(("logs", 12), ("planks", 3)),
            Goods(("logs", 9)),
            ordersFulfilled: 3,
            caravansFulfilled: 1,
            townNamed: true);
        var state = new CityState(
            Clock, 1, 1, 40, [], [], activeResearch: null, chronicle: chronicle,
            ownedDecorations: [KeyValuePair.Create(new DecorationId("lamp"), 2L), KeyValuePair.Create(new DecorationId("flag"), 1L)],
            placedDecorations: [new PlacedDecoration(new DecorationId("lamp"), 3, 4), new PlacedDecoration(new DecorationId("flag"), 1, 2)],
            townName: "Newford");
        return new CityAggregate(CityId, PlayerId, state, [], 1_790_000_000, 4, "content-1");
    }

    /// <summary>
    /// A city with an open order board (M1-05): seed −7, clock origin 1 789 999 580; slot 0 holds order 4 (forester, 20 logs, 52 coins, at
    /// 300), slot 1 is empty until 900, slot 2 holds order 6 (quartermaster, 5 planks and 10 logs, 60 coins, at 400); the next order is 7;
    /// caravan 2 is in town (river trader, 30 planks and 60 logs, 540 coins, the bench, at 350), the next arrives at 86 400, two have arrived.
    /// </summary>
    public static CityAggregate Traded()
    {
        var board = new OrderBoard(
            -7,
            1_789_999_580,
            true,
            [
                new OrderSlot(new MerchantOrder(4, new MerchantId("woodmonger"), Goods(("logs", 20)), 52, 300)),
                new OrderSlot(900),
                new OrderSlot(new MerchantOrder(6, new MerchantId("quartermaster"), Goods(("logs", 10), ("planks", 5)), 60, 400)),
            ],
            7,
            new MerchantOrder(2, new MerchantId("river_trader"), Goods(("logs", 60), ("planks", 30)), 540, 350, new DecorationId("bench")),
            86_400,
            2);
        var state = new CityState(Clock, 1, 1, 40, [], [], activeResearch: null, orders: board);
        return new CityAggregate(CityId, PlayerId, state, [], 1_790_000_000, 5, "content-1");
    }

    /// <summary>A new city: clock 0, era 1, no coins, buildings or research, state version 0.</summary>
    public static CityAggregate Empty()
    {
        var state = new CityState(0, 1, 1, 0, [], [], activeResearch: null);
        return new CityAggregate(CityId, PlayerId, state, [], 1_790_000_000, 0, "content-1");
    }

    /// <summary>One order as text: number, merchant, goods, price, second and decoration.</summary>
    private static string Card(MerchantOrder order) =>
        $"#{order.Number} {order.Merchant} " + string.Join(" ", order.Goods.Select(good => $"{good.Item}={good.Quantity}")) +
        $" for {order.Price} at {order.CreatedAt} decoration {order.Decoration}";

    /// <summary>Every stored value of the city as text, field by field.</summary>
    /// <param name="city">The city.</param>
    /// <returns>One line per part of the city.</returns>
    public static string Describe(CityAggregate city)
    {
        CityState state = city.State;
        IEnumerable<string> lines =
        [
            $"city {city.CityId} player {city.PlayerId} settled {city.LastSettledUnixSec} seen {city.LastSeenUnixSec} version {city.StateVersion} content {city.ContentVersion}",
            $"clock {state.Clock}, era {state.Era}, next id {state.NextBuildingId}, purse {state.Purse}, next trip {state.NextTripId}, next queued {state.NextQueuedOrder}",
            "research done " + string.Join(", ", city.ResearchCompletedAt.Select(done => $"{done.Key}@{done.Value}")),
            "research done (state) " + string.Join(", ", state.CompletedResearch),
            state.ActiveResearch is null
                ? "no active research"
                : $"research {state.ActiveResearch.Id} {state.ActiveResearch.StartedAt}..{state.ActiveResearch.EndsAt} needs {Text(state.ActiveResearch.Needs)}",
            .. state.Buildings.Select(building =>
                $"#{building.Id} {building.TypeId} ({building.X},{building.Y}) L{building.Level} w{building.AssignedWorkers} {building.Phase} " +
                $"{building.PhaseStartedAt}..{building.PhaseEndsAt?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "frozen"} " +
                $"target {building.TargetLevel} labor {building.CycleLabor}/{building.LaborRemaining} segment {building.SegmentStartedAt} " +
                $"store {Text(building.Store)} needs {Text(building.Needs)} queued {building.QueuedOrder}"),
            "roads " + string.Join(", ", state.Roads.Select(road => $"({road.X},{road.Y}) L{road.Level}")),
            "trips " + string.Join(", ", state.Trips.Select(trip =>
                $"{trip.Id} {trip.SourceId}->{trip.TargetId} {trip.Item}={trip.Quantity} {trip.DepartedAt}..{trip.ArrivesAt} {trip.Leg} remaining {trip.Remaining}")),
            .. state.Couriers.Select(courier =>
                $"courier {courier.StationId}/{courier.Slot} {courier.State} to {courier.ToStop} {courier.DepartedAt}..{courier.ArrivesAt} waits at {courier.WaitsAt} " +
                $"stamina {courier.Stamina} load " + string.Join(" ", courier.Loads.Select(part => $"{part.Item}@{part.FromId}={part.Quantity}"))),
            .. state.Routes.Select(route => $"route {route.StationId}/{route.Slot} " + string.Join(" ", route.Stops.Select(stop =>
                $"{stop.BuildingId}[" + string.Join("; ", stop.Actions.Select(action => $"{action.Kind} {action.Item} {action.Amount}")) + "]"))),
            $"chronicle chapter {state.Chronicle.OpenChapter} orders {state.Chronicle.OrdersFulfilled} caravans {state.Chronicle.CaravansFulfilled} " +
                $"named {state.Chronicle.TownNamed} produced {Text(state.Chronicle.Produced)} baseline {Text(state.Chronicle.Baseline)}",
            "goals " + string.Join(", ", state.Chronicle.Goals.Select(goal => $"{goal.Id}@{goal.CompletedAt}/{goal.ClaimedAt}")),
            "decorations " + string.Join(", ", state.OwnedDecorations.Select(pair => $"{pair.Key}={pair.Value}")),
            "placed " + string.Join(", ", state.PlacedDecorations.Select(placed => $"{placed.Id}@({placed.X},{placed.Y})")),
            $"town name {state.TownName ?? "(none)"}",
            $"orders seed {state.Orders.Seed} origin {state.Orders.ClockOriginUnixSec} open {state.Orders.IsOpen} next {state.Orders.NextOrderNumber} " +
                $"caravan next {state.Orders.NextCaravanAt} arrived {state.Orders.CaravansArrived}",
            .. state.Orders.Slots.Select((slot, index) => $"slot {index} " + (slot.Order is null ? $"empty until {slot.RefillAt}" : Card(slot.Order))),
            "caravan " + (state.Orders.Caravan is null ? "none" : Card(state.Orders.Caravan)),
        ];
        return string.Join("\n", lines);
    }

    /// <summary>A route of a station's slot over stops written as (building, actions), each action as (take?, good, amount text).</summary>
    /// <param name="stationId">The courier station's id.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="stops">The stops.</param>
    /// <returns>The route.</returns>
    public static Route Route(int stationId, int slot, params (int BuildingId, (bool Take, string Item, string Amount)[] Actions)[] stops) =>
        new(stationId, slot, stops.Select(stop => new RouteStop(stop.BuildingId, stop.Actions.Select(action => new RouteAction(
            action.Take ? RouteActionKind.Take : RouteActionKind.Put,
            new ItemId(action.Item),
            Amount.TryParse(action.Amount, out Amount? amount) ? amount : throw new ArgumentException("Not an amount: " + action.Amount))))));

    /// <summary>Goods and quantities as the engine's pairs, for a store or a project's needs.</summary>
    /// <param name="goods">The goods.</param>
    /// <returns>The pairs.</returns>
    public static KeyValuePair<ItemId, long>[] Goods(params (string Item, long Quantity)[] goods) =>
        [.. goods.Select(good => new KeyValuePair<ItemId, long>(new ItemId(good.Item), good.Quantity))];

    /// <summary>Quantities as <c>item=quantity</c> joined by spaces, in their (ordinal) order.</summary>
    /// <param name="amounts">The quantities.</param>
    /// <returns>The text; empty for none.</returns>
    private static string Text(IReadOnlyDictionary<ItemId, long> amounts) => string.Join(" ", amounts.Select(amount => $"{amount.Key}={amount.Value}"));

    /// <summary>A new building object with the same values, so two cities never share one (the engine changes buildings in place).</summary>
    /// <param name="building">The building.</param>
    /// <returns>The copy.</returns>
    private static Building CityCopy(Building building) => new(
        building.Id, building.TypeId, building.X, building.Y, building.Level, building.AssignedWorkers, building.Phase, building.PhaseStartedAt,
        building.PhaseEndsAt, building.TargetLevel, building.CycleLabor, building.LaborRemaining, building.SegmentStartedAt, building.Store.ToArray(),
        building.Needs.ToArray());
}
