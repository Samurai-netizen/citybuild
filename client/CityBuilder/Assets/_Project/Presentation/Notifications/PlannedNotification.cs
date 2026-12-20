#nullable enable

using System;
using System.Collections.Generic;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// One scheduled local notification ready to hand to the platform layer (M1-11 part A):
    /// holds one or more merged <see cref="PlannedEvent"/> instances, its fire time, routing target, and localized title/body.
    /// </summary>
    public sealed class PlannedNotification
    {
        /// <summary>Creates a planned notification.</summary>
        /// <param name="id">Deterministic stable identifier for this notification.</param>
        /// <param name="primaryKind">Primary kind of the notification (for channel routing).</param>
        /// <param name="events">One or more events merged into this notification.</param>
        /// <param name="cityClockSecond">City-clock second by which all included events have occurred.</param>
        /// <param name="fireAtLocal">Local wall-clock time to fire the notification (outside quiet hours).</param>
        /// <param name="target">Target screen when tapped.</param>
        /// <param name="targetBuildingId">Target building id when <paramref name="target"/> is <see cref="NotificationTarget.Building"/>; 0 otherwise.</param>
        /// <param name="title">Localized notification title.</param>
        /// <param name="body">Localized notification body.</param>
        public PlannedNotification(
            string id,
            NotificationKind primaryKind,
            IReadOnlyList<PlannedEvent> events,
            long cityClockSecond,
            DateTimeOffset fireAtLocal,
            NotificationTarget target,
            int targetBuildingId,
            string title,
            string body)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            PrimaryKind = primaryKind;
            Events = events ?? throw new ArgumentNullException(nameof(events));
            CityClockSecond = cityClockSecond;
            FireAtLocal = fireAtLocal;
            Target = target;
            TargetBuildingId = targetBuildingId;
            Title = title ?? string.Empty;
            Body = body ?? string.Empty;
        }

        /// <summary>Deterministic identifier for this scheduled notification.</summary>
        public string Id { get; }

        /// <summary>Primary event kind (used to select the Android notification channel).</summary>
        public NotificationKind PrimaryKind { get; }

        /// <summary>All predicted events merged into this notification.</summary>
        public IReadOnlyList<PlannedEvent> Events { get; }

        /// <summary>City-clock second by which every event in <see cref="Events"/> has completed.</summary>
        public long CityClockSecond { get; }

        /// <summary>Local wall-clock time when the notification should fire.</summary>
        public DateTimeOffset FireAtLocal { get; }

        /// <summary>Screen to open when the player taps this notification.</summary>
        public NotificationTarget Target { get; }

        /// <summary>Building id to focus when <see cref="Target"/> is <see cref="NotificationTarget.Building"/>; 0 otherwise.</summary>
        public int TargetBuildingId { get; }

        /// <summary>Localized notification title.</summary>
        public string Title { get; }

        /// <summary>Localized notification body.</summary>
        public string Body { get; }
    }
}
