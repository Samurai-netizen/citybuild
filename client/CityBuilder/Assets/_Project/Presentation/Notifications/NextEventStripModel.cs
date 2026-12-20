#nullable enable

using System;
using System.Collections.Generic;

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
        /// and formats it using <c>hud.next.label</c> and <c>DurationText.Format</c>. Returns empty when none remains.
        /// </summary>
        /// <param name="events">Planned events from <see cref="NotificationScheduleState.Events"/>.</param>
        /// <param name="currentCityClock">Current displayed city clock second.</param>
        public static string Format(IReadOnlyList<PlannedEvent>? events, long currentCityClock)
        {
            throw new NotImplementedException();
        }
    }
}
