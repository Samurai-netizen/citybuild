#nullable enable

using System;
using CityBuilder.Client.Presentation.Settings;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Immutable player notification preferences read by <see cref="NotificationPlanner"/> (M1-11 part A):
    /// per-kind toggles and local quiet hours.
    /// </summary>
    public sealed class NotificationPreferences
    {
        /// <summary>Default preferences: all kinds enabled, quiet hours 22:00–08:00 enabled.</summary>
        public static NotificationPreferences Default { get; } = new NotificationPreferences();

        /// <summary>Creates notification preferences with explicit toggles and quiet hours.</summary>
        /// <param name="researchEnabled">Whether research-complete notifications are enabled.</param>
        /// <param name="constructionEnabled">Whether construction/upgrade-complete notifications are enabled.</param>
        /// <param name="ordersEnabled">Whether merchant-order and caravan notifications are enabled.</param>
        /// <param name="couriersEnabled">Whether couriers-resting notifications are enabled.</param>
        /// <param name="storageEnabled">Whether store-full notifications are enabled.</param>
        /// <param name="quietHoursEnabled">Whether quiet hours suppression/deferral is enabled.</param>
        /// <param name="quietStartHour">Local hour (0–23) when quiet hours begin.</param>
        /// <param name="quietEndHour">Local hour (0–23) when quiet hours end.</param>
        public NotificationPreferences(
            bool researchEnabled = true,
            bool constructionEnabled = true,
            bool ordersEnabled = true,
            bool couriersEnabled = true,
            bool storageEnabled = true,
            bool quietHoursEnabled = true,
            int quietStartHour = 22,
            int quietEndHour = 8)
        {
            if (quietStartHour < 0 || quietStartHour > 23)
            {
                throw new ArgumentOutOfRangeException(nameof(quietStartHour), "Quiet start hour must be in 0..23.");
            }

            if (quietEndHour < 0 || quietEndHour > 23)
            {
                throw new ArgumentOutOfRangeException(nameof(quietEndHour), "Quiet end hour must be in 0..23.");
            }

            ResearchEnabled = researchEnabled;
            ConstructionEnabled = constructionEnabled;
            OrdersEnabled = ordersEnabled;
            CouriersEnabled = couriersEnabled;
            StorageEnabled = storageEnabled;
            QuietHoursEnabled = quietHoursEnabled;
            QuietStartHour = quietStartHour;
            QuietEndHour = quietEndHour;
        }

        /// <summary>Whether research-complete notifications are enabled.</summary>
        public bool ResearchEnabled { get; }

        /// <summary>Whether construction/upgrade-complete notifications are enabled.</summary>
        public bool ConstructionEnabled { get; }

        /// <summary>Whether merchant-order and caravan notifications are enabled.</summary>
        public bool OrdersEnabled { get; }

        /// <summary>Whether couriers-resting notifications are enabled.</summary>
        public bool CouriersEnabled { get; }

        /// <summary>Whether store-full notifications are enabled.</summary>
        public bool StorageEnabled { get; }

        /// <summary>Whether quiet hours are active.</summary>
        public bool QuietHoursEnabled { get; }

        /// <summary>Local hour (0–23) when quiet hours start.</summary>
        public int QuietStartHour { get; }

        /// <summary>Local hour (0–23) when quiet hours end.</summary>
        public int QuietEndHour { get; }

        /// <summary>Returns whether <paramref name="kind"/> is enabled by these preferences.</summary>
        /// <param name="kind">Notification kind to check.</param>
        public bool IsEnabled(NotificationKind kind)
        {
            switch (kind)
            {
                case NotificationKind.ResearchDone:
                    return ResearchEnabled;
                case NotificationKind.ConstructionDone:
                    return ConstructionEnabled;
                case NotificationKind.CaravanArrived:
                    return OrdersEnabled;
                case NotificationKind.CouriersResting:
                    return CouriersEnabled;
                case NotificationKind.StoreFull:
                    return StorageEnabled;
                default:
                    return false;
            }
        }

        /// <summary>Builds preferences from <paramref name="settings"/>.</summary>
        /// <param name="settings">Live settings view-model.</param>
        public static NotificationPreferences FromSettings(SettingsModel settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            return new NotificationPreferences(
                researchEnabled: settings.NotifyResearch,
                constructionEnabled: settings.NotifyConstruction,
                ordersEnabled: settings.NotifyOrders,
                couriersEnabled: settings.NotifyCouriers,
                storageEnabled: settings.NotifyStorage,
                quietHoursEnabled: settings.QuietHoursEnabled,
                quietStartHour: settings.QuietStartHour,
                quietEndHour: settings.QuietEndHour);
        }
    }
}
