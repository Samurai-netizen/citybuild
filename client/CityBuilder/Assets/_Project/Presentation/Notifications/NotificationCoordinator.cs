#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Client.Presentation.Tutorial;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Coordinates local notification planning, pause/resume scheduling, permission prompts, and tap routing (M1-11 part B).
    /// Pure C#; delegates OS calls to <see cref="ILocalNotificationPlatform"/> and navigation to <see cref="INotificationRouter"/>.
    /// </summary>
    public sealed class NotificationCoordinator : INotificationPermissionPrompt
    {
        /// <summary>OS notification platform adapter.</summary>
        private readonly ILocalNotificationPlatform _platform;

        /// <summary>Screen navigation router for tapped notifications.</summary>
        private readonly INotificationRouter _router;

        /// <summary>Loaded game content.</summary>
        private readonly GameContent _content;

        /// <summary>Player notification preferences.</summary>
        private readonly SettingsModel _settings;

        /// <summary>Simulation time scale (game seconds per real second).</summary>
        private readonly int _timeScale;

        /// <summary>Planner configuration (merge window, daily cap, lookahead).</summary>
        private readonly NotificationConfig _config;

        /// <summary>Local wall-clock provider.</summary>
        private readonly Func<DateTimeOffset> _localNow;

        /// <summary>Latest authoritative server snapshot, or null before the first snapshot arrives.</summary>
        private CitySnapshot? _latestSnapshot;

        /// <summary>Local wall-clock time when <see cref="_latestSnapshot"/> was received.</summary>
        private DateTimeOffset _snapshotReceivedLocal;

        /// <summary>Current planned events and notifications for the latest snapshot.</summary>
        public NotificationScheduleState Schedule { get; } = new NotificationScheduleState();

        /// <summary>Creates a coordinator over the platform, router, content, settings, and local clock.</summary>
        /// <param name="platform">OS notification platform adapter.</param>
        /// <param name="router">Screen navigation router for tapped notifications.</param>
        /// <param name="content">Loaded game content.</param>
        /// <param name="settings">Player notification preferences.</param>
        /// <param name="timeScale">Simulation time scale (game seconds per real second).</param>
        /// <param name="config">Optional notification merge/cap/lookahead configuration.</param>
        /// <param name="localNow">Optional local wall-clock provider (defaults to <see cref="DateTimeOffset.Now"/>).</param>
        public NotificationCoordinator(
            ILocalNotificationPlatform platform,
            INotificationRouter router,
            GameContent content,
            SettingsModel settings,
            int timeScale,
            NotificationConfig? config = null,
            Func<DateTimeOffset>? localNow = null)
        {
            _platform = platform ?? throw new ArgumentNullException(nameof(platform));
            _router = router ?? throw new ArgumentNullException(nameof(router));
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _timeScale = timeScale > 0 ? timeScale : 1;
            _config = config ?? NotificationConfig.Default;
            _localNow = localNow ?? (() => DateTimeOffset.Now);
        }

        /// <summary>Replaces the cached snapshot and recomputes <see cref="Schedule"/>.</summary>
        /// <param name="snapshot">Latest authoritative server snapshot.</param>
        public void OnSnapshot(CitySnapshot snapshot)
        {
            _latestSnapshot = snapshot ?? throw new ArgumentNullException(nameof(snapshot));
            _snapshotReceivedLocal = _localNow();
            RecomputeSchedule();
        }

        /// <summary>Recomputes <see cref="Schedule"/> using updated player settings if a snapshot is available.</summary>
        public void OnSettingsChanged()
        {
            if (_latestSnapshot != null)
            {
                RecomputeSchedule();
            }
        }

        /// <summary>
        /// Handles app pause/resume: on pause (<paramref name="paused"/> true), refreshes the schedule and registers it
        /// with the platform; on resume (<paramref name="paused"/> false), clears all notifications and routes any tapped payload.
        /// </summary>
        /// <param name="paused">True when going to background; false when returning to foreground.</param>
        public void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                if (_latestSnapshot != null)
                {
                    RecomputeSchedule();
                }

                _platform.ClearAll();
                if (Schedule.Scheduled.Count > 0)
                {
                    _platform.Schedule(Schedule.Scheduled);
                }
            }
            else
            {
                _platform.ClearAll();
                RoutePendingLaunchNotification();
            }
        }

        /// <summary>Consumes any pending notification launch payload and routes it through the router. Returns true if routed.</summary>
        public bool RoutePendingLaunchNotification()
        {
            string? payload = _platform.ConsumeLastLaunchPayload();
            if (!NotificationPayload.TryDecode(payload, out NotificationTarget target, out int? buildingId))
            {
                return false;
            }

            switch (target)
            {
                case NotificationTarget.Research:
                    _router.OpenResearch();
                    return true;
                case NotificationTarget.Building:
                    _router.OpenBuilding(buildingId);
                    return true;
                case NotificationTarget.Couriers:
                    _router.OpenCouriers(buildingId);
                    return true;
                case NotificationTarget.Orders:
                    _router.OpenOrders();
                    return true;
                default:
                    return false;
            }
        }

        /// <inheritdoc/>
        public void RequestPermission()
        {
            _platform.RequestPermission();
        }

        /// <summary>Rebuilds <see cref="Schedule"/> from the latest snapshot and current settings.</summary>
        private void RecomputeSchedule()
        {
            if (_latestSnapshot == null)
            {
                Schedule.Clear();
                return;
            }

            NotificationPreferences preferences = NotificationPreferences.FromSettings(_settings);
            Schedule.Replace(_content, _latestSnapshot, _snapshotReceivedLocal, _timeScale, preferences, _config);
        }
    }
}
