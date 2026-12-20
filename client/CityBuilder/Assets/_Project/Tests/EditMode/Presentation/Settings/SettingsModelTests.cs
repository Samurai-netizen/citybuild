#nullable enable

using System;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Settings;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Settings
{
    /// <summary>
    /// Unit tests for <see cref="SettingsModel"/> (M1-07 part C): defaults, persistence across restarts, volume clamping and stepping,
    /// live language switching, notification toggles for M1-11, and player/version/config-link metadata.
    /// </summary>
    public sealed class SettingsModelTests
    {
        /// <summary>A fresh store starts in Russian with sensible volume defaults and all notification toggles enabled.</summary>
        [Test]
        public void Defaults_StartInRussianWithStandardVolumesAndNotificationsEnabled()
        {
            var model = new SettingsModel(new InMemorySettingsStore());

            Assert.That(model.Language, Is.EqualTo(Language.Ru));
            Assert.That(model.MusicPercent, Is.EqualTo(70));
            Assert.That(model.SoundPercent, Is.EqualTo(80));
            Assert.That(model.MusicMuted, Is.False);
            Assert.That(model.SoundMuted, Is.False);
            Assert.That(model.EffectiveMusicVolume, Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(model.EffectiveSoundVolume, Is.EqualTo(0.8f).Within(0.001f));
            Assert.That(model.HapticsEnabled, Is.True);
            Assert.That(model.NotifyOrders, Is.True);
            Assert.That(model.NotifyResearch, Is.True);
            Assert.That(model.NotifyConstruction, Is.True);
            Assert.That(model.TutorialSkipped, Is.False);
            Assert.That(model.NotificationPromptAsked, Is.False);
        }

        /// <summary>Every preference survives a simulated restart when a new <see cref="SettingsModel"/> reads the same store.</summary>
        [Test]
        public void Changes_SurviveRestartWithSameStore()
        {
            Language previous = Loc.CurrentLanguage;
            try
            {
                var store = new InMemorySettingsStore();
                var first = new SettingsModel(store);
                first.SetLanguage(Language.En);
                first.SetMusicVolume(0.3f);
                first.SetSoundVolume(0.5f);
                first.SetMusicMuted(true);
                first.SetSoundMuted(true);
                first.SetHapticsEnabled(false);
                first.SetNotifyOrders(false);
                first.SetNotifyResearch(false);
                first.SetNotifyConstruction(false);
                first.SkipTutorial();
                first.MarkNotificationPromptAsked();

                var restarted = new SettingsModel(store);

                Assert.That(restarted.Language, Is.EqualTo(Language.En));
                Assert.That(restarted.MusicPercent, Is.EqualTo(30));
                Assert.That(restarted.SoundPercent, Is.EqualTo(50));
                Assert.That(restarted.MusicMuted, Is.True);
                Assert.That(restarted.SoundMuted, Is.True);
                Assert.That(restarted.TutorialSkipped, Is.True);
                Assert.That(restarted.NotificationPromptAsked, Is.True);
                Assert.That(restarted.EffectiveMusicVolume, Is.EqualTo(0f));
                Assert.That(restarted.EffectiveSoundVolume, Is.EqualTo(0f));
                Assert.That(restarted.HapticsEnabled, Is.False);
                Assert.That(restarted.NotifyOrders, Is.False);
                Assert.That(restarted.NotifyResearch, Is.False);
                Assert.That(restarted.NotifyConstruction, Is.False);
                Assert.That(store.SaveCount, Is.GreaterThanOrEqualTo(6));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Volumes clamp cleanly to [0, 1] and step without floating-point drift.</summary>
        [Test]
        public void Volumes_ClampToZeroAndOne_AndStepCleanly()
        {
            var model = new SettingsModel(new InMemorySettingsStore());

            model.SetMusicVolume(-0.5f);
            Assert.That(model.MusicPercent, Is.EqualTo(0));
            model.StepMusicVolume(0.1f);
            Assert.That(model.MusicPercent, Is.EqualTo(10));

            model.SetSoundVolume(1.5f);
            Assert.That(model.SoundPercent, Is.EqualTo(100));
            model.StepSoundVolume(-0.1f);
            Assert.That(model.SoundPercent, Is.EqualTo(90));
        }

        /// <summary>Switching language updates <see cref="Loc.CurrentLanguage"/> immediately and raises <see cref="SettingsModel.Changed"/>.</summary>
        [Test]
        public void SetLanguage_UpdatesLocAndFiresChanged()
        {
            Language previous = Loc.CurrentLanguage;
            try
            {
                Loc.SetLanguage(Language.En);
                var model = new SettingsModel(new InMemorySettingsStore());
                int changes = 0;
                model.Changed += () => changes++;

                model.SetLanguage(Language.Ru);

                Assert.That(Loc.CurrentLanguage, Is.EqualTo(Language.Ru));
                Assert.That(changes, Is.EqualTo(1));
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }

        /// <summary>Session info exposes player id, app version, content version, and privacy/support URL availability.</summary>
        [Test]
        public void SetInfo_StoresPlayerIdVersionsAndConfigLinks()
        {
            var model = new SettingsModel(new InMemorySettingsStore());

            model.SetInfo("player-42", "0.2.0", "2026.12.1", "https://example.com/privacy", "https://example.com/support");

            Assert.That(model.PlayerId, Is.EqualTo("player-42"));
            Assert.That(model.AppVersion, Is.EqualTo("0.2.0"));
            Assert.That(model.ContentVersion, Is.EqualTo("2026.12.1"));
            Assert.That(model.HasPrivacyPolicyUrl, Is.True);
            Assert.That(model.HasSupportUrl, Is.True);
            Assert.That(model.PrivacyPolicyUrl, Is.EqualTo("https://example.com/privacy"));
            Assert.That(model.SupportUrl, Is.EqualTo("https://example.com/support"));

            model.SetInfo(string.Empty, string.Empty, string.Empty, string.Empty, "   ");
            Assert.That(model.HasPrivacyPolicyUrl, Is.False);
            Assert.That(model.HasSupportUrl, Is.False);
        }
    }
}
