#nullable enable

using System;
using CityBuilder.Client.Presentation.Settings;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Gates haptic pulses behind <see cref="SettingsModel.HapticsEnabled"/> and a minimum cooldown interval (M1-08 part B).
    /// </summary>
    public sealed class HapticsController
    {
        /// <summary>Creates a haptics controller.</summary>
        /// <param name="settings">Player settings storing the haptics toggle.</param>
        /// <param name="platform">Platform vibration sink.</param>
        /// <param name="config">Configuration providing cooldown timing.</param>
        /// <param name="clock">Optional monotonic clock returning seconds.</param>
        public HapticsController(
            SettingsModel settings,
            IHapticsPlatform platform,
            MomentConfig config,
            Func<double>? clock = null)
        {
            _ = settings ?? throw new ArgumentNullException(nameof(settings));
            _ = platform ?? throw new ArgumentNullException(nameof(platform));
            _ = config ?? throw new ArgumentNullException(nameof(config));
            _ = clock;
        }

        /// <summary>Attempts to trigger a haptic pulse; returns true when dispatched to the platform.</summary>
        /// <param name="strength">Requested pulse strength.</param>
        public bool Trigger(HapticStrength strength)
        {
            // Stub for Red phase; implemented in Step 2.
            _ = strength;
            return false;
        }
    }
}
