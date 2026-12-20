#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Core;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Android local notification adapter backed by <c>com.unity.mobile.notifications</c> (M1-11 part B).
    /// Registers notification channels, requests Android 13+ <c>POST_NOTIFICATIONS</c> permission, schedules and
    /// cancels notifications, and extracts tapped notification intent payloads once. On non-Android platforms or in
    /// the Editor, all methods are safe no-ops.
    /// </summary>
    public sealed class AndroidLocalNotificationPlatform : ILocalNotificationPlatform
    {
        /// <summary>Channel id for research and construction completion notices.</summary>
        public const string ProgressChannelId = "citybuilder_progress";

        /// <summary>Channel id for caravan arrival and merchant order notices.</summary>
        public const string OrdersChannelId = "citybuilder_orders";

        /// <summary>Channel id for courier rest and store capacity notices.</summary>
        public const string LogisticsChannelId = "citybuilder_logistics";

        /// <summary>Small icon identifier configured in Unity Mobile Notifications Android settings (falls back to app icon).</summary>
        private const string SmallIconId = "icon_0";

        /// <summary>Whether <see cref="Initialize"/> has registered Android notification channels.</summary>
        private bool _initialized;

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Last consumed Android notification intent id so the same tap is never routed twice.</summary>
        private int? _lastHandledIntentId;
#endif

        /// <summary>Maps a <see cref="NotificationKind"/> to its Android notification channel id.</summary>
        /// <param name="kind">Primary kind of the planned notification.</param>
        public static string ChannelFor(NotificationKind kind)
        {
            return kind switch
            {
                NotificationKind.CaravanArrived => OrdersChannelId,
                NotificationKind.CouriersResting => LogisticsChannelId,
                NotificationKind.StoreFull => LogisticsChannelId,
                _ => ProgressChannelId,
            };
        }

        /// <inheritdoc/>
        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidNotificationCenter.Initialize();
                RegisterChannel(ProgressChannelId, "Town progress", "Research and construction completions.");
                RegisterChannel(OrdersChannelId, "Caravans and orders", "Arriving caravans and trade orders.");
                RegisterChannel(LogisticsChannelId, "Couriers and stores", "Resting couriers and full stores.");
            }
            catch (Exception exception)
            {
                ClientLog.Warning("AndroidLocalNotificationPlatform: Initialize failed: " + exception.Message);
            }
#endif
        }

        /// <inheritdoc/>
        public void RequestPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                Initialize();
                _ = new PermissionRequest();
            }
            catch (Exception exception)
            {
                ClientLog.Warning("AndroidLocalNotificationPlatform: RequestPermission failed: " + exception.Message);
            }
#endif
        }

        /// <inheritdoc/>
        public void Schedule(IReadOnlyList<PlannedNotification> notifications)
        {
            if (notifications == null || notifications.Count == 0)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                Initialize();
                DateTime nowLocal = DateTime.Now;
                for (int i = 0; i < notifications.Count; i++)
                {
                    PlannedNotification item = notifications[i];
                    DateTime fireTime = item.FireAtLocal.LocalDateTime;
                    if (fireTime <= nowLocal)
                    {
                        continue;
                    }

                    int? buildingId = item.TargetBuildingId > 0 ? item.TargetBuildingId : (int?)null;
                    var androidNotification = new AndroidNotification
                    {
                        Title = item.Title,
                        Text = item.Body,
                        FireTime = fireTime,
                        SmallIcon = SmallIconId,
                        IntentData = NotificationPayload.Encode(item.Target, buildingId),
                    };
                    AndroidNotificationCenter.SendNotification(androidNotification, ChannelFor(item.PrimaryKind));
                }
            }
            catch (Exception exception)
            {
                ClientLog.Warning("AndroidLocalNotificationPlatform: Schedule failed: " + exception.Message);
            }
#endif
        }

        /// <inheritdoc/>
        public void ClearAll()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidNotificationCenter.CancelAllNotifications();
            }
            catch (Exception exception)
            {
                ClientLog.Warning("AndroidLocalNotificationPlatform: ClearAll failed: " + exception.Message);
            }
#endif
        }

        /// <inheritdoc/>
        public string? ConsumeLastLaunchPayload()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidNotificationIntentData? intent = AndroidNotificationCenter.GetLastNotificationIntent();
                if (intent == null || _lastHandledIntentId == intent.Id)
                {
                    return null;
                }

                _lastHandledIntentId = intent.Id;
                return intent.Notification.IntentData;
            }
            catch (Exception exception)
            {
                ClientLog.Warning("AndroidLocalNotificationPlatform: ConsumeLastLaunchPayload failed: " + exception.Message);
                return null;
            }
#else
            return null;
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>Registers one Android notification channel with default importance.</summary>
        private static void RegisterChannel(string id, string name, string description)
        {
            var channel = new AndroidNotificationChannel
            {
                Id = id,
                Name = name,
                Description = description,
                Importance = Importance.Default,
            };
            AndroidNotificationCenter.RegisterNotificationChannel(channel);
        }
#endif
    }
}
