using System;
using System.Collections.Generic;
using System.Linq;
using CityBuilder.Client.Net;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Net
{
    /// <summary>
    /// The snapshot DTOs (<c>05</c> Snapshot) against real answers of the development server: <c>snapshot-*.json</c> in
    /// <c>Tests/Fixtures</c>. Each fixture must read, hold the values the request that made it should give, and write back to the same JSON.
    /// </summary>
    public sealed class SnapshotDtoTests
    {
        /// <summary>The reader and writer under test.</summary>
        private readonly ApiJson _json = new ApiJson();

        /// <summary>
        /// Every snapshot fixture reads, and writing the DTO again gives the same text, byte for byte: the DTOs mirror the answer member
        /// for member and in the server's order, nulls included.
        /// </summary>
        [Test]
        public void EverySnapshotFixture_ReadsAndWritesBackToTheSameJson([ValueSource(nameof(SnapshotFixtureNames))] string name)
        {
            string text = Fixtures.Read(name);

            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(text);

            Assert.That(snapshot, Is.Not.Null);
            Assert.That(_json.Serialize(snapshot), Is.EqualTo(text), name + " does not round trip");
        }

        /// <summary>The names of every <c>snapshot-*.json</c> fixture.</summary>
        public static string[] SnapshotFixtureNames()
        {
            return Fixtures.Names("snapshot-");
        }

        /// <summary>
        /// A starter city: coins in the purse and no goods (CR-0008), no buildings, roads, trips or research, <c>requestId</c> null because
        /// <c>GET /city</c> is no command.
        /// </summary>
        [Test]
        public void CityStart_HasTheStarterCityAndNoRequestId()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-city-start.json"));

            Assert.That(snapshot.RequestId, Is.Null);
            Assert.That(snapshot.ContentVersion, Is.EqualTo("mvp-2"));
            Assert.That(snapshot.City.Era, Is.EqualTo(1));
            Assert.That(snapshot.City.Purse, Is.EqualTo(800L));
            Assert.That(snapshot.City.Totals, Is.EqualTo(new Dictionary<string, long> { ["coins"] = 800, ["logs"] = 0, ["planks"] = 0 }));
            Assert.That(snapshot.City.Buildings, Is.Empty);
            Assert.That(snapshot.City.Roads, Is.Empty);
            Assert.That(snapshot.City.Trips, Is.Empty);
            Assert.That(snapshot.City.Research.Needs, Is.Empty);
            Assert.That(snapshot.City.Research.ActiveId, Is.Null);
            Assert.That(snapshot.City.Research.StartedAt, Is.Null);
            Assert.That(snapshot.City.Research.Completed, Is.Empty);
        }

        /// <summary>
        /// The <c>roads</c> list in the server's form (<c>x</c>, <c>y</c>, <c>level</c>, sorted by tile) reads into its DTOs and writes back to the same
        /// text (CR-0008).
        /// </summary>
        [Test]
        public void Roads_ReadAndWriteBackToTheSameJson()
        {
            const string roads = "\"roads\":[{\"x\":1,\"y\":3,\"level\":2},{\"x\":4,\"y\":0,\"level\":1}]";
            string text = Fixtures.Read("snapshot-city-start.json").Replace("\"roads\":[]", roads);
            Assert.That(text, Does.Contain(roads), "the fixture changed: update this test");

            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(text);

            Assert.That(snapshot.City.Roads.ConvertAll(road => (road.X, road.Y, road.Level)), Is.EqualTo(new[] { (1, 3, 2), (4, 0, 1) }));
            Assert.That(_json.Serialize(snapshot), Is.EqualTo(text));
        }

        /// <summary>
        /// An Era I answer (M1-03) reads its map members: each road says its kind, the city lists its open areas (the start area only), and it
        /// says whether it is chartered.
        /// </summary>
        [Test]
        public void PlaceRoads_ShowsTheRoadKindsAndTheOpenAreas()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-place-roads.json"));

            Assert.That(
                snapshot.City.Roads.ConvertAll(road => (road.X, road.Y, road.Kind)),
                Is.EqualTo(new[] { (10, 5, (RoadKindDto?)RoadKindDto.Road), (11, 5, (RoadKindDto?)RoadKindDto.Road) }));
            Assert.That(snapshot.City.OpenAreas, Is.EqualTo(new[] { "A" }));
            Assert.That(snapshot.City.Chartered, Is.False);
            Assert.That((snapshot.City.Builders.Queued, snapshot.City.Builders.QueueLength), Is.EqualTo((0, 2)));
        }

        /// <summary>An M0 answer has no road kinds and no open areas: they read as <c>null</c> (every tile open, every road a road).</summary>
        [Test]
        public void AnM0Answer_HasNoRoadKindsOrOpenAreas()
        {
            const string roads = "\"roads\":[{\"x\":1,\"y\":3,\"level\":2}]";
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-city-start.json").Replace("\"roads\":[]", roads));

            Assert.That((snapshot.City.OpenAreas, snapshot.City.Chartered, snapshot.City.Roads[0].Kind), Is.EqualTo(((List<string>)null, (bool?)null, (RoadKindDto?)null)));
        }

        /// <summary>A command's snapshot carries the command's request id, and the replay of a command is the same text and so the same snapshot.</summary>
        [Test]
        public void PlaceBuilding_CarriesTheRequestId_AndItsReplayIsIdentical()
        {
            string first = Fixtures.Read("snapshot-command-place-building.json");
            string replay = Fixtures.Read("snapshot-replay-place-building.json");

            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(first);

            Assert.That(snapshot.RequestId, Is.Not.Null.And.Not.EqualTo(Guid.Empty));
            Assert.That(snapshot.City.Buildings, Has.Count.EqualTo(1));
            Assert.That(snapshot.City.Buildings[0].Phase, Is.EqualTo(BuildingPhaseDto.Constructing));
            Assert.That(replay, Is.EqualTo(first), "a replay is the stored answer byte for byte (05 Idempotency rules)");
        }

        /// <summary>A running research shows its id and its start and end second.</summary>
        [Test]
        public void StartResearch_ShowsTheRunningResearch()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-start-research.json"));

            Assert.That(snapshot.City.Research.ActiveId, Is.EqualTo("trade_charter"));
            Assert.That(snapshot.City.Research.EndsAt - snapshot.City.Research.StartedAt, Is.EqualTo(600L));
        }

        /// <summary>
        /// A city with a producer: phases read as enums, a running cycle has an end time and no stall reason, a house says <c>NoRecipe</c>, the
        /// producer's store and limits read, and a construction site waits for goods with no end time (CR-0008).
        /// </summary>
        [Test]
        public void CityProducing_ReadsPhasesStallReasonsStoresAndTheSite()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-city-producing.json"));

            SnapshotBuildingDto house = snapshot.City.Buildings[0];
            SnapshotBuildingDto woodcutter = snapshot.City.Buildings[1];
            SnapshotBuildingDto site = snapshot.City.Buildings[3];
            Assert.That(house.Phase, Is.EqualTo(BuildingPhaseDto.Idle));
            Assert.That(house.StallReason, Is.EqualTo("NoRecipe"));
            Assert.That(house.PhaseEndsAt, Is.Null);
            Assert.That(house.Store, Is.Empty);
            Assert.That(house.StoreLimits, Is.Empty);
            Assert.That(house.Needs, Is.Empty);
            Assert.That(house.Project, Is.Null);
            Assert.That(woodcutter.TypeId, Is.EqualTo("woodcutter"));
            Assert.That(woodcutter.Phase, Is.EqualTo(BuildingPhaseDto.Producing));
            Assert.That(woodcutter.StallReason, Is.Null);
            Assert.That(woodcutter.PhaseEndsAt, Is.Not.Null);
            Assert.That(woodcutter.Store["logs"], Is.EqualTo(4L));
            Assert.That(woodcutter.StoreLimits["logs"], Is.EqualTo(40L));
            Assert.That((site.TypeId, site.Phase, site.PhaseEndsAt, site.Project), Is.EqualTo(("sawmill", BuildingPhaseDto.Constructing, (long?)null, "Construction")));
            Assert.That(site.Needs["logs"], Is.EqualTo(10L));
            Assert.That(snapshot.City.Totals["logs"], Is.EqualTo(4L));
            SnapshotWorkersDto workers = snapshot.City.Workers;
            Assert.That(workers.Free, Is.EqualTo(workers.Provided - workers.Assigned - workers.OnTrips));
        }

        /// <summary>A started trip reads with its source, target, good, load and times, and its worker counts as on a trip (CR-0008).</summary>
        [Test]
        public void StartTrip_ShowsTheTripAndItsWorker()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-start-trip.json"));

            SnapshotTripDto trip = snapshot.City.Trips.Single();
            Assert.That(
                (trip.Id, trip.SourceId, trip.TargetId, trip.ItemId, trip.Quantity, trip.ArrivesAt - trip.DepartedAt),
                Is.EqualTo((1, 2, 4, "logs", 4L, 20L)));
            Assert.That((snapshot.City.Workers.OnTrips, snapshot.City.Workers.Free), Is.EqualTo((1L, 1L)));
            Assert.That(snapshot.City.Totals["logs"], Is.EqualTo(4L), "the load counts in the city's total");
        }

        /// <summary>
        /// A route answer reads with the slot's route as it was sent and the station's couriers (CR-0008-T1 part G): courier 5/1 left at once for
        /// stop 1, the woodcutter (a 10 s walk), carrying nothing yet; courier 5/2 stands at the station without times.
        /// </summary>
        [Test]
        public void SetRoute_ShowsTheRouteAndTheCouriers()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-set-route.json"));

            SnapshotRouteDto route = snapshot.City.Routes.Single();
            Assert.That((route.StationId, route.Slot, route.Stops.Count), Is.EqualTo((5, 1, 2)));
            SnapshotRouteActionDto take = route.Stops[0].Actions.Single();
            SnapshotRouteActionDto put = route.Stops[1].Actions.Single();
            Assert.That((route.Stops[0].BuildingId, take.Kind, take.ItemId, take.Amount), Is.EqualTo((2, RouteActionKindDto.Take, "logs", "all")));
            Assert.That((route.Stops[1].BuildingId, put.Kind, put.ItemId, put.Amount), Is.EqualTo((4, RouteActionKindDto.Put, "logs", "all")));
            SnapshotCourierDto walking = snapshot.City.Couriers[0];
            SnapshotCourierDto waiting = snapshot.City.Couriers[1];
            Assert.That(
                (walking.Slot, walking.State, walking.ToStop, walking.ArrivesAt - walking.DepartedAt, walking.Stamina, walking.Load.Count),
                Is.EqualTo((1, CourierStateDto.Walking, 1, (long?)10, 14400L, 0)));
            Assert.That((waiting.Slot, waiting.State, waiting.ToStop, waiting.DepartedAt, waiting.ArrivesAt), Is.EqualTo((2, CourierStateDto.AtStation, 0, (long?)null, (long?)null)));
        }

        /// <summary>The settlement lists what completed in the request's own time span.</summary>
        [Test]
        public void SettlementFixtures_ListWhatCompleted()
        {
            CitySnapshotDto buildings = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-city-settled-buildings.json"));
            CitySnapshotDto research = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-city-research-completed.json"));

            Assert.That(buildings.Settlement.CompletedBuildings, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(research.Settlement.CompletedResearch, Is.EqualTo(new[] { "trade_charter" }));
            Assert.That(research.City.Research.Completed, Is.EqualTo(new[] { "trade_charter" }));
            Assert.That(research.City.Research.ActiveId, Is.Null);
            Assert.That(research.Settlement.Produced["logs"], Is.GreaterThan(0L));
            Assert.That(research.Settlement.Delivered["logs"], Is.EqualTo(4L), "the trip arrived at the site in the same span");
            Assert.That(research.Settlement.Moved, Is.Empty);
            Assert.That(research.Settlement.Refunded, Is.Empty);
            Assert.That(research.Settlement.EraChanged, Is.False);
            Assert.That(research.Settlement.CourierSeconds, Is.EqualTo(0L));
            Assert.That(research.Settlement.TiredCouriers, Is.Empty);
        }

        /// <summary>A settlement's tired couriers read with their station, slot and second (<c>05</c> Snapshot, CR-0008).</summary>
        [Test]
        public void Settlement_TiredCouriers_AreRead()
        {
            string text = Fixtures.Read("snapshot-city-research-completed.json")
                .Replace("\"courierSeconds\":0,\"tiredCouriers\":[]", "\"courierSeconds\":14045,\"tiredCouriers\":[{\"stationId\":3,\"slot\":1,\"at\":15095}]");

            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(text);

            Assert.That(snapshot.Settlement.CourierSeconds, Is.EqualTo(14_045L));
            Assert.That(snapshot.Settlement.TiredCouriers.Count, Is.EqualTo(1));
            Assert.That(
                (snapshot.Settlement.TiredCouriers[0].StationId, snapshot.Settlement.TiredCouriers[0].Slot, snapshot.Settlement.TiredCouriers[0].At),
                Is.EqualTo((3, 1, 15_095L)));
        }

        /// <summary>A snapshot without a member the contract requires is refused instead of read with a zero in its place.</summary>
        [Test]
        public void ASnapshotWithoutARequiredMember_IsRefused()
        {
            string text = Fixtures.Read("snapshot-city-start.json").Replace("\"totals\":{\"coins\":800,\"logs\":0,\"planks\":0},", string.Empty);

            Assert.That(text, Does.Not.Contain("totals"), "the fixture changed: update this test");
            Assert.That(() => _json.Deserialize<CitySnapshotDto>(text), Throws.Exception);
        }

        /// <summary>A member the DTOs don't know (a later server version adding one) is ignored.</summary>
        [Test]
        public void AnUnknownMember_IsIgnored()
        {
            string text = "{\"somethingNew\":7," + Fixtures.Read("snapshot-city-start.json").Substring(1);

            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(text);

            Assert.That(snapshot, Is.Not.Null);
        }

        /// <summary>
        /// A claim's answer (M1-04) reads the Chronicle: the open chapter 1 with its eight goals in content order, each with its progress, the
        /// built cottage completed at second 30 and claimed at 42, an open goal with neither; the owned decorations (none yet); and the cottage's
        /// <c>maxLevel</c>, which the M0 answers lack.
        /// </summary>
        [Test]
        public void ClaimGoalReward_ShowsTheChronicleAndTheDecorations()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-claim-goal-reward.json"));

            SnapshotChronicleDto chronicle = snapshot.City.Chronicle!;
            Assert.That(chronicle.OpenChapter, Is.EqualTo(1));
            Assert.That(chronicle.Goals.ConvertAll(goal => goal.Id), Is.EqualTo(new[]
            {
                "c1_name_town", "c1_cottage", "c1_woodcutter", "c1_logs", "c1_scriptorium", "c1_trade_charter", "c1_planks", "c1_first_coins",
            }));
            SnapshotGoalDto cottage = chronicle.Goals[1];
            Assert.That(
                (cottage.Chapter, cottage.Current, cottage.Target, cottage.CompletedAt, cottage.ClaimedAt),
                Is.EqualTo((1, 1L, 1L, (long?)30, (long?)42)));
            SnapshotGoalDto logs = chronicle.Goals[3];
            Assert.That((logs.Current, logs.Target, logs.CompletedAt, logs.ClaimedAt), Is.EqualTo((0L, 10L, (long?)null, (long?)null)));
            Assert.That(snapshot.City.Decorations, Is.Empty);
            Assert.That(snapshot.Settlement.CompletedGoals, Is.Empty);
            Assert.That(snapshot.City.Buildings[0].MaxLevel, Is.EqualTo(2), "an Era I answer names each building's max level (M1-02)");
        }

        /// <summary>The settlement that built the cottage lists the goal it completed (M1-04).</summary>
        [Test]
        public void GoalCompleted_TheSettlementListsTheGoal()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-city-goal-completed.json"));

            Assert.That(snapshot.Settlement.CompletedGoals, Is.EqualTo(new[] { "c1_cottage" }));
            Assert.That(snapshot.City.Chronicle!.Goals[1].ClaimedAt, Is.Null);
        }

        /// <summary>An answer from before the Chronicle has none of its members: they read as <c>null</c> and are left out when written back.</summary>
        [Test]
        public void AnAnswerBeforeTheChronicle_HasNoChronicleDecorationsOrCompletedGoals()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-place-roads.json"));

            Assert.That(
                (snapshot.City.Chronicle, snapshot.City.Decorations, snapshot.Settlement.CompletedGoals),
                Is.EqualTo(((SnapshotChronicleDto)null, (Dictionary<string, long>)null, (List<string>)null)));
        }

        /// <summary>
        /// An open board (M1-05) reads its three slots in slot order, each with its order's number, merchant, goods, price and second, no
        /// refill second while it holds an order; the caravan in town with its own number; the next caravan's second and the caravans so far.
        /// </summary>
        [Test]
        public void OrdersOpen_ShowsTheSlotsAndTheCaravan()
        {
            SnapshotOrdersDto orders = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-city-orders-open.json")).City.Orders!;

            Assert.That((orders.Open, orders.NextCaravanAt, orders.CaravansArrived), Is.EqualTo((true, (long?)33_315, 1L)));
            Assert.That(orders.Slots.ConvertAll(slot => (slot.Slot, slot.Order!.Number, slot.RefillAt)), Is.EqualTo(new[]
            {
                (0, 1L, (long?)null), (1, 2L, (long?)null), (2, 3L, (long?)null),
            }));
            SnapshotOrderDto first = orders.Slots[0].Order!;
            Assert.That(
                (first.MerchantId, first.Goods["logs"], first.Goods["planks"], first.Price, first.CreatedAt, first.DecorationId),
                Is.EqualTo(("woodmonger", 15L, 17L, 163L, 4336L, (string)null)));
            SnapshotOrderDto caravan = orders.Caravan!;
            Assert.That((caravan.Number, caravan.MerchantId, caravan.Goods.Count, caravan.Price), Is.EqualTo((1L, "river_trader", 2, 560L)));
        }

        /// <summary>A dismiss's answer (M1-05) shows the dismissed slot empty with its refill second, beside the slot a fulfil emptied before.</summary>
        [Test]
        public void DismissOrder_ShowsTheEmptySlotsWithTheirRefillSeconds()
        {
            SnapshotOrdersDto orders = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-dismiss-order.json")).City.Orders!;

            Assert.That(orders.Slots.ConvertAll(slot => (slot.Slot, slot.Order?.Number, slot.RefillAt)), Is.EqualTo(new[]
            {
                (0, (long?)1, (long?)null), (1, (long?)null, (long?)6533), (2, (long?)null, (long?)6526),
            }));
        }

        /// <summary>A start city's board (M1-05) is closed: no slots, no caravan, no next caravan.</summary>
        [Test]
        public void OrdersClosed_HasNoSlotsAndNoCaravan()
        {
            const string closed = "\"orders\":{\"open\":false,\"slots\":[],\"caravan\":null,\"nextCaravanAt\":null,\"caravansArrived\":0}";
            string text = Fixtures.Read("snapshot-command-claim-goal-reward.json");
            Assert.That(text, Does.Not.Contain("\"orders\""), "the fixture changed: update this test");
            string withBoard = text.Replace("\"decorations\":{}", "\"decorations\":{}," + closed);

            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(withBoard);

            SnapshotOrdersDto orders = snapshot.City.Orders!;
            Assert.That((orders.Open, orders.Slots.Count, orders.Caravan, orders.NextCaravanAt, orders.CaravansArrived), Is.EqualTo((false, 0, (SnapshotOrderDto)null, (long?)null, 0L)));
            Assert.That(_json.Serialize(snapshot), Is.EqualTo(withBoard));
        }

        /// <summary>An answer from before the orders (M1-05) has no board: it reads as <c>null</c> and is left out when written back.</summary>
        [Test]
        public void AnAnswerBeforeTheOrders_HasNoBoard()
        {
            Assert.That(_json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-place-roads.json")).City.Orders, Is.Null);
        }

        /// <summary>
        /// A rename's answer (M1-06) shows the new town name and no placed decorations; a move's shows the building on its new tile; a
        /// demolish's has no building left and half the house's 50 coins back in the purse (<c>demolishRefundPermille</c> 500).
        /// </summary>
        [Test]
        public void TownCommands_ShowTheNameTheNewTileAndTheRefund()
        {
            CitySnapshotDto renamed = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-rename-city.json"));
            CitySnapshotDto moved = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-move-building.json"));
            CitySnapshotDto demolished = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-demolish-building.json"));

            Assert.That((renamed.City.TownName, renamed.City.PlacedDecorations!.Count), Is.EqualTo(("Ashby on Lea", 0)));
            Assert.That((moved.City.Buildings[0].X, moved.City.Buildings[0].Y, moved.City.Purse), Is.EqualTo((6, 5, 950L)));
            Assert.That((demolished.City.Buildings.Count, demolished.City.Purse), Is.EqualTo((0, 975L)));
        }

        /// <summary>Placed decorations (M1-06) read with their id and tile, in the server's order, and write back to the same text.</summary>
        [Test]
        public void PlacedDecorations_ReadAndWriteBackToTheSameJson()
        {
            const string empty = "\"placedDecorations\":[]";
            const string two = "\"placedDecorations\":[{\"id\":\"well\",\"x\":2,\"y\":7},{\"id\":\"bench\",\"x\":3,\"y\":1}]";
            string text = Fixtures.Read("snapshot-command-rename-city.json");
            Assert.That(text, Does.Contain(empty), "the fixture changed: update this test");
            string placed = text.Replace(empty, two);

            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(placed);

            List<SnapshotPlacedDecorationDto> decorations = snapshot.City.PlacedDecorations!;
            Assert.That(decorations.ConvertAll(d => d.Id + "@" + d.X + "," + d.Y), Is.EqualTo(new[] { "well@2,7", "bench@3,1" }));
            Assert.That(_json.Serialize(snapshot), Is.EqualTo(placed));
        }

        /// <summary>An answer from before M1-06 has no town name and no placed decorations: both read as <c>null</c>.</summary>
        [Test]
        public void AnAnswerBeforeTownManagement_HasNoTownNameOrPlacedDecorations()
        {
            CitySnapshotDto snapshot = _json.Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-dismiss-order.json"));

            Assert.That((snapshot.City.TownName, snapshot.City.PlacedDecorations), Is.EqualTo(((string)null, (List<SnapshotPlacedDecorationDto>)null)));
        }

        /// <summary>A phase the enum lacks fails the answer: a guess would show a wrong building state.</summary>
        [Test]
        public void AnUnknownPhase_IsRefused()
        {
            string text = Fixtures.Read("snapshot-city-producing.json").Replace("\"Producing\"", "\"Dancing\"");

            Assert.That(() => _json.Deserialize<CitySnapshotDto>(text), Throws.Exception);
        }
    }
}
