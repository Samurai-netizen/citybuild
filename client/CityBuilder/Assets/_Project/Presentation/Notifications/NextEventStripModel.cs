#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Formats the HUD "next" strip from <see cref="NotificationScheduleState.Events"/> and the displayed city clock (M1-11 part C).
    /// Pure C#; returns an empty string when no upcoming event remains.
    /// </summary>
    public static class NextEventStripModel
    {
        /// <summary>
        /// Selects the earliest upcoming event in <paramref name="events"/> strictly after <paramref name="currentCityClock"/>
        /// and formats it using <c>hud.next.label</c> and <see cref="DurationText.Format"/>. Returns empty when none remains.
        /// </summary>
        /// <param name="events">Planned events from <see cref="NotificationScheduleState.Events"/>.</param>
        /// <param name="currentCityClock">Current displayed city clock second.</param>
        public static string Format(IReadOnlyList<PlannedEvent>? events, long currentCityClock)
        {
            if (events == null || events.Count == 0)
            {
                return string.Empty;
            }

            PlannedEvent? earliest = null;
            for (int i = 0; i < events.Count; i++)
            {
                PlannedEvent candidate = events[i];
                if (candidate.CityClockSecond <= currentCityClock)
                {
                    continue;
                }

                if (earliest == null || candidate.CityClockSecond < earliest.CityClockSecond)
                {
                    earliest = candidate;
                }
            }

            if (earliest == null)
            {
                return string.Empty;
            }

            long secondsLeft = earliest.CityClockSecond - currentCityClock;
            return Loc.Format("hud.next.label", earliest.Message, DurationText.Format(secondsLeft));
        }
    }
}
