#nullable enable

using System.Collections.Generic;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Platform boundary for OS local notifications (M1-11 part B): channel registration, permission requests,
    /// scheduling, cancellation, and reading the launch notification intent payload.
    /// </summary>
    public interface ILocalNotificationPlatform
    {
        /// <summary>Initializes the platform notification center and registers notification channels.</summary>
        void Initialize();

        /// <summary>Requests OS permission to post notifications (Android 13+ <c>POST_NOTIFICATIONS</c>).</summary>
        void RequestPermission();

        /// <summary>Schedules <paramref name="notifications"/> with the OS notification center.</summary>
        /// <param name="notifications">Planned notifications to schedule.</param>
        void Schedule(IReadOnlyList<PlannedNotification> notifications);

        /// <summary>Cancels all scheduled and displayed notifications for this app.</summary>
        void ClearAll();

        /// <summary>
        /// Returns the intent payload string of the notification that launched or resumed the app, consuming it so
        /// subsequent calls return null until a new notification is tapped.
        /// </summary>
        string? ConsumeLastLaunchPayload();
    }
}
