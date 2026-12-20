#nullable enable

using System;
using System.Globalization;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Encodes and decodes notification tap intent payloads (<see cref="NotificationTarget"/> plus optional building id)
    /// into compact strings carried by OS local notification intent extras.
    /// </summary>
    public static class NotificationPayload
    {
        /// <summary>Payload token for the Research screen.</summary>
        private const string ResearchToken = "research";

        /// <summary>Payload token for a building inspector.</summary>
        private const string BuildingToken = "building";

        /// <summary>Payload token for the courier station inspector.</summary>
        private const string CouriersToken = "couriers";

        /// <summary>Payload token for the Orders screen.</summary>
        private const string OrdersToken = "orders";

        /// <summary>Encodes <paramref name="target"/> and optional <paramref name="buildingId"/> into an intent payload string.</summary>
        /// <param name="target">Screen to open when tapped.</param>
        /// <param name="buildingId">Optional building id for building or courier-station targets.</param>
        public static string Encode(NotificationTarget target, int? buildingId = null)
        {
            string? token = target switch
            {
                NotificationTarget.Research => ResearchToken,
                NotificationTarget.Building => BuildingToken,
                NotificationTarget.Couriers => CouriersToken,
                NotificationTarget.Orders => OrdersToken,
                _ => null,
            };

            if (token == null)
            {
                return string.Empty;
            }

            if (buildingId.HasValue && buildingId.Value > 0)
            {
                return token + ":" + buildingId.Value.ToString(CultureInfo.InvariantCulture);
            }

            return token;
        }

        /// <summary>Attempts to decode <paramref name="payload"/> into a target screen and optional building id.</summary>
        /// <param name="payload">Raw intent payload string from the OS notification.</param>
        /// <param name="target">Decoded target screen, or <see cref="NotificationTarget.None"/> on failure.</param>
        /// <param name="buildingId">Decoded building id if present, or null.</param>
        public static bool TryDecode(string? payload, out NotificationTarget target, out int? buildingId)
        {
            target = NotificationTarget.None;
            buildingId = null;
            if (string.IsNullOrWhiteSpace(payload))
            {
                return false;
            }

            string trimmed = payload!.Trim();
            int separator = trimmed.IndexOf(':');
            string kindPart = separator >= 0 ? trimmed.Substring(0, separator) : trimmed;
            string? idPart = separator >= 0 ? trimmed.Substring(separator + 1) : null;

            target = kindPart switch
            {
                ResearchToken => NotificationTarget.Research,
                BuildingToken => NotificationTarget.Building,
                CouriersToken => NotificationTarget.Couriers,
                OrdersToken => NotificationTarget.Orders,
                _ => NotificationTarget.None,
            };

            if (target == NotificationTarget.None)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(idPart))
            {
                if (!int.TryParse(idPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed) || parsed <= 0)
                {
                    target = NotificationTarget.None;
                    return false;
                }

                buildingId = parsed;
            }

            return true;
        }
    }
}
