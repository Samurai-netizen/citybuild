#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Pure C# notification planner (M1-11 part A): from a server snapshot, predicts upcoming events worth returning for
    /// (research done, construction/upgrade done, couriers resting, caravan arrived, first-time store full), merges events
    /// within the merge window, avoids quiet hours, enforces the daily cap, and obeys per-kind toggles.
    /// </summary>
    public static class NotificationPlanner
    {
        /// <summary>Lists all upcoming notable events from <paramref name="snapshot"/> in chronological order.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="snapshot">Server city snapshot (never mutated).</param>
        /// <param name="snapshotReceivedLocal">Local wall-clock time when the snapshot was received.</param>
        /// <param name="timeScale">Simulation time scale (at least 1).</param>
        /// <param name="config">Optional planner configuration; defaults to <see cref="NotificationConfig.Default"/>.</param>
        public static IReadOnlyList<PlannedEvent> PlanEvents(
            GameContent content,
            CityState snapshot,
            DateTimeOffset snapshotReceivedLocal,
            int timeScale = 1,
            NotificationConfig? config = null)
        {
            throw new NotImplementedException();
        }

        /// <summary>Builds the filtered, merged, quiet-hours-safe, daily-capped notification schedule from <paramref name="snapshot"/>.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="snapshot">Server city snapshot (never mutated).</param>
        /// <param name="snapshotReceivedLocal">Local wall-clock time when the snapshot was received.</param>
        /// <param name="timeScale">Simulation time scale (at least 1).</param>
        /// <param name="preferences">Player toggles and quiet hours.</param>
        /// <param name="config">Optional planner configuration; defaults to <see cref="NotificationConfig.Default"/>.</param>
        public static IReadOnlyList<PlannedNotification> PlanSchedule(
            GameContent content,
            CityState snapshot,
            DateTimeOffset snapshotReceivedLocal,
            int timeScale,
            NotificationPreferences preferences,
            NotificationConfig? config = null)
        {
            throw new NotImplementedException();
        }
    }
}
