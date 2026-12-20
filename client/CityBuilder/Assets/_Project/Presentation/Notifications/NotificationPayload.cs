#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Encodes and decodes notification tap intent payloads (<see cref="NotificationTarget"/> plus optional building id)
    /// into compact strings carried by OS local notification intent extras.
    /// </summary>
    public static class NotificationPayload
    {
        /// <summary>Encodes <paramref name="target"/> and optional <paramref name="buildingId"/> into an intent payload string.</summary>
        /// <param name="target">Screen to open when tapped.</param>
        /// <param name="buildingId">Optional building id for building or courier-station targets.</param>
        public static string Encode(NotificationTarget target, int? buildingId = null)
        {
            throw new NotImplementedException();
        }

        /// <summary>Attempts to decode <paramref name="payload"/> into a target screen and optional building id.</summary>
        /// <param name="payload">Raw intent payload string from the OS notification.</param>
        /// <param name="target">Decoded target screen, or <see cref="NotificationTarget.None"/> on failure.</param>
        /// <param name="buildingId">Decoded building id if present, or null.</param>
        public static bool TryDecode(string? payload, out NotificationTarget target, out int? buildingId)
        {
            throw new NotImplementedException();
        }
    }
}
