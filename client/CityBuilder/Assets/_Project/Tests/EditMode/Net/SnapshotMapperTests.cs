#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Net
{
    /// <summary>
    /// <see cref="SnapshotMapper"/> (M0-39): a real answer becomes the engine's city with nothing lost, proved by the engine computing the same derived
    /// values the server sent; a refused or broken answer never reaches the store.
    /// </summary>
    public sealed class SnapshotMapperTests
    {
        /// <summary>Copies map discoveries and partial work into a predicted city.</summary>
        [Test]
        public void CopyCity_PreservesSurveyState()
        {
            var survey = new SurveyState(
                new[] { new SurveyTile(10, 9) }, new[] { new SurveyTile(10, 8), new SurveyTile(10, 7) }, 597);
            var city = new CityState(200, 1, 1, 1000, Array.Empty<Building>(), Array.Empty<ResearchId>(), null, survey: survey);
            var snapshot = new CitySnapshot(3, "era1-13", city);

            CityState copy = snapshot.CopyCity();

            Assert.That(copy.Survey, Is.Not.SameAs(city.Survey));
            Assert.That(copy.Survey.Discovered, Is.EqualTo(city.Survey.Discovered));
            Assert.That(copy.Survey.Queue, Is.EqualTo(city.Survey.Queue));
            Assert.That(copy.Survey.WorkDone, Is.EqualTo(597));
        }

        /// <summary>
        /// Every real snapshot maps, and the engine derives from it what the server derived: the purse and totals, workers (on trips too), builders,
        /// each store, its limits and needs, the project, the stall reasons, roads and trips (CR-0008).
        /// </summary>
        [Test]
        public void ToSnapshot_EveryRealAnswer_GivesTheServersDerivedValues()
        {
            // The server derived these values with the content of the run that recorded them (M1-02 decision 28; M1-03: by content version).
            string[] names = Fixtures.Names("snapshot-");
            Assert.That(names, Is.Not.Empty);

            foreach (string name in names)
            {
                GameContent content = CityTestData.ContentOf(CityTestData.Dto(name));
                SnapshotCityDto dto = CityTestData.Dto(name).City;
                CityState city = CityTestData.Snapshot(name).CopyCity();

                Assert.That(city.Clock, Is.EqualTo(dto.Clock), name);
                Assert.That(city.Era, Is.EqualTo(dto.Era), name);
                Assert.That(city.Purse, Is.EqualTo(dto.Purse), name);
                Assert.That(
                    CityQueries.Totals(city, content).ToDictionary(line => line.Item.Value, line => line.Quantity),
                    Is.EquivalentTo(dto.Totals),
                    name);
                Assert.That(CityQueries.WorkersProvided(city, content), Is.EqualTo(dto.Workers.Provided), name);
                Assert.That(CityQueries.WorkersAssigned(city), Is.EqualTo(dto.Workers.Assigned), name);
                Assert.That((long)city.Trips.Count, Is.EqualTo(dto.Workers.OnTrips), name);
                Assert.That(CityQueries.FreeWorkers(city, content), Is.EqualTo(dto.Workers.Free), name);
                Assert.That(CityQueries.BuildersBusy(city), Is.EqualTo(dto.Builders.Busy), name);
                Assert.That(Amounts(city.ActiveResearch?.Needs), Is.EquivalentTo(dto.Research.Needs), name);

                Assert.That(city.Buildings.Select(building => building.Id), Is.EqualTo(dto.Buildings.Select(building => building.Id)), name);
                foreach (SnapshotBuildingDto building in dto.Buildings)
                {
                    string where = name + " building " + building.Id;
                    Assert.That(city.TryGetBuilding(building.Id, out Building? mapped), Is.True, name);
                    Assert.That(StallReason.Of(city, content, mapped!)?.ToString(), Is.EqualTo(building.StallReason), where);
                    Assert.That(Amounts(mapped!.Store), Is.EquivalentTo(building.Store), where);
                    Assert.That(Amounts(mapped.Needs), Is.EquivalentTo(building.Needs), where);
                    Assert.That(ProjectOf(mapped), Is.EqualTo(building.Project), where);
                    foreach (KeyValuePair<string, long> limit in building.StoreLimits)
                    {
                        Assert.That(CityQueries.TryGetEffectiveLimit(city, content, mapped, new ItemId(limit.Key), out long effective), Is.True, where);
                        Assert.That(effective, Is.EqualTo(limit.Value), where + " " + limit.Key);
                    }
                }

                Assert.That(
                    city.Trips.Select(trip => (trip.Id, trip.SourceId, trip.TargetId, trip.Item.Value, trip.Quantity, trip.DepartedAt, trip.ArrivesAt)),
                    Is.EqualTo(dto.Trips.Select(trip => (trip.Id, trip.SourceId, trip.TargetId, trip.ItemId, trip.Quantity, trip.DepartedAt, trip.ArrivesAt))),
                    name);

                Assert.That(
                    city.Roads.Select(road => (road.X, road.Y, road.Level, road.IsBridge)),
                    Is.EqualTo(dto.Roads.Select(road => (road.X, road.Y, road.Level, road.Kind == RoadKindDto.Bridge))),
                    name);
            }
        }

        /// <summary>
        /// A bridge in the answer (road kind <c>bridge</c>, M1-03) reaches the engine's city as a bridge tile, so the client's walks cross the
        /// river where the server's do; a road stays a road.
        /// </summary>
        [Test]
        public void ToSnapshot_ABridge_IsABridgeTile()
        {
            const string recorded = "{\"x\":11,\"y\":5,\"level\":1,\"kind\":\"road\"}";
            string text = Fixtures.Read("snapshot-command-place-roads.json");
            Assert.That(text, Does.Contain(recorded), "the fixture changed: update this test");
            CitySnapshotDto dto = new ApiJson().Deserialize<CitySnapshotDto>(text.Replace(recorded, "{\"x\":12,\"y\":5,\"level\":1,\"kind\":\"bridge\"}"))!;

            CityState city = SnapshotMapper.ToSnapshot(dto).Value!.CopyCity();

            Assert.That(city.Roads.Select(road => (road.X, road.Y, road.IsBridge)), Is.EqualTo(new[] { (10, 5, false), (12, 5, true) }));
        }

        /// <summary>The answer's roads reach the engine's city with their tiles and levels, so the client's map is the server's (CR-0008).</summary>
        [Test]
        public void ToSnapshot_Roads_AreKept()
        {
            CitySnapshotDto dto = CityTestData.Dto("snapshot-city-producing.json");
            dto.City.Roads.Add(new SnapshotRoadDto(4, 4, 2));
            dto.City.Roads.Add(new SnapshotRoadDto(5, 4, 1));

            CityState city = SnapshotMapper.ToSnapshot(dto).Value!.CopyCity();

            Assert.That(city.Roads.Select(road => (road.X, road.Y, road.Level)), Is.EqualTo(new[] { (4, 4, 2), (5, 4, 1) }));
            Assert.That(CityQueries.TileAt(city, 4, 4), Is.EqualTo(TileContent.Road));
        }

        /// <summary>A producing building keeps every timer and labor value and its store, and the version and content version come along.</summary>
        [Test]
        public void ToSnapshot_ProducingBuilding_KeepsEveryValue()
        {
            CitySnapshot snapshot = CityTestData.Snapshot("snapshot-city-producing.json");
            CityState city = snapshot.CopyCity();

            Assert.That(snapshot.StateVersion, Is.EqualTo(10L));
            Assert.That(snapshot.ContentVersion, Is.EqualTo("mvp-2"));
            Assert.That(snapshot.Clock, Is.EqualTo(196L));
            Assert.That(city.TryGetBuilding(2, out Building? woodcutter), Is.True);
            Assert.That(woodcutter!.TypeId.Value, Is.EqualTo("woodcutter"));
            Assert.That((woodcutter.X, woodcutter.Y, woodcutter.Level, woodcutter.AssignedWorkers), Is.EqualTo((1, 0, 1, 2)));
            Assert.That(woodcutter.Phase, Is.EqualTo(BuildingPhase.Producing));
            Assert.That((woodcutter.PhaseStartedAt, woodcutter.PhaseEndsAt), Is.EqualTo((183L, (long?)213)));
            Assert.That((woodcutter.CycleLabor, woodcutter.LaborRemaining, woodcutter.SegmentStartedAt), Is.EqualTo((60L, 60L, 183L)));
            Assert.That(woodcutter.TargetLevel, Is.EqualTo(0));
            Assert.That(woodcutter.Store[new ItemId("logs")], Is.EqualTo(4L));
            Assert.That((city.Purse, city.NextBuildingId, city.NextTripId), Is.EqualTo((420L, 5, 1)));
        }

        /// <summary>A construction site keeps its needs and has no timer; a trip keeps every value and the next trip id follows it (CR-0008).</summary>
        [Test]
        public void ToSnapshot_SiteAndTrip_AreKept()
        {
            CityState city = CityTestData.Snapshot("snapshot-command-start-trip.json").CopyCity();

            Assert.That(city.TryGetBuilding(4, out Building? site), Is.True);
            Assert.That((site!.Phase, site.PhaseEndsAt, site.IsConstructionSite), Is.EqualTo((BuildingPhase.Constructing, (long?)null, true)));
            Assert.That(site.Needs[new ItemId("logs")], Is.EqualTo(10L));
            Trip trip = city.Trips.Single();
            Assert.That((trip.Id, trip.SourceId, trip.TargetId, trip.Item.Value, trip.Quantity), Is.EqualTo((1, 2, 4, "logs", 4L)));
            Assert.That((trip.DepartedAt, trip.ArrivesAt, city.NextTripId), Is.EqualTo((197L, 217L, 2)));
        }

        /// <summary>The couriers and the route keep every value, in the engine's types (CR-0008-T1 part G).</summary>
        [Test]
        public void ToSnapshot_CouriersAndRoute_AreKept()
        {
            CityState city = CityTestData.Snapshot("snapshot-command-set-route.json").CopyCity();

            Assert.That(city.TryGetRoute(5, 1, out Route? route), Is.True);
            Assert.That(route!.Stops.Select(stop => stop.BuildingId), Is.EqualTo(new[] { 2, 4 }));
            RouteAction take = route.Stops[0].Actions.Single();
            Assert.That((take.Kind, take.Item.Value, take.Amount.ToString()), Is.EqualTo((RouteActionKind.Take, "logs", "all")));
            Assert.That(route.Stops[1].Actions.Single().Kind, Is.EqualTo(RouteActionKind.Put));
            Courier walking = city.Couriers[0];
            Assert.That(
                (walking.StationId, walking.Slot, walking.State, walking.ToStop, walking.DepartedAt, walking.ArrivesAt, walking.Stamina),
                Is.EqualTo((5, 1, CourierState.Walking, 1, (long?)894, (long?)904, 14400L)));
            Assert.That((city.Couriers[1].Slot, city.Couriers[1].State), Is.EqualTo((2, CourierState.AtStation)));
        }

        /// <summary>
        /// A courier waiting for a path home (M1-03) keeps its state, stop 0 (home) and the building it waits at; a blocked trip leg
        /// keeps its name.
        /// </summary>
        [Test]
        public void ToSnapshot_BlockedCourierAndTrip_AreKept()
        {
            string json = Fixtures.Read("snapshot-command-set-route.json")
                .Replace(
                    "\"state\":\"AtStation\",\"toStop\":0,\"departedAt\":null,\"arrivesAt\":null,\"stamina\":14400,\"load\":[],\"waitsAt\":null",
                    "\"state\":\"Blocked\",\"toStop\":0,\"departedAt\":null,\"arrivesAt\":null,\"stamina\":14400,\"load\":[],\"waitsAt\":2")
                .Replace(
                    "\"trips\":[]",
                    "\"trips\":[{\"id\":1,\"sourceId\":2,\"targetId\":4,\"itemId\":\"logs\",\"quantity\":0,\"departedAt\":800,\"arrivesAt\":810,\"remaining\":5,\"leg\":\"BlockedAtSource\"}]");
            ApiResult<CitySnapshot> mapped = SnapshotMapper.ToSnapshot(new ApiJson().Deserialize<CitySnapshotDto>(json)!);

            Assert.That(mapped.IsSuccess, Is.True, mapped.Error?.ToString());
            CityState city = mapped.Value!.CopyCity();
            Courier blocked = city.Couriers[1];
            Assert.That((blocked.State, blocked.ToStop, blocked.WaitsAt), Is.EqualTo((CourierState.Blocked, 0, 2)));
            Assert.That(city.Trips.Single().Leg, Is.EqualTo(TripLeg.BlockedAtSource));
        }

        /// <summary>The running research and the completed list come along.</summary>
        [Test]
        public void ToSnapshot_Research_IsKept()
        {
            CityState running = CityTestData.Snapshot("snapshot-command-start-research.json").CopyCity();
            CityState completed = CityTestData.Snapshot("snapshot-city-research-completed.json").CopyCity();

            Assert.That(running.ActiveResearch!.Id.Value, Is.EqualTo("trade_charter"));
            Assert.That((running.ActiveResearch.StartedAt, running.ActiveResearch.EndsAt), Is.EqualTo(((long?)197, (long?)797)));
            Assert.That(completed.CompletedResearch.Select(id => id.Value), Does.Contain("trade_charter"));
        }

        /// <summary>A paused research retains its work through DTO mapping and the copy used for prediction.</summary>
        [Test]
        public void ToSnapshot_PausedResearch_KeepsWorkInPrediction()
        {
            CitySnapshotDto dto = CityTestData.Dto("snapshot-city-start.json");
            var work = new SnapshotResearchWorkDto(0, 3600, 3000, 0);
            CitySnapshotDto paused = WithResearch(dto, new SnapshotResearchDto("trade_charter", 0, null,
                dto.City.Research.Needs, dto.City.Research.Completed, work));

            CityState city = SnapshotMapper.ToSnapshot(paused).Value!.CopyCity();

            Assert.That(city.ActiveResearch!.IsPaused, Is.True);
            Assert.That(city.ActiveResearch.Work!.Remaining, Is.EqualTo(3000));
        }

        /// <summary>A research that waits for goods at the science building has no times and keeps its needs (CR-0008).</summary>
        [Test]
        public void ToSnapshot_WaitingResearch_KeepsItsNeedsWithoutTimes()
        {
            CitySnapshotDto dto = CityTestData.Dto("snapshot-city-start.json");
            dto.City.Research.Needs.Add("planks", 30);
            CitySnapshotDto waiting = WithResearch(dto, new SnapshotResearchDto("frame_saw", null, null, dto.City.Research.Needs, dto.City.Research.Completed));

            CityState city = SnapshotMapper.ToSnapshot(waiting).Value!.CopyCity();

            Assert.That((city.ActiveResearch!.StartedAt, city.ActiveResearch.EndsAt), Is.EqualTo(((long?)null, (long?)null)));
            Assert.That(city.ActiveResearch.Needs[new ItemId("planks")], Is.EqualTo(30L));
        }

        /// <summary>The settlement block of a real answer comes along in the engine's terms: times, items per name, completed buildings and research.</summary>
        [Test]
        public void ToSnapshot_Settlement_IsKept()
        {
            SettlementSummary research = CityTestData.Snapshot("snapshot-city-research-completed.json").Settlement!;
            SettlementSummary buildings = CityTestData.Snapshot("snapshot-city-settled-buildings.json").Settlement!;

            Assert.That((research.ElapsedSeconds, research.CourierSeconds, research.TiredCouriers.Count), Is.EqualTo((620L, 0L, 0)));
            Assert.That(research.Produced.Select(line => line.Key.Value + "=" + line.Value), Is.EqualTo(new[] { "logs=21" }));
            Assert.That(research.Consumed, Is.Empty);
            Assert.That(research.CompletedResearch.Select(id => id.Value), Is.EqualTo(new[] { "trade_charter" }));
            Assert.That(research.EraChanged, Is.False);
            Assert.That(buildings.CompletedBuildings, Is.EqualTo(new[] { 1, 2 }));
            Assert.That(buildings.Produced, Is.Empty);
        }

        /// <summary>The settlement's courier seconds and tired couriers come along in the engine's terms (CR-0008).</summary>
        [Test]
        public void ToSnapshot_TiredCouriers_AreKept()
        {
            CitySnapshotDto good = CityTestData.Dto("snapshot-city-research-completed.json");
            var settlement = new SnapshotSettlementDto(
                10,
                good.Settlement.Produced,
                good.Settlement.Consumed,
                good.Settlement.Delivered,
                good.Settlement.Moved,
                good.Settlement.Refunded,
                14_045,
                new List<SnapshotTiredCourierDto> { new SnapshotTiredCourierDto(3, 1, 15_095) },
                good.Settlement.CompletedBuildings,
                good.Settlement.CompletedResearch,
                false);
            var dto = new CitySnapshotDto(good.RequestId, good.StateVersion, good.ServerTimeUtc, good.ContentVersion, good.City, settlement);

            SettlementSummary summary = SnapshotMapper.ToSnapshot(dto).Value!.Settlement!;

            Assert.That(summary.CourierSeconds, Is.EqualTo(14_045L));
            Assert.That(summary.TiredCouriers.Select(tired => (tired.StationId, tired.Slot, tired.At)), Is.EqualTo(new[] { (3, 1, 15_095L) }));
        }

        /// <summary>A settlement that says a courier spent a negative number of seconds is a broken answer.</summary>
        [Test]
        public void ToSnapshot_NegativeCourierSeconds_IsAnInvalidResponse()
        {
            CitySnapshotDto good = CityTestData.Dto("snapshot-city-research-completed.json");
            var settlement = new SnapshotSettlementDto(
                10,
                good.Settlement.Produced,
                good.Settlement.Consumed,
                good.Settlement.Delivered,
                good.Settlement.Moved,
                good.Settlement.Refunded,
                -1,
                good.Settlement.TiredCouriers,
                good.Settlement.CompletedBuildings,
                good.Settlement.CompletedResearch,
                false);
            var broken = new CitySnapshotDto(good.RequestId, good.StateVersion, good.ServerTimeUtc, good.ContentVersion, good.City, settlement);

            ApiResult<CitySnapshot> result = SnapshotMapper.ToSnapshot(broken);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error!.Code, Is.EqualTo(ApiErrorCodes.ClientInvalidResponse));
        }

        /// <summary>The answer has no target level; an upgrading building gets its level plus 1, and the engine completes the upgrade to it.</summary>
        [Test]
        public void ToSnapshot_UpgradingBuilding_TargetsTheNextLevel()
        {
            GameContent content = CityTestData.Content();
            CitySnapshotDto dto = CityTestData.Dto("snapshot-city-producing.json");
            dto.City.Buildings[0] = Building(1, "house", 0, 0, 0, 0, BuildingPhaseDto.Upgrading, 190, 210, 0, 0, 0, null);

            CityState city = SnapshotMapper.ToSnapshot(dto).Value!.CopyCity();

            Assert.That(city.TryGetBuilding(1, out Building? house), Is.True);
            Assert.That((house!.Phase, house.Level, house.TargetLevel), Is.EqualTo((BuildingPhase.Upgrading, 1, 2)));
            CityBuilder.Simulation.Settlement.Simulator.Advance(city, content, 14);
            Assert.That((house.Phase, house.Level, house.TargetLevel), Is.EqualTo((BuildingPhase.Idle, 2, 0)));
        }

        /// <summary>
        /// Queued orders (CR-0013): a queued construction keeps its phase, and each queue place becomes the engine's queued order, so the order
        /// they start in is kept; the next order is one above the last place.
        /// </summary>
        [Test]
        public void ToSnapshot_QueuedOrders_KeepTheirPlacesAsTheOrder()
        {
            CitySnapshotDto dto = CityTestData.Dto("snapshot-city-start.json");
            dto.City.Buildings.Clear();
            dto.City.Buildings.Add(Building(1, "house", 0, 0, 0, 0, BuildingPhaseDto.Idle, 0, null, 0, 0, 0, null, queuePlace: 2));
            dto.City.Buildings.Add(Building(2, "woodcutter", 1, 0, 0, 2, BuildingPhaseDto.Queued, 0, null, 0, 0, 0, null, queuePlace: 1));

            CityState city = SnapshotMapper.ToSnapshot(dto).Value!.CopyCity();

            Assert.That(city.TryGetBuilding(1, out Building? house), Is.True);
            Assert.That(city.TryGetBuilding(2, out Building? woodcutter), Is.True);
            Assert.That((house!.Phase, house.QueuedOrder, house.HasUpgradeQueued), Is.EqualTo((BuildingPhase.Idle, 2, true)));
            Assert.That((woodcutter!.Phase, woodcutter.QueuedOrder), Is.EqualTo((BuildingPhase.Queued, 1)));
            Assert.That(city.NextQueuedOrder, Is.EqualTo(3));
        }

        /// <summary>A city without buildings gets the first building id.</summary>
        [Test]
        public void ToSnapshot_NoBuildings_NextIdIsOne()
        {
            CitySnapshotDto dto = CityTestData.Dto("snapshot-city-start.json");
            dto.City.Buildings.Clear();

            Assert.That(SnapshotMapper.ToSnapshot(dto).Value!.CopyCity().NextBuildingId, Is.EqualTo(1));
        }

        /// <summary>
        /// Values no city can have are a broken answer, reported as such: two buildings on a tile, a producing building whose end doesn't follow
        /// from its labor, research without times and without needs, a road on a building's tile.
        /// </summary>
        [Test]
        public void ToSnapshot_ValuesThatFormNoCity_AreAnInvalidResponse()
        {
            CitySnapshotDto sameTile = CityTestData.Dto("snapshot-city-producing.json");
            sameTile.City.Buildings[1] = Building(2, "house", 0, 0, 0, 0, BuildingPhaseDto.Idle, 0, null, 0, 0, 0, "NoRecipe");
            CitySnapshotDto badTimer = CityTestData.Dto("snapshot-city-producing.json");
            badTimer.City.Buildings[1] = Building(2, "woodcutter", 1, 0, 2, 2, BuildingPhaseDto.Producing, 183, 999, 60, 60, 183, null);
            CitySnapshotDto noTimes = CityTestData.Dto("snapshot-city-start.json");
            CitySnapshotDto researchWithoutTimes = WithResearch(
                noTimes, new SnapshotResearchDto("trade_charter", null, null, new Dictionary<string, long>(), noTimes.City.Research.Completed));
            CitySnapshotDto roadOnABuilding = CityTestData.Dto("snapshot-city-producing.json");
            SnapshotBuildingDto first = roadOnABuilding.City.Buildings[0];
            roadOnABuilding.City.Roads.Add(new SnapshotRoadDto(first.X, first.Y, 1));

            foreach (CitySnapshotDto broken in new[] { sameTile, badTimer, researchWithoutTimes, roadOnABuilding })
            {
                ApiResult<CitySnapshot> result = SnapshotMapper.ToSnapshot(broken);

                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Error!.Code, Is.EqualTo(ApiErrorCodes.ClientInvalidResponse));
                Assert.That(result.Error.Status, Is.EqualTo(200));
            }
        }

        /// <summary>A good answer reaches the store.</summary>
        [Test]
        public void Apply_ASnapshot_ReachesTheStore()
        {
            var store = new ClientCityStore(() => 0);

            ApiError? error = SnapshotMapper.Apply(store, ApiResult<CitySnapshotDto>.Success(CityTestData.Dto("snapshot-city-producing.json")));

            Assert.That(error, Is.Null);
            Assert.That(store.Snapshot!.StateVersion, Is.EqualTo(10L));
        }

        /// <summary>A command the rules refuse, over the real client and a real refusal, leaves the store exactly as it was, and says why.</summary>
        [Test]
        public async Task Apply_ARefusedCommand_LeavesTheStoreUnchanged()
        {
            double now = 10;
            var store = new ClientCityStore(() => now);
            int changes = 0;
            SnapshotMapper.Apply(store, ApiResult<CitySnapshotDto>.Success(CityTestData.Dto("snapshot-city-producing.json")));
            CitySnapshot held = store.Snapshot!;
            store.SnapshotChanged += () => changes++;
            var transport = new FakeTransport().Answer(409, Fixtures.Read("error-409-TILE_OCCUPIED.json"));
            var api = new ApiClient("http://localhost:8080", 15, transport, allowInsecureHttp: true);
            api.SetAccessToken("tok-1");
            now = 20;

            ApiResult<CitySnapshotDto> refused = await api.PlaceBuildingAsync(new PlaceBuildingRequestDto(Guid.NewGuid(), "house", 0, 0), CancellationToken.None);
            ApiError? error = SnapshotMapper.Apply(store, refused);

            Assert.That(error!.Code, Is.EqualTo("TILE_OCCUPIED"));
            Assert.That(store.Snapshot, Is.SameAs(held));
            Assert.That(store.ReceivedAtSeconds, Is.EqualTo(10d));
            Assert.That(changes, Is.EqualTo(0));
        }

        /// <summary>A broken answer is reported and leaves the store unchanged.</summary>
        [Test]
        public void Apply_ABrokenSnapshot_LeavesTheStoreUnchanged()
        {
            var store = new ClientCityStore(() => 0);
            CitySnapshotDto broken = CityTestData.Dto("snapshot-city-producing.json");
            broken.City.Buildings[1] = Building(1, "house", 1, 0, 0, 0, BuildingPhaseDto.Idle, 0, null, 0, 0, 0, "NoRecipe");

            ApiError? error = SnapshotMapper.Apply(store, ApiResult<CitySnapshotDto>.Success(broken));

            Assert.That(error!.Code, Is.EqualTo(ApiErrorCodes.ClientInvalidResponse));
            Assert.That(store.Snapshot, Is.Null);
        }

        /// <summary>An old answer is no error: the store just ignores it.</summary>
        [Test]
        public void Apply_AnOlderAnswer_IsNoErrorAndIsIgnored()
        {
            var store = new ClientCityStore(() => 0);
            SnapshotMapper.Apply(store, ApiResult<CitySnapshotDto>.Success(CityTestData.Dto("snapshot-city-producing.json")));

            ApiError? error = SnapshotMapper.Apply(store, ApiResult<CitySnapshotDto>.Success(CityTestData.Dto("snapshot-sawmill-constructing.json")));

            Assert.That(error, Is.Null);
            Assert.That(store.Snapshot!.StateVersion, Is.EqualTo(10L));
        }

        /// <summary>A level-1 building's answer with the given values and no store, limits, needs or project; with <paramref name="queuePlace"/> it is queued (CR-0013).</summary>
        private static SnapshotBuildingDto Building(
            int id, string typeId, int x, int y, int assigned, int max, BuildingPhaseDto phase, long started, long? ends, long cycle, long remaining,
            long segment, string? stall, int? queuePlace = null)
        {
            return new SnapshotBuildingDto(
                id, typeId, x, y, 1, assigned, max, phase, started, ends, cycle, remaining, segment, stall, new Dictionary<string, long>(),
                new Dictionary<string, long>(), new Dictionary<string, long>(), null, queuePlace: queuePlace);
        }

        /// <summary><paramref name="dto"/> with another research block.</summary>
        private static CitySnapshotDto WithResearch(CitySnapshotDto dto, SnapshotResearchDto research)
        {
            SnapshotCityDto city = dto.City;
            return new CitySnapshotDto(
                dto.RequestId,
                dto.StateVersion,
                dto.ServerTimeUtc,
                dto.ContentVersion,
                new SnapshotCityDto(
                    city.Clock, city.Era, city.Purse, city.Totals, city.Workers, city.Builders, research, city.Buildings, city.Roads, city.Trips,
                    city.Couriers, city.Routes, city.DeliveryLines),
                dto.Settlement);
        }

        /// <summary>
        /// The Chronicle of the answer (M1-04) is kept as the server sent it: the open chapter and each goal with its chapter, progress and
        /// seconds, in the answer's order; the settlement's completed goals come along.
        /// </summary>
        [Test]
        public void ToSnapshot_Chronicle_IsKept()
        {
            CitySnapshot claimed = CityTestData.Snapshot("snapshot-command-claim-goal-reward.json");
            CitySnapshot completed = CityTestData.Snapshot("snapshot-city-goal-completed.json");

            ChronicleSnapshot chronicle = claimed.Chronicle!;
            Assert.That(chronicle.OpenChapter, Is.EqualTo(1));
            Assert.That(chronicle.Goals.Count, Is.EqualTo(8));
            GoalProgress cottage = chronicle.Goals[1];
            Assert.That(
                (cottage.Id.Value, cottage.Chapter, cottage.Current, cottage.Target, cottage.CompletedAt, cottage.ClaimedAt, cottage.IsCompleted, cottage.IsClaimed),
                Is.EqualTo(("c1_cottage", 1, 1L, 1L, (long?)30, (long?)42, true, true)));
            GoalProgress logs = chronicle.Goals[3];
            Assert.That((logs.Id.Value, logs.IsCompleted, logs.IsClaimed), Is.EqualTo(("c1_logs", false, false)));
            Assert.That(completed.Chronicle!.Goals[1].IsClaimed, Is.False);
            Assert.That(completed.Settlement!.CompletedGoals.Select(goal => goal.Value), Is.EqualTo(new[] { "c1_cottage" }));
            Assert.That(claimed.Settlement!.CompletedGoals, Is.Empty);
        }

        /// <summary>An answer from before the Chronicle maps with none: no Chronicle, no completed goals, no decorations.</summary>
        [Test]
        public void ToSnapshot_AnAnswerBeforeTheChronicle_HasNone()
        {
            CitySnapshot snapshot = CityTestData.Snapshot("snapshot-command-place-roads.json");

            Assert.That(snapshot.Chronicle, Is.Null);
            Assert.That(snapshot.Settlement!.CompletedGoals, Is.Empty);
            Assert.That(snapshot.CopyCity().OwnedDecorations, Is.Empty);
        }

        /// <summary>
        /// An order slot that holds an order and waits to refill, or does neither, is refused as an invalid answer (M1-05 edge-case review):
        /// the board never shows a card without both an order and a countdown, or with neither.
        /// </summary>
        [Test]
        public void ToSnapshot_AnOrderSlotWithBothOrNeither_IsRefused()
        {
            const string empty = "{\"slot\":2,\"order\":null,\"refillAt\":6526}";
            string json = Fixtures.Read("snapshot-command-fulfil-order.json");
            Assert.That(json, Does.Contain(empty), "the fixture changed: update this test");
            string neither = json.Replace(empty, "{\"slot\":2,\"order\":null,\"refillAt\":null}");
            string both = json.Replace(
                empty,
                "{\"slot\":2,\"order\":{\"number\":3,\"merchantId\":\"woodmonger\",\"goods\":{\"logs\":4},\"price\":20,\"createdAt\":4336,\"decorationId\":null},\"refillAt\":6526}");

            foreach (string broken in new[] { neither, both })
            {
                ApiResult<CitySnapshot> result = SnapshotMapper.ToSnapshot(new ApiJson().Deserialize<CitySnapshotDto>(broken)!);

                Assert.That(result.IsSuccess, Is.False);
                Assert.That(result.Error!.Code, Is.EqualTo(ApiErrorCodes.ClientInvalidResponse));
            }
        }

        /// <summary>
        /// The order board of the answer (M1-05) is kept as the server sent it, beside the engine's city: open, each slot's order with its
        /// merchant, goods, price and second, the caravan, the next caravan's second and the caravans so far; a fulfilled slot is empty with its
        /// refill second.
        /// </summary>
        [Test]
        public void ToSnapshot_Orders_AreKept()
        {
            OrdersSnapshot open = CityTestData.Snapshot("snapshot-city-orders-open.json").Orders!;
            OrdersSnapshot fulfilled = CityTestData.Snapshot("snapshot-command-fulfil-order.json").Orders!;

            Assert.That((open.IsOpen, open.Slots.Count, open.NextCaravanAt, open.CaravansArrived), Is.EqualTo((true, 3, (long?)33_315, 1L)));
            MerchantOrder first = open.Slots[0].Order!;
            Assert.That((first.Number, first.Merchant.Value, first.Price, first.CreatedAt, first.Decoration), Is.EqualTo((1L, "woodmonger", 163L, 4336L, (DecorationId?)null)));
            Assert.That(first.Goods.Select(good => (good.Item.Value, good.Quantity)), Is.EqualTo(new[] { ("logs", 15L), ("planks", 17L) }));
            Assert.That((open.Caravan!.Number, open.Caravan.Merchant.Value, open.Caravan.Price), Is.EqualTo((1L, "river_trader", 560L)));
            Assert.That((fulfilled.Slots[2].Order, fulfilled.Slots[2].RefillAt), Is.EqualTo(((MerchantOrder)null, (long?)6526)));
        }

        /// <summary>
        /// The display city never holds the server's board (M1-05, as the Chronicle): the answer has no seed, so the engine could not foresee a
        /// card; the copy's board is a closed one and the cards come from <see cref="CitySnapshot.Orders"/> only.
        /// </summary>
        [Test]
        public void ToSnapshot_Orders_StayOutOfTheDisplayCity()
        {
            CitySnapshot snapshot = CityTestData.Snapshot("snapshot-city-orders-open.json");

            OrderBoard board = snapshot.CopyCity().Orders;

            Assert.That((board.IsOpen, board.Slots.Count, board.Caravan), Is.EqualTo((false, 0, (MerchantOrder)null)));
        }

        /// <summary>An answer from before the orders maps with no board.</summary>
        [Test]
        public void ToSnapshot_AnAnswerBeforeTheOrders_HasNoBoard()
        {
            Assert.That(CityTestData.Snapshot("snapshot-command-place-roads.json").Orders, Is.Null);
        }

        /// <summary>Slots out of order are no board the server sends: the answer is refused as <c>CLIENT_INVALID_RESPONSE</c>.</summary>
        [Test]
        public void ToSnapshot_SlotsOutOfOrder_AreRefused()
        {
            const string recorded = "{\"slot\":0,";
            string text = Fixtures.Read("snapshot-city-orders-open.json");
            Assert.That(text, Does.Contain(recorded), "the fixture changed: update this test");
            CitySnapshotDto dto = new ApiJson().Deserialize<CitySnapshotDto>(text.Replace(recorded, "{\"slot\":5,"))!;

            ApiResult<CitySnapshot> result = SnapshotMapper.ToSnapshot(dto);

            Assert.That(result.Error!.Code, Is.EqualTo(ApiErrorCodes.ClientInvalidResponse));
        }

        /// <summary>The owned decorations of the answer (M1-04) reach the engine's city with their counts, and a copy of the city keeps them.</summary>
        [Test]
        public void ToSnapshot_Decorations_ReachTheCity()
        {
            const string recorded = "\"decorations\":{}";
            string text = Fixtures.Read("snapshot-command-claim-goal-reward.json");
            Assert.That(text, Does.Contain(recorded), "the fixture changed: update this test");
            CitySnapshotDto dto = new ApiJson().Deserialize<CitySnapshotDto>(text.Replace(recorded, "\"decorations\":{\"bench\":2,\"well\":1}"))!;

            CityState city = SnapshotMapper.ToSnapshot(dto).Value!.CopyCity();

            Assert.That(city.OwnedDecorations.Select(pair => (pair.Key.Value, pair.Value)), Is.EqualTo(new[] { ("bench", 2L), ("well", 1L) }));
        }

        /// <summary>
        /// The placed decorations of the answer (M1-06) stand in the engine's city on their tiles, and the town name is the city's as the server
        /// sent it (the content's default until the player names the town; the client's engine never judges the Chronicle, so that is harmless).
        /// </summary>
        [Test]
        public void ToSnapshot_PlacedDecorationsAndTheTownName_ReachTheSnapshot()
        {
            const string recorded = "\"placedDecorations\":[]";
            string text = Fixtures.Read("snapshot-command-rename-city.json");
            Assert.That(text, Does.Contain(recorded), "the fixture changed: update this test");
            CitySnapshotDto dto = new ApiJson().Deserialize<CitySnapshotDto>(
                text.Replace(recorded, "\"placedDecorations\":[{\"id\":\"well\",\"x\":2,\"y\":7}]"))!;

            CityState city = SnapshotMapper.ToSnapshot(dto).Value!.CopyCity();

            Assert.That(city.TownName, Is.EqualTo("Ashby on Lea"));
            Assert.That(city.PlacedDecorations.Select(placed => (placed.Id.Value, placed.X, placed.Y)), Is.EqualTo(new[] { ("well", 2, 7) }));
        }

        /// <summary>An answer from before M1-06 maps with no town name and no placed decorations.</summary>
        [Test]
        public void ToSnapshot_AnAnswerBeforeTownManagement_HasNoTownName()
        {
            CitySnapshotDto dto = new ApiJson().Deserialize<CitySnapshotDto>(Fixtures.Read("snapshot-command-dismiss-order.json"))!;

            CityState city = SnapshotMapper.ToSnapshot(dto).Value!.CopyCity();

            Assert.That((city.TownName, city.PlacedDecorations.Count), Is.EqualTo(((string?)null, 0)));
        }

        /// <summary>The content's town-name rules, refund shares and which types can be demolished (M1-06) reach the engine's content.</summary>
        [Test]
        public void ContentMapper_TheTownNameAndTheRefunds_ReachTheEngine()
        {
            GameContent content = CityTestData.Content();

            Assert.That((content.TownName!.MinLength, content.TownName.MaxLength, content.TownName.DefaultName), Is.EqualTo((3, 24, "Newford")));
            Assert.That((content.Rules.DemolishRefundPermille, content.Rules.CancelResearchRefundPermille), Is.EqualTo((500, 500)));
            content.TryGetBuilding(new BuildingTypeId("town_hall"), out BuildingDefinition? townHall);
            content.TryGetBuilding(new BuildingTypeId("house"), out BuildingDefinition? house);
            Assert.That((townHall!.Demolishable, house!.Demolishable), Is.EqualTo((false, true)));
        }

        /// <summary>Quantities as the answer writes them: item id to quantity; none for null.</summary>
        private static Dictionary<string, long> Amounts(IReadOnlyDictionary<ItemId, long>? amounts)
        {
            var result = new Dictionary<string, long>();
            foreach (KeyValuePair<ItemId, long> amount in amounts ?? new Dictionary<ItemId, long>())
            {
                result.Add(amount.Key.Value, amount.Value);
            }

            return result;
        }

        /// <summary>The project the answer names for <paramref name="building"/>: a site's construction, a waiting upgrade, or none.</summary>
        private static string? ProjectOf(Building building)
        {
            return building.IsConstructionSite ? "Construction" : building.HasUpgradeWaiting ? "Upgrade" : null;
        }
    }
}
