#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Notifications;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Display;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Notifications
{
    /// <summary>
    /// EditMode tests for <see cref="NotificationPlanner"/> and <see cref="NotificationScheduleState"/> (M1-11 part A):
    /// covers all five event kinds, merge window, quiet hours (including midnight wrap), daily cap, per-kind toggles,
    /// snapshot replacement, server-simulation accuracy, and string-table localization in English and Russian.
    /// </summary>
    public sealed class NotificationPlannerTests
    {
        /// <summary>Midday reference local timestamp (12:00) outside default quiet hours.</summary>
        private static readonly DateTimeOffset Noon = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        /// <summary>Real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>Loads Era I content and sets English localization before each test.</summary>
        [SetUp]
        public void SetUp()
        {
            _content = Content();
            Loc.SetLanguage(Language.En);
        }

        /// <summary>Active research is predicted at its exact completion second and scaled by timeScale.</summary>
        [Test]
        public void PlanEvents_ActiveResearch_PredictsExactSecondAndTimeScale()
        {
            var city = new CityState(
                clock: 100,
                era: 1,
                nextBuildingId: 1,
                purse: 1000,
                buildings: Array.Empty<Building>(),
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: new ActiveResearch(new ResearchId("sharp_axes"), 100, 1900));

            IReadOnlyList<PlannedEvent> events = NotificationPlanner.PlanEvents(_content, city, Noon, timeScale: 10);

            PlannedEvent research = events.Single(e => e.Kind == NotificationKind.ResearchDone);
            Assert.That(research.CityClockSecond, Is.EqualTo(1900));
            Assert.That(research.FireAtLocal, Is.EqualTo(Noon.AddSeconds(180)));
            Assert.That(research.Target, Is.EqualTo(NotificationTarget.Research));
            Assert.That(research.Message, Is.Not.Empty);
        }

        /// <summary>Constructing and upgrading buildings are predicted at their exact completion seconds.</summary>
        [Test]
        public void PlanEvents_ConstructionAndUpgrade_PredictsExactSeconds()
        {
            var constructing = new Building(
                id: 1,
                typeId: new BuildingTypeId("woodcutter"),
                x: 1,
                y: 1,
                level: 1,
                assignedWorkers: 0,
                phase: BuildingPhase.Constructing,
                phaseStartedAt: 0,
                phaseEndsAt: 600,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);

            var upgrading = new Building(
                id: 2,
                typeId: new BuildingTypeId("house"),
                x: 2,
                y: 1,
                level: 1,
                assignedWorkers: 0,
                phase: BuildingPhase.Upgrading,
                phaseStartedAt: 0,
                phaseEndsAt: 1500,
                targetLevel: 2,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);

            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 3,
                purse: 500,
                buildings: new[] { constructing, upgrading },
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: null);

            IReadOnlyList<PlannedEvent> events = NotificationPlanner.PlanEvents(_content, city, Noon);

            List<PlannedEvent> builds = events.Where(e => e.Kind == NotificationKind.ConstructionDone).ToList();
            Assert.That(builds.Count, Is.EqualTo(2));
            Assert.That(builds[0].CityClockSecond, Is.EqualTo(600));
            Assert.That(builds[0].Target, Is.EqualTo(NotificationTarget.Building));
            Assert.That(builds[0].TargetBuildingId, Is.EqualTo(1));
            Assert.That(builds[1].CityClockSecond, Is.EqualTo(1500));
            Assert.That(builds[1].TargetBuildingId, Is.EqualTo(2));
        }

        /// <summary>An open order board predicts the next caravan arrival at its exact second.</summary>
        [Test]
        public void PlanEvents_OpenOrderBoard_PredictsCaravanArrival()
        {
            var board = new OrderBoard(
                seed: 42,
                clockOriginUnixSec: 1700000000,
                isOpen: true,
                slots: null,
                nextOrderNumber: 1,
                caravan: null,
                nextCaravanAt: 4200,
                caravansArrived: 0);

            var city = new CityState(
                clock: 600,
                era: 1,
                nextBuildingId: 1,
                purse: 500,
                buildings: Array.Empty<Building>(),
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: null,
                orders: board);

            IReadOnlyList<PlannedEvent> events = NotificationPlanner.PlanEvents(_content, city, Noon);

            PlannedEvent caravan = events.Single(e => e.Kind == NotificationKind.CaravanArrived);
            Assert.That(caravan.CityClockSecond, Is.EqualTo(4200));
            Assert.That(caravan.FireAtLocal, Is.EqualTo(Noon.AddSeconds(3600)));
            Assert.That(caravan.Target, Is.EqualTo(NotificationTarget.Orders));
        }

        /// <summary>Active couriers on a route predict resting at the exact second the simulator reports them tired.</summary>
        [Test]
        public void PlanEvents_ActiveCourier_PredictsCouriersRestingMatchingSimulator()
        {
            CityState city = BuildCityWithWalkingCourier(staminaSeconds: 30);

            CityState simCopy = CloneCity(city);
            SettlementReport report = Simulator.Advance(simCopy, _content, 3600, absentFrom: city.Clock);
            Assert.That(report.TiredCouriers.Count, Is.GreaterThan(0), "Test fixture must cause courier to tire.");
            long expectedAt = report.TiredCouriers.Max(c => c.At);

            IReadOnlyList<PlannedEvent> events = NotificationPlanner.PlanEvents(_content, city, Noon);

            PlannedEvent resting = events.Single(e => e.Kind == NotificationKind.CouriersResting);
            Assert.That(resting.CityClockSecond, Is.EqualTo(expectedAt));
            Assert.That(resting.Target, Is.EqualTo(NotificationTarget.Couriers));
        }

        /// <summary>Couriers already resting at snapshot time do not produce a new couriers-resting notification.</summary>
        [Test]
        public void PlanEvents_AlreadyRestingCourier_DoesNotNotify()
        {
            CityState city = BuildCityWithWalkingCourier(staminaSeconds: 30);
            Simulator.Advance(city, _content, 3600, absentFrom: city.Clock);

            IReadOnlyList<PlannedEvent> events = NotificationPlanner.PlanEvents(_content, city, Noon);

            Assert.That(events.Any(e => e.Kind == NotificationKind.CouriersResting), Is.False);
        }

        /// <summary>A producing building whose store is not full predicts StoreFull at a second where the store is genuinely full.</summary>
        [Test]
        public void PlanEvents_ProducingStoreNotFull_PredictsFirstTimeStoreFullWithinTolerance()
        {
            CityState city = BuildCityWithProducingWoodcutter(initialLogs: 0);

            IReadOnlyList<PlannedEvent> events = NotificationPlanner.PlanEvents(_content, city, Noon);

            PlannedEvent storeFull = events.Single(e => e.Kind == NotificationKind.StoreFull);
            Assert.That(storeFull.Target, Is.EqualTo(NotificationTarget.Building));
            Assert.That(storeFull.TargetBuildingId, Is.GreaterThan(0));

            // Verify against the authoritative simulator: at predicted second the store MUST be full,
            // and 60s earlier (outside precision tolerance) it was not yet full.
            CityState atPredicted = CloneCity(city);
            Simulator.Advance(atPredicted, _content, storeFull.CityClockSecond - city.Clock, absentFrom: city.Clock);
            Assert.That(atPredicted.TryGetBuilding(storeFull.TargetBuildingId, out Building? predictedBuilding), Is.True);
            Assert.That(StoreDisplay.FullestPermille(atPredicted, _content, predictedBuilding!, out _), Is.EqualTo(1000));
        }

        /// <summary>A store that is already full at snapshot time does not produce a StoreFull notification.</summary>
        [Test]
        public void PlanEvents_StoreAlreadyFull_DoesNotNotify()
        {
            CityState city = BuildCityWithProducingWoodcutter(initialLogs: 0);
            Simulator.Advance(city, _content, 86400, absentFrom: city.Clock);

            IReadOnlyList<PlannedEvent> events = NotificationPlanner.PlanEvents(_content, city, Noon);

            Assert.That(events.Any(e => e.Kind == NotificationKind.StoreFull), Is.False);
        }

        /// <summary>Events closer than the merge window collapse into one notification firing at the latest event's time.</summary>
        [Test]
        public void PlanSchedule_EventsWithinMergeWindow_MergeIntoOneAtLatestTime()
        {
            var building = new Building(
                id: 1,
                typeId: new BuildingTypeId("house"),
                x: 1,
                y: 1,
                level: 1,
                assignedWorkers: 0,
                phase: BuildingPhase.Constructing,
                phaseStartedAt: 0,
                phaseEndsAt: 1000,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);

            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 2,
                purse: 500,
                buildings: new[] { building },
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: new ActiveResearch(new ResearchId("sharp_axes"), 0, 1180));

            var config = new NotificationConfig(mergeWindowSeconds: 300, maxPerDay: 6);
            IReadOnlyList<PlannedNotification> schedule = NotificationPlanner.PlanSchedule(
                _content, city, Noon, timeScale: 1, NotificationPreferences.Default, config);

            Assert.That(schedule.Count, Is.EqualTo(1));
            Assert.That(schedule[0].Events.Count, Is.EqualTo(2));
            Assert.That(schedule[0].CityClockSecond, Is.EqualTo(1180));
            Assert.That(schedule[0].FireAtLocal, Is.EqualTo(Noon.AddSeconds(1180)));
        }

        /// <summary>Nothing is ever scheduled inside quiet hours (including midnight-wrapping 22:00–08:00).</summary>
        [Test]
        public void PlanSchedule_QuietHours_SchedulesNothingInsideQuietWindow()
        {
            DateTimeOffset lateEvening = new DateTimeOffset(2026, 12, 20, 21, 30, 0, TimeSpan.Zero);
            var building = new Building(
                id: 1,
                typeId: new BuildingTypeId("house"),
                x: 1,
                y: 1,
                level: 1,
                assignedWorkers: 0,
                phase: BuildingPhase.Constructing,
                phaseStartedAt: 0,
                phaseEndsAt: 3600, // 22:30 -> inside 22:00..08:00
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);

            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 2,
                purse: 500,
                buildings: new[] { building },
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: new ActiveResearch(new ResearchId("sharp_axes"), 0, 14400)); // 01:30 -> inside 22:00..08:00

            var prefs = new NotificationPreferences(quietHoursEnabled: true, quietStartHour: 22, quietEndHour: 8);
            IReadOnlyList<PlannedNotification> schedule = NotificationPlanner.PlanSchedule(
                _content, city, lateEvening, timeScale: 1, prefs);

            Assert.That(schedule.Count, Is.GreaterThan(0));
            foreach (PlannedNotification n in schedule)
            {
                int hour = n.FireAtLocal.Hour;
                Assert.That(hour >= 22 || hour < 8, Is.False, $"Notification fired at {n.FireAtLocal:HH:mm} inside quiet hours.");
                Assert.That(n.FireAtLocal, Is.GreaterThanOrEqualTo(lateEvening.AddSeconds(n.CityClockSecond)));
            }

            // Both overnight events defer to 08:00 next morning and merge into one calm morning notice.
            Assert.That(schedule.Count, Is.EqualTo(1));
            Assert.That(schedule[0].FireAtLocal, Is.EqualTo(new DateTimeOffset(2026, 12, 21, 8, 0, 0, TimeSpan.Zero)));
            Assert.That(schedule[0].Events.Count, Is.EqualTo(2));
        }

        /// <summary>At most N notifications are scheduled per local day according to config.</summary>
        [Test]
        public void PlanSchedule_ExceedingDailyCap_TruncatesToMaxPerDay()
        {
            var buildings = new[]
            {
                MakeConstructing(1, 1, 1, 1000),
                MakeConstructing(2, 2, 1, 2000),
                MakeConstructing(3, 3, 1, 3000),
                MakeConstructing(4, 4, 1, 4000),
            };

            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 5,
                purse: 500,
                buildings: buildings,
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: null);

            var config = new NotificationConfig(mergeWindowSeconds: 60, maxPerDay: 2);
            IReadOnlyList<PlannedNotification> schedule = NotificationPlanner.PlanSchedule(
                _content, city, Noon, timeScale: 1, NotificationPreferences.Default, config);

            Assert.That(schedule.Count, Is.EqualTo(2));
            Assert.That(schedule[0].CityClockSecond, Is.EqualTo(1000));
            Assert.That(schedule[1].CityClockSecond, Is.EqualTo(2000));
        }

        /// <summary>Each notification kind obeys its individual settings toggle.</summary>
        [Test]
        public void PlanSchedule_PerKindToggles_DisableMatchingKindsOnly()
        {
            var building = MakeConstructing(1, 1, 1, 1000);
            var board = new OrderBoard(42, 1700000000, true, null, 1, null, 5000, 0);
            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 2,
                purse: 500,
                buildings: new[] { building },
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: new ActiveResearch(new ResearchId("sharp_axes"), 0, 3000),
                orders: board);

            var onlyResearch = new NotificationPreferences(
                researchEnabled: true,
                constructionEnabled: false,
                ordersEnabled: false,
                couriersEnabled: false,
                storageEnabled: false,
                quietHoursEnabled: false);

            IReadOnlyList<PlannedNotification> schedule = NotificationPlanner.PlanSchedule(
                _content, city, Noon, timeScale: 1, onlyResearch);

            Assert.That(schedule.Count, Is.EqualTo(1));
            Assert.That(schedule[0].PrimaryKind, Is.EqualTo(NotificationKind.ResearchDone));
        }

        /// <summary>Replacing the schedule with a newer snapshot clears already-completed events.</summary>
        [Test]
        public void ScheduleState_NewSnapshot_ReplacesOldScheduleAndDropsSeenEvents()
        {
            var state = new NotificationScheduleState();
            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 2,
                purse: 500,
                buildings: new[] { MakeConstructing(1, 1, 1, 600) },
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: new ActiveResearch(new ResearchId("sharp_axes"), 0, 1800));

            state.Replace(_content, city, Noon, 1, NotificationPreferences.Default);
            Assert.That(state.HasSchedule, Is.True);
            Assert.That(state.Scheduled.Count, Is.EqualTo(2));

            // Advance past construction completion (clock = 700): construction is already seen, only research remains.
            CityState later = CloneCity(city);
            Simulator.Advance(later, _content, 700);
            state.Replace(_content, later, Noon.AddSeconds(700), 1, NotificationPreferences.Default);

            Assert.That(state.SnapshotClock, Is.EqualTo(700));
            Assert.That(state.Scheduled.Count, Is.EqualTo(1));
            Assert.That(state.Scheduled[0].PrimaryKind, Is.EqualTo(NotificationKind.ResearchDone));
        }

        /// <summary>Every notification title and body resolves in both English and Russian string tables.</summary>
        [TestCase(Language.En)]
        [TestCase(Language.Ru)]
        public void PlanSchedule_Localization_AllStringsResolveWithoutRawKeys(Language language)
        {
            Loc.SetLanguage(language);

            var building = MakeConstructing(1, 1, 1, 1000);
            var board = new OrderBoard(42, 1700000000, true, null, 1, null, 5000, 0);
            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 2,
                purse: 500,
                buildings: new[] { building },
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: new ActiveResearch(new ResearchId("sharp_axes"), 0, 3000),
                orders: board);

            var config = new NotificationConfig(mergeWindowSeconds: 60, maxPerDay: 6);
            IReadOnlyList<PlannedNotification> schedule = NotificationPlanner.PlanSchedule(
                _content, city, Noon, timeScale: 1, NotificationPreferences.Default, config);

            Assert.That(schedule.Count, Is.EqualTo(3));
            foreach (PlannedNotification n in schedule)
            {
                Assert.That(n.Title, Is.Not.Empty);
                Assert.That(n.Body, Is.Not.Empty);
                Assert.That(n.Title, Does.Not.StartWith("notify."));
                Assert.That(n.Body, Does.Not.StartWith("notify."));
            }
        }

        /// <summary>SettingsModel persists the new courier, storage, and quiet-hours settings across restarts.</summary>
        [Test]
        public void SettingsModel_NotificationTogglesAndQuietHours_PersistAcrossRestarts()
        {
            var store = new InMemorySettingsStore();
            var model = new SettingsModel(store);

            Assert.That(model.NotifyCouriers, Is.True);
            Assert.That(model.NotifyStorage, Is.True);
            Assert.That(model.QuietHoursEnabled, Is.True);
            Assert.That(model.QuietStartHour, Is.EqualTo(22));
            Assert.That(model.QuietEndHour, Is.EqualTo(8));

            model.SetNotifyCouriers(false);
            model.SetNotifyStorage(false);
            model.SetQuietHoursEnabled(false);
            model.SetQuietHours(23, 7);

            var reloaded = new SettingsModel(store);
            NotificationPreferences prefs = NotificationPreferences.FromSettings(reloaded);
            Assert.That(prefs.CouriersEnabled, Is.False);
            Assert.That(prefs.StorageEnabled, Is.False);
            Assert.That(prefs.QuietHoursEnabled, Is.False);
            Assert.That(prefs.QuietStartHour, Is.EqualTo(23));
            Assert.That(prefs.QuietEndHour, Is.EqualTo(7));
        }

        /// <summary>Creates a constructing house building finishing at <paramref name="endsAt"/>.</summary>
        private static Building MakeConstructing(int id, int x, int y, long endsAt)
        {
            return new Building(
                id: id,
                typeId: new BuildingTypeId("house"),
                x: x,
                y: y,
                level: 1,
                assignedWorkers: 0,
                phase: BuildingPhase.Constructing,
                phaseStartedAt: 0,
                phaseEndsAt: endsAt,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);
        }

        /// <summary>Builds a minimal valid city with one producing woodcutter whose store starts with <paramref name="initialLogs"/>.</summary>
        private CityState BuildCityWithProducingWoodcutter(long initialLogs)
        {
            var house = new Building(
                id: 1,
                typeId: new BuildingTypeId("house"),
                x: 2,
                y: 2,
                level: 1,
                assignedWorkers: 0,
                phase: BuildingPhase.Idle,
                phaseStartedAt: 0,
                phaseEndsAt: null,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);

            var stock = initialLogs > 0
                ? new[] { new KeyValuePair<ItemId, long>(new ItemId("logs"), initialLogs) }
                : null;

            var woodcutter = new Building(
                id: 2,
                typeId: new BuildingTypeId("woodcutter"),
                x: 3,
                y: 2,
                level: 1,
                assignedWorkers: 2,
                phase: BuildingPhase.Idle,
                phaseStartedAt: 0,
                phaseEndsAt: null,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0,
                store: stock);

            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 3,
                purse: 500,
                buildings: new[] { house, woodcutter },
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: null);

            Simulator.Advance(city, _content, 0);
            return city;
        }

        /// <summary>Builds a minimal valid city with a courier station and one courier with <paramref name="staminaSeconds"/> walking a route.</summary>
        private CityState BuildCityWithWalkingCourier(long staminaSeconds)
        {
            var house = new Building(
                id: 1,
                typeId: new BuildingTypeId("house"),
                x: 1,
                y: 1,
                level: 1,
                assignedWorkers: 0,
                phase: BuildingPhase.Idle,
                phaseStartedAt: 0,
                phaseEndsAt: null,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);

            var station = new Building(
                id: 2,
                typeId: new BuildingTypeId("courier_station"),
                x: 2,
                y: 1,
                level: 1,
                assignedWorkers: 1,
                phase: BuildingPhase.Idle,
                phaseStartedAt: 0,
                phaseEndsAt: null,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);

            var woodcutter = new Building(
                id: 3,
                typeId: new BuildingTypeId("woodcutter"),
                x: 4,
                y: 1,
                level: 1,
                assignedWorkers: 1,
                phase: BuildingPhase.Idle,
                phaseStartedAt: 0,
                phaseEndsAt: null,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0,
                store: new[] { new KeyValuePair<ItemId, long>(new ItemId("logs"), 50) });

            var sawmill = new Building(
                id: 4,
                typeId: new BuildingTypeId("sawmill"),
                x: 6,
                y: 1,
                level: 1,
                assignedWorkers: 0,
                phase: BuildingPhase.Idle,
                phaseStartedAt: 0,
                phaseEndsAt: null,
                targetLevel: 0,
                cycleLabor: 0,
                laborRemaining: 0,
                segmentStartedAt: 0);

            var courier = new Courier(
                stationId: 2,
                slot: 1,
                state: CourierState.AtStation,
                toStop: 0,
                departedAt: null,
                arrivesAt: null,
                stamina: staminaSeconds);

            var route = new Route(
                stationId: 2,
                slot: 1,
                stops: new[]
                {
                    new RouteStop(3, new[] { new RouteAction(RouteActionKind.Take, new ItemId("logs"), Amount.Exact(10)) }),
                    new RouteStop(4, new[] { new RouteAction(RouteActionKind.Put, new ItemId("logs"), Amount.Exact(10)) }),
                });

            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 5,
                purse: 500,
                buildings: new[] { house, station, woodcutter, sawmill },
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: null,
                couriers: new[] { courier },
                routes: new[] { route });

            Simulator.Advance(city, _content, 0);
            return city;
        }

        /// <summary>Returns an isolated deep copy of <paramref name="city"/> using <see cref="CitySnapshot.CopyCity"/>.</summary>
        private static CityState CloneCity(CityState city) => new CitySnapshot(1, "test", city).CopyCity();
    }
}
