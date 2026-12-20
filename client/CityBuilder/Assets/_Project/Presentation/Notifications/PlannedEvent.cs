#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// One predicted city event worth telling the player about, before merging or quiet-hours filtering (M1-11 part A).
    /// Shared by both the notification scheduler and the HUD "next" strip (part C).
    /// </summary>
    public sealed class PlannedEvent
    {
        /// <summary>Creates a planned event.</summary>
        /// <param name="kind">Event kind.</param>
        /// <param name="cityClockSecond">City-clock second when the event completes.</param>
        /// <param name="fireAtLocal">Predicted local wall-clock time for the event.</param>
        /// <param name="target">Screen target when tapped.</param>
        /// <param name="targetBuildingId">Target building id when <paramref name="target"/> is <see cref="NotificationTarget.Building"/>; 0 otherwise.</param>
        /// <param name="subjectName">Localized name of the research, building, or item; empty when not applicable.</param>
        /// <param name="message">Localized human-readable message describing the event.</param>
        public PlannedEvent(
            NotificationKind kind,
            long cityClockSecond,
            DateTimeOffset fireAtLocal,
            NotificationTarget target,
            int targetBuildingId,
            string subjectName,
            string message)
        {
            Kind = kind;
            CityClockSecond = cityClockSecond;
            FireAtLocal = fireAtLocal;
            Target = target;
            TargetBuildingId = targetBuildingId;
            SubjectName = subjectName ?? string.Empty;
            Message = message ?? string.Empty;
        }

        /// <summary>Kind of predicted event.</summary>
        public NotificationKind Kind { get; }

        /// <summary>Predicted city-clock second when this event happens.</summary>
        public long CityClockSecond { get; }

        /// <summary>Predicted local wall-clock time when this event happens.</summary>
        public DateTimeOffset FireAtLocal { get; }

        /// <summary>Target screen to open when the player taps the notification.</summary>
        public NotificationTarget Target { get; }

        /// <summary>Target building id when <see cref="Target"/> is <see cref="NotificationTarget.Building"/>; 0 otherwise.</summary>
        public int TargetBuildingId { get; }

        /// <summary>Localized subject name (building, research, or item), or empty.</summary>
        public string SubjectName { get; }

        /// <summary>Localized message for this event.</summary>
        public string Message { get; }
    }
}
