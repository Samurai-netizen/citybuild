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
        /// <summary>Player settings storing the haptics toggle.</summary>
        private readonly SettingsModel _settings;

        /// <summary>Platform vibration sink.</summary>
        private readonly IHapticsPlatform _platform;

        /// <summary>Configuration providing cooldown timing.</summary>
        private readonly MomentConfig _config;

        /// <summary>Monotonic clock returning seconds.</summary>
        private readonly Func<double> _clock;

        /// <summary>Timestamp of the last dispatched pulse.</summary>
        private double _lastPulseTime = double.NegativeInfinity;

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
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _platform = platform ?? throw new ArgumentNullException(nameof(platform));
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _clock = clock ?? (() => 0.0);
        }

        /// <summary>Attempts to trigger a haptic pulse; returns true when dispatched to the platform.</summary>
        /// <param name="strength">Requested pulse strength.</param>
        public bool Trigger(HapticStrength strength)
        {
            if (!_settings.HapticsEnabled)
            {
                return false;
            }

            double now = _clock();
            if (now - _lastPulseTime < _config.HapticCooldownSeconds)
            {
                return false;
            }

            _lastPulseTime = now;
            _platform.Vibrate(strength);
            return true;
        }
    }
}
