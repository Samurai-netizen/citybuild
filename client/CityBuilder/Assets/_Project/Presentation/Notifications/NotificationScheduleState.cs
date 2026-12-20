#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Core;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Holds the current planned notification schedule for the latest city snapshot (M1-11 part A).
    /// Calling <see cref="Replace(GameContent, CitySnapshot, DateTimeOffset, int, NotificationPreferences, NotificationConfig?)"/>
    /// on a new snapshot discards the previous schedule so nothing fires for events already seen.
    /// </summary>
    public sealed class NotificationScheduleState
    {
        /// <summary>Current scheduled notifications, replaced as a whole on every snapshot.</summary>
        private IReadOnlyList<PlannedNotification> _scheduled = Array.Empty<PlannedNotification>();

        /// <summary>Current raw planned events, replaced as a whole on every snapshot (for the HUD "next" strip).</summary>
        private IReadOnlyList<PlannedEvent> _events = Array.Empty<PlannedEvent>();

        /// <summary>City-clock second of the snapshot that produced <see cref="Scheduled"/>.</summary>
        public long SnapshotClock { get; private set; }

        /// <summary>Whether any snapshot has been planned yet.</summary>
        public bool HasSchedule { get; private set; }

        /// <summary>Currently planned notifications for the latest snapshot.</summary>
        public IReadOnlyList<PlannedNotification> Scheduled => _scheduled;

        /// <summary>Currently predicted raw events for the latest snapshot.</summary>
        public IReadOnlyList<PlannedEvent> Events => _events;

        /// <summary>Replaces the entire schedule from a new <see cref="CitySnapshot"/>.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="snapshot">Latest authoritative server snapshot.</param>
        /// <param name="snapshotReceivedLocal">Local wall-clock time when the snapshot was received.</param>
        /// <param name="timeScale">Simulation time scale (1 in production, higher with DevTimeScale).</param>
        /// <param name="preferences">Player notification preferences.</param>
        /// <param name="config">Optional planner configuration.</param>
        public void Replace(
            GameContent content,
            CitySnapshot snapshot,
            DateTimeOffset snapshotReceivedLocal,
            int timeScale,
            NotificationPreferences preferences,
            NotificationConfig? config = null)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            Replace(content, snapshot.CopyCity(), snapshotReceivedLocal, timeScale, preferences, config, snapshot.Orders?.NextCaravanAt);
        }

        /// <summary>Replaces the entire schedule from a <see cref="CityState"/>.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="snapshot">Latest city state.</param>
        /// <param name="snapshotReceivedLocal">Local wall-clock time when the snapshot was received.</param>
        /// <param name="timeScale">Simulation time scale (1 in production, higher with DevTimeScale).</param>
        /// <param name="preferences">Player notification preferences.</param>
        /// <param name="config">Optional planner configuration.</param>
        /// <param name="nextCaravanAtOverride">Optional caravan arrival clock second from <see cref="OrdersSnapshot"/>.</param>
        public void Replace(
            GameContent content,
            CityState snapshot,
            DateTimeOffset snapshotReceivedLocal,
            int timeScale,
            NotificationPreferences preferences,
            NotificationConfig? config = null,
            long? nextCaravanAtOverride = null)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (preferences == null)
            {
                throw new ArgumentNullException(nameof(preferences));
            }

            NotificationConfig cfg = config ?? NotificationConfig.Default;
            IReadOnlyList<PlannedEvent> rawEvents = NotificationPlanner.PlanEvents(
                content, snapshot, snapshotReceivedLocal, timeScale, cfg, nextCaravanAtOverride);

            _events = rawEvents;
            _scheduled = NotificationPlanner.BuildScheduleFromEvents(rawEvents, preferences, cfg);
            SnapshotClock = snapshot.Clock;
            HasSchedule = true;
        }

        /// <summary>Clears the schedule.</summary>
        public void Clear()
        {
            SnapshotClock = 0;
            HasSchedule = false;
            _events = Array.Empty<PlannedEvent>();
            _scheduled = Array.Empty<PlannedNotification>();
        }
    }
}
