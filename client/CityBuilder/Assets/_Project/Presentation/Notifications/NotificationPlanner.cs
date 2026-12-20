#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Display;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Pure C# notification planner (M1-11 part A): from a server snapshot, predicts upcoming events worth returning for
    /// (research done, construction/upgrade done, couriers resting, caravan arrived, first-time store full), merges events
    /// within the merge window, defers events out of quiet hours, enforces the daily cap, and obeys per-kind toggles.
    /// </summary>
    public static class NotificationPlanner
    {
        /// <summary>Lists all upcoming notable events from a <see cref="CitySnapshot"/> in chronological order.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="snapshot">Authoritative server snapshot (never mutated).</param>
        /// <param name="snapshotReceivedLocal">Local wall-clock time when the snapshot was received.</param>
        /// <param name="timeScale">Simulation time scale (at least 1).</param>
        /// <param name="config">Optional planner configuration; defaults to <see cref="NotificationConfig.Default"/>.</param>
        public static IReadOnlyList<PlannedEvent> PlanEvents(
            GameContent content,
            CitySnapshot snapshot,
            DateTimeOffset snapshotReceivedLocal,
            int timeScale = 1,
            NotificationConfig? config = null)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            long? nextCaravanAt = snapshot.Orders?.NextCaravanAt;
            return PlanEvents(content, snapshot.CopyCity(), snapshotReceivedLocal, timeScale, config, nextCaravanAt);
        }

        /// <summary>Lists all upcoming notable events from a <see cref="CityState"/> in chronological order.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="snapshot">Server city state (never mutated).</param>
        /// <param name="snapshotReceivedLocal">Local wall-clock time when the snapshot was received.</param>
        /// <param name="timeScale">Simulation time scale (at least 1).</param>
        /// <param name="config">Optional planner configuration; defaults to <see cref="NotificationConfig.Default"/>.</param>
        /// <param name="nextCaravanAtOverride">Optional caravan arrival clock second from <see cref="OrdersSnapshot"/>.</param>
        public static IReadOnlyList<PlannedEvent> PlanEvents(
            GameContent content,
            CityState snapshot,
            DateTimeOffset snapshotReceivedLocal,
            int timeScale = 1,
            NotificationConfig? config = null,
            long? nextCaravanAtOverride = null)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            int safeScale = timeScale < 1 ? 1 : timeScale;
            NotificationConfig cfg = config ?? NotificationConfig.Default;
            long now = snapshot.Clock;
            long horizonEnd = checked(now + cfg.LookaheadSeconds);

            var events = new List<PlannedEvent>();

            CollectResearchEvent(content, snapshot, snapshotReceivedLocal, safeScale, now, horizonEnd, events);
            CollectBuildingEvents(content, snapshot, snapshotReceivedLocal, safeScale, now, horizonEnd, events);
            CollectCaravanEvent(snapshot, nextCaravanAtOverride, snapshotReceivedLocal, safeScale, now, horizonEnd, events);
            CollectSimulatedEvents(content, snapshot, snapshotReceivedLocal, safeScale, now, cfg, events);

            events.Sort(CompareEvents);
            return events;
        }

        /// <summary>Builds the filtered, quiet-hours-safe, merged, daily-capped notification schedule from a <see cref="CitySnapshot"/>.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="snapshot">Authoritative server snapshot (never mutated).</param>
        /// <param name="snapshotReceivedLocal">Local wall-clock time when the snapshot was received.</param>
        /// <param name="timeScale">Simulation time scale (at least 1).</param>
        /// <param name="preferences">Player toggles and quiet hours.</param>
        /// <param name="config">Optional planner configuration; defaults to <see cref="NotificationConfig.Default"/>.</param>
        public static IReadOnlyList<PlannedNotification> PlanSchedule(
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

            return PlanSchedule(content, snapshot.CopyCity(), snapshotReceivedLocal, timeScale, preferences, config, snapshot.Orders?.NextCaravanAt);
        }

        /// <summary>Builds the filtered, quiet-hours-safe, merged, daily-capped notification schedule from a <see cref="CityState"/>.</summary>
        /// <param name="content">Loaded game content.</param>
        /// <param name="snapshot">Server city state (never mutated).</param>
        /// <param name="snapshotReceivedLocal">Local wall-clock time when the snapshot was received.</param>
        /// <param name="timeScale">Simulation time scale (at least 1).</param>
        /// <param name="preferences">Player toggles and quiet hours.</param>
        /// <param name="config">Optional planner configuration; defaults to <see cref="NotificationConfig.Default"/>.</param>
        /// <param name="nextCaravanAtOverride">Optional caravan arrival clock second from <see cref="OrdersSnapshot"/>.</param>
        public static IReadOnlyList<PlannedNotification> PlanSchedule(
            GameContent content,
            CityState snapshot,
            DateTimeOffset snapshotReceivedLocal,
            int timeScale,
            NotificationPreferences preferences,
            NotificationConfig? config = null,
            long? nextCaravanAtOverride = null)
        {
            if (preferences == null)
            {
                throw new ArgumentNullException(nameof(preferences));
            }

            NotificationConfig cfg = config ?? NotificationConfig.Default;
            IReadOnlyList<PlannedEvent> rawEvents = PlanEvents(content, snapshot, snapshotReceivedLocal, timeScale, cfg, nextCaravanAtOverride);
            return BuildScheduleFromEvents(rawEvents, preferences, cfg);
        }

        /// <summary>Applies toggles, quiet hours deferral, merge window, and daily cap to precomputed <paramref name="rawEvents"/>.</summary>
        /// <param name="rawEvents">Chronologically sorted raw events.</param>
        /// <param name="preferences">Player toggles and quiet hours.</param>
        /// <param name="config">Scheduling configuration.</param>
        internal static IReadOnlyList<PlannedNotification> BuildScheduleFromEvents(
            IReadOnlyList<PlannedEvent> rawEvents,
            NotificationPreferences preferences,
            NotificationConfig config)
        {
            var adjusted = new List<(PlannedEvent Event, DateTimeOffset AdjustedFireAt)>(rawEvents.Count);
            for (int i = 0; i < rawEvents.Count; i++)
            {
                PlannedEvent ev = rawEvents[i];
                if (!preferences.IsEnabled(ev.Kind))
                {
                    continue;
                }

                DateTimeOffset fireAt = ApplyQuietHours(ev.FireAtLocal, preferences);
                adjusted.Add((ev, fireAt));
            }

            if (adjusted.Count == 0)
            {
                return Array.Empty<PlannedNotification>();
            }

            adjusted.Sort((a, b) =>
            {
                int cmp = a.AdjustedFireAt.CompareTo(b.AdjustedFireAt);
                return cmp != 0 ? cmp : CompareEvents(a.Event, b.Event);
            });

            // Merge consecutive events within MergeWindowSeconds into a single notification firing at the latest time.
            var merged = new List<PlannedNotification>();
            int index = 0;
            while (index < adjusted.Count)
            {
                DateTimeOffset groupAnchor = adjusted[index].AdjustedFireAt;
                DateTimeOffset latestFire = groupAnchor;
                long latestClock = adjusted[index].Event.CityClockSecond;
                var groupEvents = new List<PlannedEvent> { adjusted[index].Event };
                index++;

                while (index < adjusted.Count
                    && (adjusted[index].AdjustedFireAt - groupAnchor).TotalSeconds <= config.MergeWindowSeconds)
                {
                    groupEvents.Add(adjusted[index].Event);
                    if (adjusted[index].AdjustedFireAt > latestFire)
                    {
                        latestFire = adjusted[index].AdjustedFireAt;
                    }

                    if (adjusted[index].Event.CityClockSecond > latestClock)
                    {
                        latestClock = adjusted[index].Event.CityClockSecond;
                    }

                    index++;
                }

                // Re-check quiet hours in case merging pushed the timestamp across a quiet boundary.
                latestFire = ApplyQuietHours(latestFire, preferences);
                merged.Add(BuildNotification(groupEvents, latestClock, latestFire));
            }

            // Enforce per-day cap on local calendar date.
            var perDayCounts = new Dictionary<DateTime, int>();
            var capped = new List<PlannedNotification>(merged.Count);
            for (int i = 0; i < merged.Count; i++)
            {
                PlannedNotification candidate = merged[i];
                DateTime day = candidate.FireAtLocal.Date;
                perDayCounts.TryGetValue(day, out int count);
                if (count >= config.MaxPerDay)
                {
                    continue;
                }

                perDayCounts[day] = count + 1;
                capped.Add(candidate);
            }

            return capped;
        }

        /// <summary>Collects the active research completion event if a research timer is running within the horizon.</summary>
        private static void CollectResearchEvent(
            GameContent content,
            CityState snapshot,
            DateTimeOffset receivedLocal,
            int timeScale,
            long now,
            long horizonEnd,
            List<PlannedEvent> events)
        {
            ActiveResearch? active = snapshot.ActiveResearch;
            if (active == null || !active.EndsAt.HasValue || active.EndsAt.Value <= now || active.EndsAt.Value > horizonEnd)
            {
                return;
            }

            string name = Loc.ResearchName(content, active.Id);

            DateTimeOffset fireAt = ToLocalWallTime(receivedLocal, now, active.EndsAt.Value, timeScale);
            string body = Loc.Format("notify.body.research", name);
            events.Add(new PlannedEvent(
                NotificationKind.ResearchDone,
                active.EndsAt.Value,
                fireAt,
                NotificationTarget.Research,
                0,
                name,
                body));
        }

        /// <summary>Collects construction and upgrade completion events for buildings with active timers within the horizon.</summary>
        private static void CollectBuildingEvents(
            GameContent content,
            CityState snapshot,
            DateTimeOffset receivedLocal,
            int timeScale,
            long now,
            long horizonEnd,
            List<PlannedEvent> events)
        {
            for (int i = 0; i < snapshot.Buildings.Count; i++)
            {
                Building b = snapshot.Buildings[i];
                if ((b.Phase != BuildingPhase.Constructing && b.Phase != BuildingPhase.Upgrading)
                    || !b.PhaseEndsAt.HasValue
                    || b.PhaseEndsAt.Value <= now
                    || b.PhaseEndsAt.Value > horizonEnd)
                {
                    continue;
                }

                string name = Loc.BuildingName(content, b.TypeId);

                DateTimeOffset fireAt = ToLocalWallTime(receivedLocal, now, b.PhaseEndsAt.Value, timeScale);
                string body = b.Phase == BuildingPhase.Upgrading
                    ? Loc.Format("notify.body.upgrade", name, b.TargetLevel)
                    : Loc.Format("notify.body.construction", name);

                events.Add(new PlannedEvent(
                    NotificationKind.ConstructionDone,
                    b.PhaseEndsAt.Value,
                    fireAt,
                    NotificationTarget.Building,
                    b.Id,
                    name,
                    body));
            }
        }

        /// <summary>Collects the next caravan arrival event when the order board is open and within the horizon.</summary>
        private static void CollectCaravanEvent(
            CityState snapshot,
            long? nextCaravanAtOverride,
            DateTimeOffset receivedLocal,
            int timeScale,
            long now,
            long horizonEnd,
            List<PlannedEvent> events)
        {
            long? nextCaravanAt = nextCaravanAtOverride ?? (snapshot.Orders.IsOpen ? snapshot.Orders.NextCaravanAt : null);
            if (!nextCaravanAt.HasValue || nextCaravanAt.Value <= now || nextCaravanAt.Value > horizonEnd)
            {
                return;
            }

            DateTimeOffset fireAt = ToLocalWallTime(receivedLocal, now, nextCaravanAt.Value, timeScale);
            events.Add(new PlannedEvent(
                NotificationKind.CaravanArrived,
                nextCaravanAt.Value,
                fireAt,
                NotificationTarget.Orders,
                0,
                string.Empty,
                Loc.Get("notify.body.caravan")));
        }

        /// <summary>
        /// Runs one forward simulation on a copy of <paramref name="snapshot"/> with <c>absentFrom = now</c> to predict
        /// couriers resting and the earliest store filling for the first time.
        /// </summary>
        private static void CollectSimulatedEvents(
            GameContent content,
            CityState snapshot,
            DateTimeOffset receivedLocal,
            int timeScale,
            long now,
            NotificationConfig config,
            List<PlannedEvent> events)
        {
            bool hasActiveCourier = false;
            for (int i = 0; i < snapshot.Couriers.Count; i++)
            {
                Courier c = snapshot.Couriers[i];
                if (c.Stamina > 0 && c.State != CourierState.Resting)
                {
                    hasActiveCourier = true;
                    break;
                }
            }

            var candidateStores = new HashSet<int>();
            for (int i = 0; i < snapshot.Buildings.Count; i++)
            {
                Building b = snapshot.Buildings[i];
                if (HasStorage(content, b) && StoreDisplay.FullestPermille(snapshot, content, b, out _) < 1000)
                {
                    candidateStores.Add(b.Id);
                }
            }

            if (!hasActiveCourier && candidateStores.Count == 0)
            {
                return;
            }

            CityState copy = CloneCity(snapshot);
            SettlementReport report = Simulator.Advance(copy, content, config.LookaheadSeconds, absentFrom: now);

            if (hasActiveCourier && report.TiredCouriers.Count > 0)
            {
                long lastTiredAt = 0;
                for (int i = 0; i < report.TiredCouriers.Count; i++)
                {
                    if (report.TiredCouriers[i].At > lastTiredAt)
                    {
                        lastTiredAt = report.TiredCouriers[i].At;
                    }
                }

                if (lastTiredAt > now)
                {
                    DateTimeOffset fireAt = ToLocalWallTime(receivedLocal, now, lastTiredAt, timeScale);
                    events.Add(new PlannedEvent(
                        NotificationKind.CouriersResting,
                        lastTiredAt,
                        fireAt,
                        NotificationTarget.Couriers,
                        0,
                        string.Empty,
                        Loc.Get("notify.body.couriers")));
                }
            }

            if (candidateStores.Count > 0 && TryFindAnyFullStore(copy, content, candidateStores, out _, out _))
            {
                long lo = 0;
                long hi = config.LookaheadSeconds;
                while (hi - lo > config.StoreFullPrecisionSeconds)
                {
                    long mid = lo + (hi - lo) / 2;
                    CityState probe = CloneCity(snapshot);
                    Simulator.Advance(probe, content, mid, absentFrom: now);
                    if (TryFindAnyFullStore(probe, content, candidateStores, out _, out _))
                    {
                        hi = mid;
                    }
                    else
                    {
                        lo = mid;
                    }
                }

                CityState atHi = CloneCity(snapshot);
                Simulator.Advance(atHi, content, hi, absentFrom: now);
                if (TryFindAnyFullStore(atHi, content, candidateStores, out Building? fullBuilding, out ItemId fullItem))
                {
                    long atSecond = checked(now + hi);
                    string bName = Loc.BuildingName(content, fullBuilding!.TypeId);
                    string itemName = Loc.ItemName(content, fullItem);

                    DateTimeOffset fireAt = ToLocalWallTime(receivedLocal, now, atSecond, timeScale);
                    string body = Loc.Format("notify.body.storage", bName, itemName);
                    events.Add(new PlannedEvent(
                        NotificationKind.StoreFull,
                        atSecond,
                        fireAt,
                        NotificationTarget.Building,
                        fullBuilding.Id,
                        bName,
                        body));
                }
            }
        }

        /// <summary>Returns whether <paramref name="building"/> has any storage slots defined in content.</summary>
        private static bool HasStorage(GameContent content, Building building)
        {
            return content.TryGetBuilding(building.TypeId, out BuildingDefinition? def)
                && building.Level <= def.MaxLevel
                && def.GetLevel(building.Level).Storage.Count > 0;
        }

        /// <summary>Finds the first building in <paramref name="candidateIds"/> whose store has reached 1000 permille.</summary>
        private static bool TryFindAnyFullStore(
            CityState city,
            GameContent content,
            HashSet<int> candidateIds,
            out Building? fullBuilding,
            out ItemId fullItem)
        {
            for (int i = 0; i < city.Buildings.Count; i++)
            {
                Building b = city.Buildings[i];
                if (!candidateIds.Contains(b.Id))
                {
                    continue;
                }

                if (StoreDisplay.FullestPermille(city, content, b, out ItemId item) >= 1000)
                {
                    fullBuilding = b;
                    fullItem = item;
                    return true;
                }
            }

            fullBuilding = null;
            fullItem = default;
            return false;
        }

        /// <summary>Converts a future city-clock second to a local wall-clock timestamp using integer ceiling seconds over <paramref name="timeScale"/>.</summary>
        private static DateTimeOffset ToLocalWallTime(DateTimeOffset receivedLocal, long snapshotClock, long eventClock, int timeScale)
        {
            long deltaCitySeconds = Math.Max(0, eventClock - snapshotClock);
            long realSeconds = (deltaCitySeconds + timeScale - 1) / timeScale;
            return receivedLocal.AddSeconds(realSeconds);
        }

        /// <summary>
        /// If <paramref name="fireAtLocal"/> falls inside quiet hours, defers it to the next quiet-hours end boundary
        /// (on the same or next calendar day). Returns <paramref name="fireAtLocal"/> unchanged when quiet hours are disabled or empty.
        /// </summary>
        private static DateTimeOffset ApplyQuietHours(DateTimeOffset fireAtLocal, NotificationPreferences preferences)
        {
            if (!preferences.QuietHoursEnabled || preferences.QuietStartHour == preferences.QuietEndHour)
            {
                return fireAtLocal;
            }

            int start = preferences.QuietStartHour;
            int end = preferences.QuietEndHour;
            int hour = fireAtLocal.Hour;

            if (start > end)
            {
                // Wraps midnight (e.g. 22:00..08:00).
                if (hour >= start)
                {
                    DateTime nextDay = fireAtLocal.Date.AddDays(1);
                    return new DateTimeOffset(nextDay.Year, nextDay.Month, nextDay.Day, end, 0, 0, fireAtLocal.Offset);
                }

                if (hour < end)
                {
                    DateTime sameDay = fireAtLocal.Date;
                    return new DateTimeOffset(sameDay.Year, sameDay.Month, sameDay.Day, end, 0, 0, fireAtLocal.Offset);
                }
            }
            else
            {
                // Same-day window (e.g. 13:00..15:00).
                if (hour >= start && hour < end)
                {
                    DateTime sameDay = fireAtLocal.Date;
                    return new DateTimeOffset(sameDay.Year, sameDay.Month, sameDay.Day, end, 0, 0, fireAtLocal.Offset);
                }
            }

            return fireAtLocal;
        }

        /// <summary>Builds a single or merged <see cref="PlannedNotification"/> from one or more events.</summary>
        private static PlannedNotification BuildNotification(
            List<PlannedEvent> groupEvents,
            long cityClockSecond,
            DateTimeOffset fireAtLocal)
        {
            PlannedEvent primary = groupEvents[0];
            string id = string.Format(
                CultureInfo.InvariantCulture,
                "cb_{0}_{1}_{2}",
                (int)primary.Kind,
                cityClockSecond,
                primary.TargetBuildingId);

            if (groupEvents.Count == 1)
            {
                return new PlannedNotification(
                    id,
                    primary.Kind,
                    groupEvents,
                    cityClockSecond,
                    fireAtLocal,
                    primary.Target,
                    primary.TargetBuildingId,
                    TitleForKind(primary.Kind),
                    primary.Message);
            }

            string mergedBody = Loc.Format("notify.body.merged", primary.Message, groupEvents.Count - 1);
            return new PlannedNotification(
                id,
                primary.Kind,
                groupEvents,
                cityClockSecond,
                fireAtLocal,
                primary.Target,
                primary.TargetBuildingId,
                Loc.Get("notify.title.town"),
                mergedBody);
        }

        /// <summary>Returns the localized notification title for <paramref name="kind"/>.</summary>
        private static string TitleForKind(NotificationKind kind)
        {
            switch (kind)
            {
                case NotificationKind.ResearchDone:
                    return Loc.Get("notify.title.research");
                case NotificationKind.ConstructionDone:
                    return Loc.Get("notify.title.construction");
                case NotificationKind.CouriersResting:
                    return Loc.Get("notify.title.couriers");
                case NotificationKind.CaravanArrived:
                    return Loc.Get("notify.title.caravan");
                case NotificationKind.StoreFull:
                    return Loc.Get("notify.title.storage");
                default:
                    return Loc.Get("notify.title.town");
            }
        }

        /// <summary>Deterministic sort order for raw predicted events.</summary>
        private static int CompareEvents(PlannedEvent a, PlannedEvent b)
        {
            int cmp = a.CityClockSecond.CompareTo(b.CityClockSecond);
            if (cmp != 0)
            {
                return cmp;
            }

            cmp = a.Kind.CompareTo(b.Kind);
            if (cmp != 0)
            {
                return cmp;
            }

            return a.TargetBuildingId.CompareTo(b.TargetBuildingId);
        }

        /// <summary>Creates an isolated deep copy of <paramref name="city"/> so simulation never mutates the caller's snapshot.</summary>
        private static CityState CloneCity(CityState city)
        {
            return new CitySnapshot(1, "planner", city).CopyCity();
        }
    }
}
