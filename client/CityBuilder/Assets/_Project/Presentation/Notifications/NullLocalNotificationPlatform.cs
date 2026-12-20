#nullable enable

using System.Collections.Generic;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// No-op implementation of <see cref="ILocalNotificationPlatform"/> used in the Unity Editor, non-mobile builds,
    /// and automated tests (M1-11 part B).
    /// </summary>
    public sealed class NullLocalNotificationPlatform : ILocalNotificationPlatform
    {
        /// <summary>Shared singleton instance.</summary>
        public static NullLocalNotificationPlatform Instance { get; } = new NullLocalNotificationPlatform();

        /// <inheritdoc/>
        public void Initialize()
        {
        }

        /// <inheritdoc/>
        public void RequestPermission()
        {
        }

        /// <inheritdoc/>
        public void Schedule(IReadOnlyList<PlannedNotification> notifications)
        {
        }

        /// <inheritdoc/>
        public void ClearAll()
        {
        }

        /// <inheritdoc/>
        public string? ConsumeLastLaunchPayload()
        {
            return null;
        }
    }
}
