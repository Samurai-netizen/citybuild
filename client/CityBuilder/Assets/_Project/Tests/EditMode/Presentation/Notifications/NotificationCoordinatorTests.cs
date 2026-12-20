#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Notifications;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Notifications
{
    /// <summary>
    /// Tests for <see cref="NotificationCoordinator"/> and <see cref="NotificationPayload"/> (M1-11 part B):
    /// pause/resume scheduling and clearing, snapshot and settings refresh, tap intent routing, and permission delegation.
    /// </summary>
    public sealed class NotificationCoordinatorTests
    {
        /// <summary>Fixed local clock at 12:00 noon (outside default quiet hours 22:00–08:00).</summary>
        private static readonly DateTimeOffset Noon = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        /// <summary>Shared loaded game content for tests.</summary>
        private GameContent _content = null!;

        /// <summary>Fake platform recording every OS notification call.</summary>
        private FakeNotificationPlatform _platform = null!;

        /// <summary>Fake router recording every navigation call.</summary>
        private FakeNotificationRouter _router = null!;

        /// <summary>In-memory settings model.</summary>
        private SettingsModel _settings = null!;

        /// <summary>Current simulated local wall clock.</summary>
        private DateTimeOffset _now;

        /// <summary>Loads content, sets English localization, and prepares fresh fakes.</summary>
        [SetUp]
        public void SetUp()
        {
            Loc.SetLanguage(Language.En);
            _content = Content();
            _platform = new FakeNotificationPlatform();
            _router = new FakeNotificationRouter();
            _settings = new SettingsModel(new InMemorySettingsStore());
            _now = Noon;
        }

        /// <summary>Payload round-trips every notification target with and without a building id.</summary>
        [Test]
        public void Payload_EncodeDecode_RoundTripsAllTargets()
        {
            AssertRoundTrip(NotificationTarget.Research, null);
            AssertRoundTrip(NotificationTarget.Orders, null);
            AssertRoundTrip(NotificationTarget.Building, 42);
            AssertRoundTrip(NotificationTarget.Building, null);
            AssertRoundTrip(NotificationTarget.Couriers, 7);
            AssertRoundTrip(NotificationTarget.Couriers, null);

            Assert.That(NotificationPayload.TryDecode(null, out NotificationTarget emptyTarget, out int? emptyId), Is.False);
            Assert.That(emptyTarget, Is.EqualTo(NotificationTarget.None));
            Assert.That(emptyId, Is.Null);
            Assert.That(NotificationPayload.TryDecode("unknown:12", out _, out _), Is.False);
        }

        /// <summary>Pausing clears old notifications and schedules current ones; resuming clears all notifications.</summary>
        [Test]
        public void OnApplicationPause_SchedulesOnPause_AndClearsOnResume()
        {
            NotificationCoordinator coordinator = CreateCoordinator();
            CityState city = CreateCityWithResearch(clock: 0, finishesAt: 600);
            coordinator.OnSnapshot(new CitySnapshot(1, "TestTown", city));

            coordinator.OnApplicationPause(true);

            Assert.That(_platform.ClearCount, Is.EqualTo(1));
            Assert.That(_platform.Scheduled.Count, Is.EqualTo(1));
            Assert.That(_platform.Scheduled[0].Target, Is.EqualTo(NotificationTarget.Research));
            Assert.That(_platform.Scheduled[0].FireAtLocal, Is.EqualTo(Noon.AddSeconds(600)));

            coordinator.OnApplicationPause(false);

            Assert.That(_platform.ClearCount, Is.EqualTo(2));
            Assert.That(_platform.Scheduled, Is.Empty);
        }

        /// <summary>A newer snapshot replaces the previous schedule so completed work is not scheduled on pause.</summary>
        [Test]
        public void OnSnapshot_ReplacesOldSchedule_BeforePause()
        {
            NotificationCoordinator coordinator = CreateCoordinator();
            coordinator.OnSnapshot(new CitySnapshot(1, "TestTown", CreateCityWithResearch(clock: 0, finishesAt: 600)));
            Assert.That(coordinator.Schedule.Scheduled.Count, Is.EqualTo(1));

            var done = new CityState(
                clock: 600,
                era: 1,
                nextBuildingId: 1,
                purse: 1000,
                buildings: Array.Empty<Building>(),
                completedResearch: new[] { new ResearchId("sharp_axes") },
                activeResearch: null);
            coordinator.OnSnapshot(new CitySnapshot(2, "TestTown", done));

            coordinator.OnApplicationPause(true);

            Assert.That(_platform.Scheduled, Is.Empty);
        }

        /// <summary>Changing notification settings refreshes the schedule so disabled categories are not scheduled.</summary>
        [Test]
        public void OnSettingsChanged_UpdatesSchedule_RespectedOnPause()
        {
            NotificationCoordinator coordinator = CreateCoordinator();
            coordinator.OnSnapshot(new CitySnapshot(1, "TestTown", CreateCityWithResearch(clock: 0, finishesAt: 600)));
            Assert.That(coordinator.Schedule.Scheduled.Count, Is.EqualTo(1));

            _settings.SetNotifyResearch(false);
            coordinator.OnSettingsChanged();
            coordinator.OnApplicationPause(true);

            Assert.That(_platform.Scheduled, Is.Empty);
        }

        /// <summary>Routing dispatches each tapped notification target to the corresponding screen and consumes it once.</summary>
        [Test]
        public void RoutePendingLaunchNotification_RoutesEachTargetOnce()
        {
            NotificationCoordinator coordinator = CreateCoordinator();

            _platform.PendingLaunchPayload = NotificationPayload.Encode(NotificationTarget.Research);
            Assert.That(coordinator.RoutePendingLaunchNotification(), Is.True);
            Assert.That(_router.Calls, Is.EqualTo(new[] { "research" }));
            Assert.That(coordinator.RoutePendingLaunchNotification(), Is.False);

            _platform.PendingLaunchPayload = NotificationPayload.Encode(NotificationTarget.Building, 15);
            Assert.That(coordinator.RoutePendingLaunchNotification(), Is.True);
            Assert.That(_router.Calls, Is.EqualTo(new[] { "research", "building:15" }));

            _platform.PendingLaunchPayload = NotificationPayload.Encode(NotificationTarget.Couriers, 3);
            Assert.That(coordinator.RoutePendingLaunchNotification(), Is.True);
            Assert.That(_router.Calls, Is.EqualTo(new[] { "research", "building:15", "couriers:3" }));

            _platform.PendingLaunchPayload = NotificationPayload.Encode(NotificationTarget.Orders);
            Assert.That(coordinator.RoutePendingLaunchNotification(), Is.True);
            Assert.That(_router.Calls, Is.EqualTo(new[] { "research", "building:15", "couriers:3", "orders" }));
        }

        /// <summary>Resuming from background routes any tapped notification payload automatically.</summary>
        [Test]
        public void OnApplicationPause_False_RoutesPendingPayload()
        {
            NotificationCoordinator coordinator = CreateCoordinator();
            _platform.PendingLaunchPayload = NotificationPayload.Encode(NotificationTarget.Orders);

            coordinator.OnApplicationPause(false);

            Assert.That(_router.Calls, Is.EqualTo(new[] { "orders" }));
        }

        /// <summary>Permission prompt delegates directly to the platform adapter.</summary>
        [Test]
        public void RequestPermission_DelegatesToPlatform()
        {
            NotificationCoordinator coordinator = CreateCoordinator();

            coordinator.RequestPermission();

            Assert.That(_platform.PermissionRequestCount, Is.EqualTo(1));
        }

        /// <summary>Creates a coordinator using the test fakes and fixed local clock.</summary>
        private NotificationCoordinator CreateCoordinator()
        {
            return new NotificationCoordinator(
                _platform,
                _router,
                _content,
                _settings,
                timeScale: 1,
                NotificationConfig.Default,
                () => _now);
        }

        /// <summary>Asserts that encoding and decoding <paramref name="target"/> and <paramref name="buildingId"/> preserves both values.</summary>
        private static void AssertRoundTrip(NotificationTarget target, int? buildingId)
        {
            string encoded = NotificationPayload.Encode(target, buildingId);
            Assert.That(NotificationPayload.TryDecode(encoded, out NotificationTarget decodedTarget, out int? decodedId), Is.True);
            Assert.That(decodedTarget, Is.EqualTo(target));
            Assert.That(decodedId, Is.EqualTo(buildingId));
        }

        /// <summary>Builds a minimal Era I city with one active research finishing at <paramref name="finishesAt"/>.</summary>
        private static CityState CreateCityWithResearch(long clock, long finishesAt)
        {
            return new CityState(
                clock: clock,
                era: 1,
                nextBuildingId: 1,
                purse: 1000,
                buildings: Array.Empty<Building>(),
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: new ActiveResearch(new ResearchId("sharp_axes"), clock, finishesAt));
        }

        /// <summary>Fake OS notification platform for EditMode tests.</summary>
        private sealed class FakeNotificationPlatform : ILocalNotificationPlatform
        {
            /// <summary>Number of times <see cref="ClearAll"/> was called.</summary>
            public int ClearCount { get; private set; }

            /// <summary>Number of times <see cref="RequestPermission"/> was called.</summary>
            public int PermissionRequestCount { get; private set; }

            /// <summary>Currently scheduled notifications.</summary>
            public List<PlannedNotification> Scheduled { get; } = new List<PlannedNotification>();

            /// <summary>Launch payload returned once by <see cref="ConsumeLastLaunchPayload"/>.</summary>
            public string? PendingLaunchPayload { get; set; }

            /// <inheritdoc/>
            public void Initialize()
            {
            }

            /// <inheritdoc/>
            public void RequestPermission()
            {
                PermissionRequestCount++;
            }

            /// <inheritdoc/>
            public void Schedule(IReadOnlyList<PlannedNotification> notifications)
            {
                Scheduled.Clear();
                Scheduled.AddRange(notifications);
            }

            /// <inheritdoc/>
            public void ClearAll()
            {
                ClearCount++;
                Scheduled.Clear();
            }

            /// <inheritdoc/>
            public string? ConsumeLastLaunchPayload()
            {
                string? payload = PendingLaunchPayload;
                PendingLaunchPayload = null;
                return payload;
            }
        }

        /// <summary>Fake screen router recording routed targets.</summary>
        private sealed class FakeNotificationRouter : INotificationRouter
        {
            /// <summary>Recorded navigation calls in order.</summary>
            public List<string> Calls { get; } = new List<string>();

            /// <inheritdoc/>
            public void OpenResearch() => Calls.Add("research");

            /// <inheritdoc/>
            public void OpenBuilding(int? buildingId) => Calls.Add(buildingId.HasValue ? $"building:{buildingId.Value}" : "building");

            /// <inheritdoc/>
            public void OpenCouriers(int? buildingId) => Calls.Add(buildingId.HasValue ? $"couriers:{buildingId.Value}" : "couriers");

            /// <inheritdoc/>
            public void OpenOrders() => Calls.Add("orders");
        }
    }
}
