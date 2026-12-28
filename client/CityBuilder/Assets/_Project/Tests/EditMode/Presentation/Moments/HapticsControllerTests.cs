#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Presentation.Moments;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Client.Tests.EditMode.Presentation.Settings;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Moments
{
    /// <summary>
    /// EditMode tests for <see cref="HapticsController"/> (M1-08 part B): respects <see cref="SettingsModel.HapticsEnabled"/>,
    /// enforces cooldown, and persists across restarts.
    /// </summary>
    public sealed class HapticsControllerTests
    {
        /// <summary>Triggers haptic pulses when enabled, suppresses them when disabled, and enforces cooldown.</summary>
        [Test]
        public void Trigger_RespectsSettingsToggleAndCooldown()
        {
            var store = new InMemorySettingsStore();
            var settings = new SettingsModel(store);
            var platform = new RecordingHapticsPlatform();
            double now = 1.0;
            var config = MomentConfig.Default;
            var controller = new HapticsController(settings, platform, config, () => now);

            Assert.That(controller.Trigger(HapticStrength.Light), Is.False, "A fresh installation suppresses vibration");
            Assert.That(platform.Calls, Is.Empty);

            settings.SetHapticsEnabled(true);
            Assert.That(controller.Trigger(HapticStrength.Light), Is.True);
            Assert.That(platform.Calls, Is.EqualTo(new[] { HapticStrength.Light }));

            now += config.HapticCooldownSeconds * 0.5;
            Assert.That(controller.Trigger(HapticStrength.Medium), Is.False, "Calls inside cooldown must be suppressed");

            now += config.HapticCooldownSeconds;
            Assert.That(controller.Trigger(HapticStrength.Celebration), Is.True);
            Assert.That(platform.Calls.Count, Is.EqualTo(2));

            settings.SetHapticsEnabled(false);
            now += 1.0;
            Assert.That(controller.Trigger(HapticStrength.Celebration), Is.False, "Muted haptics must stay silent");
            Assert.That(platform.Calls.Count, Is.EqualTo(2));

            var restarted = new SettingsModel(store);
            Assert.That(restarted.HapticsEnabled, Is.False);
        }

        /// <summary>Test double recording dispatched haptic strengths.</summary>
        private sealed class RecordingHapticsPlatform : IHapticsPlatform
        {
            /// <summary>Recorded pulse strengths in dispatch order.</summary>
            public List<HapticStrength> Calls { get; } = new List<HapticStrength>();

            /// <inheritdoc />
            public void Vibrate(HapticStrength strength)
            {
                Calls.Add(strength);
            }
        }
    }
}
