#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Tunable scheduling parameters for <see cref="NotificationPlanner"/> (M1-11 part A):
    /// merge window, daily cap, lookahead horizon, and store-full search precision.
    /// </summary>
    public sealed class NotificationConfig
    {
        /// <summary>Default scheduling configuration: 5 min merge window, 6 per day, 24 h lookahead, 30 s store-full precision.</summary>
        public static NotificationConfig Default { get; } = new NotificationConfig();

        /// <summary>Creates a notification configuration with validated bounds.</summary>
        /// <param name="mergeWindowSeconds">Real-time seconds within which nearby events merge into one notification (at least 0).</param>
        /// <param name="maxPerDay">Maximum notifications scheduled per local calendar day (at least 1).</param>
        /// <param name="lookaheadSeconds">City-clock horizon in seconds to scan for future events (at least 60).</param>
        /// <param name="storeFullPrecisionSeconds">Upper bound on binary-search step precision for store-full detection (at least 1).</param>
        public NotificationConfig(
            int mergeWindowSeconds = 300,
            int maxPerDay = 6,
            long lookaheadSeconds = 86400,
            long storeFullPrecisionSeconds = 30)
        {
            if (mergeWindowSeconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(mergeWindowSeconds), "Merge window must not be negative.");
            }

            if (maxPerDay < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPerDay), "Daily cap must be at least 1.");
            }

            if (lookaheadSeconds < 60)
            {
                throw new ArgumentOutOfRangeException(nameof(lookaheadSeconds), "Lookahead horizon must be at least 60 seconds.");
            }

            if (storeFullPrecisionSeconds < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(storeFullPrecisionSeconds), "Store-full precision must be at least 1 second.");
            }

            MergeWindowSeconds = mergeWindowSeconds;
            MaxPerDay = maxPerDay;
            LookaheadSeconds = lookaheadSeconds;
            StoreFullPrecisionSeconds = storeFullPrecisionSeconds;
        }

        /// <summary>Real-time seconds within which consecutive events merge into one notification.</summary>
        public int MergeWindowSeconds { get; }

        /// <summary>Maximum number of notifications scheduled per local calendar day.</summary>
        public int MaxPerDay { get; }

        /// <summary>Maximum city-clock lookahead horizon in seconds.</summary>
        public long LookaheadSeconds { get; }

        /// <summary>Binary-search precision in city-clock seconds for predicting when a store first fills.</summary>
        public long StoreFullPrecisionSeconds { get; }
    }
}
