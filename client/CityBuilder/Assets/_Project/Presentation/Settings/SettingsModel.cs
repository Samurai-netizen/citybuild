#nullable enable

using System;
using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Settings
{
    /// <summary>
    /// View-model for the Settings screen (M1-07 part C): stores language, music and sound volume, and notification toggles (used by M1-11)
    /// across restarts via <see cref="ISettingsStore"/>, and exposes player id, app and content versions, and privacy/support links from config.
    /// Pure C#; no Unity objects.
    /// </summary>
    public sealed class SettingsModel
    {
        /// <summary>Storage key for the selected UI language (<c>ru</c> or <c>en</c>).</summary>
        private const string LanguageKey = "language";

        /// <summary>Storage key for the music volume (0..1).</summary>
        private const string MusicVolumeKey = "music_volume";

        /// <summary>Storage key for the sound effects volume (0..1).</summary>
        private const string SoundVolumeKey = "sound_volume";

        /// <summary>Storage key for the music mute toggle (0/1, M1-08).</summary>
        private const string MusicMutedKey = "music_muted";

        /// <summary>Storage key for the sound effects mute toggle (0/1, M1-08).</summary>
        private const string SoundMutedKey = "sound_muted";

        /// <summary>Storage key for the haptics toggle (0/1, M1-08 part B).</summary>
        private const string HapticsEnabledKey = "haptics_enabled";

        /// <summary>Storage key for the order-board notification toggle (M1-11).</summary>
        private const string NotifyOrdersKey = "notify_orders";

        /// <summary>Storage key for the research-complete notification toggle (M1-11).</summary>
        private const string NotifyResearchKey = "notify_research";

        /// <summary>Storage key for the construction-complete notification toggle (M1-11).</summary>
        private const string NotifyConstructionKey = "notify_construction";

        /// <summary>Storage key for the couriers-resting notification toggle (M1-11).</summary>
        private const string NotifyCouriersKey = "notify_couriers";

        /// <summary>Storage key for the store-full notification toggle (M1-11).</summary>
        private const string NotifyStorageKey = "notify_storage";

        /// <summary>Storage key for whether notification quiet hours are enabled (0/1, M1-11).</summary>
        private const string QuietHoursEnabledKey = "quiet_hours_enabled";

        /// <summary>Storage key for quiet hours start hour in local time (0..23, M1-11).</summary>
        private const string QuietStartHourKey = "quiet_start_hour";

        /// <summary>Storage key for quiet hours end hour in local time (0..23, M1-11).</summary>
        private const string QuietEndHourKey = "quiet_end_hour";

        /// <summary>Storage key for whether the player skipped the Chapter 1 tutorial (0/1, M1-10).</summary>
        private const string TutorialSkippedKey = "tutorial_skipped";

        /// <summary>Storage key for whether the first-long-research notification pre-prompt was shown (0/1, M1-10/M1-11).</summary>
        private const string NotificationPromptAskedKey = "notification_prompt_asked";

        /// <summary>Default music volume for a fresh install.</summary>
        private const float DefaultMusicVolume = 0.7f;

        /// <summary>Default sound effects volume for a fresh install.</summary>
        private const float DefaultSoundVolume = 0.8f;

        /// <summary>Fallback text when a session info field is not yet known.</summary>
        private const string UnknownValue = "—";

        /// <summary>Persistence store backing this settings model.</summary>
        private readonly ISettingsStore _store;

        /// <summary>Creates a settings model backed by <paramref name="store"/> and loads any previously saved values.</summary>
        /// <param name="store">Persistence store for player preferences.</param>
        public SettingsModel(ISettingsStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            string savedLanguage = _store.GetString(LanguageKey, LanguageCode.ToCode(Loc.DefaultGameLanguage));
            Language = LanguageCode.TryParse(savedLanguage, out Language parsed) ? parsed : Loc.DefaultGameLanguage;
            MusicVolume = Clamp01(_store.GetFloat(MusicVolumeKey, DefaultMusicVolume));
            SoundVolume = Clamp01(_store.GetFloat(SoundVolumeKey, DefaultSoundVolume));
            MusicMuted = _store.GetInt(MusicMutedKey, 0) != 0;
            SoundMuted = _store.GetInt(SoundMutedKey, 0) != 0;
            HapticsEnabled = _store.GetInt(HapticsEnabledKey, 1) != 0;
            NotifyOrders = _store.GetInt(NotifyOrdersKey, 1) != 0;
            NotifyResearch = _store.GetInt(NotifyResearchKey, 1) != 0;
            NotifyConstruction = _store.GetInt(NotifyConstructionKey, 1) != 0;
            NotifyCouriers = _store.GetInt(NotifyCouriersKey, 1) != 0;
            NotifyStorage = _store.GetInt(NotifyStorageKey, 1) != 0;
            QuietHoursEnabled = _store.GetInt(QuietHoursEnabledKey, 1) != 0;
            QuietStartHour = ClampHour(_store.GetInt(QuietStartHourKey, 22));
            QuietEndHour = ClampHour(_store.GetInt(QuietEndHourKey, 8));
            TutorialSkipped = _store.GetInt(TutorialSkippedKey, 0) != 0;
            NotificationPromptAsked = _store.GetInt(NotificationPromptAskedKey, 0) != 0;
        }

        /// <summary>Raised whenever a setting or info value changes.</summary>
        public event Action? Changed;

        /// <summary>Selected UI language (defaults to <see cref="Loc.DefaultGameLanguage"/>).</summary>
        public Language Language { get; private set; }

        /// <summary>Music volume in the range [0, 1].</summary>
        public float MusicVolume { get; private set; }

        /// <summary>Sound effects volume in the range [0, 1].</summary>
        public float SoundVolume { get; private set; }

        /// <summary>Music volume as a whole percentage 0..100.</summary>
        public int MusicPercent => (int)Math.Round(MusicVolume * 100f);

        /// <summary>Sound effects volume as a whole percentage 0..100.</summary>
        public int SoundPercent => (int)Math.Round(SoundVolume * 100f);

        /// <summary>Whether music playback is muted (M1-08 part A).</summary>
        public bool MusicMuted { get; private set; }

        /// <summary>Whether sound effects playback is muted (M1-08 part A).</summary>
        public bool SoundMuted { get; private set; }

        /// <summary>Effective music volume after applying <see cref="MusicMuted"/>.</summary>
        public float EffectiveMusicVolume => MusicMuted ? 0f : MusicVolume;

        /// <summary>Effective sound effects volume after applying <see cref="SoundMuted"/>.</summary>
        public float EffectiveSoundVolume => SoundMuted ? 0f : SoundVolume;

        /// <summary>Updates and persists whether music is muted.</summary>
        /// <param name="muted">True to mute music.</param>
        public void SetMusicMuted(bool muted)
        {
            MusicMuted = muted;
            _store.SetInt(MusicMutedKey, muted ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates and persists whether sound effects are muted.</summary>
        /// <param name="muted">True to mute sound effects.</param>
        public void SetSoundMuted(bool muted)
        {
            SoundMuted = muted;
            _store.SetInt(SoundMutedKey, muted ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Toggles and persists the music mute state.</summary>
        public void ToggleMusicMuted() => SetMusicMuted(!MusicMuted);

        /// <summary>Toggles and persists the sound effects mute state.</summary>
        public void ToggleSoundMuted() => SetSoundMuted(!SoundMuted);

        /// <summary>Whether haptic feedback is enabled (M1-08 part B).</summary>
        public bool HapticsEnabled { get; private set; }

        /// <summary>Updates and persists whether haptic feedback is enabled.</summary>
        /// <param name="enabled">True to enable haptic pulses.</param>
        public void SetHapticsEnabled(bool enabled)
        {
            HapticsEnabled = enabled;
            _store.SetInt(HapticsEnabledKey, enabled ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Toggles and persists the haptic feedback setting.</summary>
        public void ToggleHaptics() => SetHapticsEnabled(!HapticsEnabled);

        /// <summary>Whether order-board notifications are enabled (used by M1-11).</summary>
        public bool NotifyOrders { get; private set; }

        /// <summary>Whether research-complete notifications are enabled (used by M1-11).</summary>
        public bool NotifyResearch { get; private set; }

        /// <summary>Whether construction-complete notifications are enabled (used by M1-11).</summary>
        public bool NotifyConstruction { get; private set; }

        /// <summary>Whether couriers-resting notifications are enabled (M1-11).</summary>
        public bool NotifyCouriers { get; private set; }

        /// <summary>Whether store-full notifications are enabled (M1-11).</summary>
        public bool NotifyStorage { get; private set; }

        /// <summary>Whether notification quiet hours are enabled (M1-11).</summary>
        public bool QuietHoursEnabled { get; private set; }

        /// <summary>Local hour (0..23) when quiet hours begin (default 22).</summary>
        public int QuietStartHour { get; private set; }

        /// <summary>Local hour (0..23) when quiet hours end (default 8).</summary>
        public int QuietEndHour { get; private set; }

        /// <summary>Whether the player chose "Skip tutorial" in Settings (M1-10 part B).</summary>
        public bool TutorialSkipped { get; private set; }

        /// <summary>Whether the one-time notification permission prompt has already been asked (M1-10 part C / M1-11).</summary>
        public bool NotificationPromptAsked { get; private set; }

        /// <summary>Player identifier shown in the About section.</summary>
        public string PlayerId { get; private set; } = UnknownValue;

        /// <summary>Application version string shown in the About section.</summary>
        public string AppVersion { get; private set; } = UnknownValue;

        /// <summary>Loaded game content version shown in the About section.</summary>
        public string ContentVersion { get; private set; } = UnknownValue;

        /// <summary>Privacy policy URL from config (filled in M1-17).</summary>
        public string PrivacyPolicyUrl { get; private set; } = string.Empty;

        /// <summary>Support URL from config (filled in M1-17).</summary>
        public string SupportUrl { get; private set; } = string.Empty;

        /// <summary>Whether a privacy policy URL is configured.</summary>
        public bool HasPrivacyPolicyUrl => !string.IsNullOrWhiteSpace(PrivacyPolicyUrl);

        /// <summary>Whether a support URL is configured.</summary>
        public bool HasSupportUrl => !string.IsNullOrWhiteSpace(SupportUrl);

        /// <summary>Applies the stored language to <see cref="Loc"/>.</summary>
        public void ApplyLanguage()
        {
            Loc.SetLanguage(Language);
        }

        /// <summary>Updates and persists the selected language, applying it live to <see cref="Loc"/>.</summary>
        /// <param name="language">The newly selected language.</param>
        public void SetLanguage(Language language)
        {
            Language = language;
            _store.SetString(LanguageKey, LanguageCode.ToCode(language));
            _store.Save();
            Loc.SetLanguage(language);
            Changed?.Invoke();
        }

        /// <summary>Updates and persists the music volume, clamped to [0, 1].</summary>
        /// <param name="volume">Target volume in [0, 1].</param>
        public void SetMusicVolume(float volume)
        {
            MusicVolume = RoundToPercent(Clamp01(volume));
            _store.SetFloat(MusicVolumeKey, MusicVolume);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Adjusts the music volume by <paramref name="delta"/> and persists.</summary>
        /// <param name="delta">Signed step in [-1, 1].</param>
        public void StepMusicVolume(float delta) => SetMusicVolume(MusicVolume + delta);

        /// <summary>Updates and persists the sound effects volume, clamped to [0, 1].</summary>
        /// <param name="volume">Target volume in [0, 1].</param>
        public void SetSoundVolume(float volume)
        {
            SoundVolume = RoundToPercent(Clamp01(volume));
            _store.SetFloat(SoundVolumeKey, SoundVolume);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Adjusts the sound effects volume by <paramref name="delta"/> and persists.</summary>
        /// <param name="delta">Signed step in [-1, 1].</param>
        public void StepSoundVolume(float delta) => SetSoundVolume(SoundVolume + delta);

        /// <summary>Updates and persists the order-board notifications toggle.</summary>
        /// <param name="enabled">Whether order notifications are enabled.</param>
        public void SetNotifyOrders(bool enabled)
        {
            NotifyOrders = enabled;
            _store.SetInt(NotifyOrdersKey, enabled ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates and persists the research-complete notifications toggle.</summary>
        /// <param name="enabled">Whether research notifications are enabled.</param>
        public void SetNotifyResearch(bool enabled)
        {
            NotifyResearch = enabled;
            _store.SetInt(NotifyResearchKey, enabled ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates and persists the construction-complete notifications toggle.</summary>
        /// <param name="enabled">Whether construction notifications are enabled.</param>
        public void SetNotifyConstruction(bool enabled)
        {
            NotifyConstruction = enabled;
            _store.SetInt(NotifyConstructionKey, enabled ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates and persists the couriers-resting notifications toggle (M1-11).</summary>
        /// <param name="enabled">Whether courier notifications are enabled.</param>
        public void SetNotifyCouriers(bool enabled)
        {
            NotifyCouriers = enabled;
            _store.SetInt(NotifyCouriersKey, enabled ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates and persists the store-full notifications toggle (M1-11).</summary>
        /// <param name="enabled">Whether storage notifications are enabled.</param>
        public void SetNotifyStorage(bool enabled)
        {
            NotifyStorage = enabled;
            _store.SetInt(NotifyStorageKey, enabled ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates and persists whether quiet hours are enabled (M1-11).</summary>
        /// <param name="enabled">Whether quiet hours are enabled.</param>
        public void SetQuietHoursEnabled(bool enabled)
        {
            QuietHoursEnabled = enabled;
            _store.SetInt(QuietHoursEnabledKey, enabled ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates and persists the quiet hours start and end hours, clamped to 0..23 (M1-11).</summary>
        /// <param name="startHour">Local start hour (0..23).</param>
        /// <param name="endHour">Local end hour (0..23).</param>
        public void SetQuietHours(int startHour, int endHour)
        {
            QuietStartHour = ClampHour(startHour);
            QuietEndHour = ClampHour(endHour);
            _store.SetInt(QuietStartHourKey, QuietStartHour);
            _store.SetInt(QuietEndHourKey, QuietEndHour);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates and persists whether the Chapter 1 tutorial is skipped (M1-10 part B).</summary>
        /// <param name="skipped">True to skip the tutorial guide.</param>
        public void SetTutorialSkipped(bool skipped)
        {
            TutorialSkipped = skipped;
            _store.SetInt(TutorialSkippedKey, skipped ? 1 : 0);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Marks the tutorial as skipped and persists it.</summary>
        public void SkipTutorial() => SetTutorialSkipped(true);

        /// <summary>Records that the one-time notification permission pre-prompt has been shown (M1-10 part C).</summary>
        public void MarkNotificationPromptAsked()
        {
            if (NotificationPromptAsked)
            {
                return;
            }

            NotificationPromptAsked = true;
            _store.SetInt(NotificationPromptAskedKey, 1);
            _store.Save();
            Changed?.Invoke();
        }

        /// <summary>Updates the read-only session info and config links displayed on the screen.</summary>
        /// <param name="playerId">Current player id or display name.</param>
        /// <param name="appVersion">Client application version.</param>
        /// <param name="contentVersion">Loaded content version.</param>
        /// <param name="privacyPolicyUrl">Privacy policy address from config.</param>
        /// <param name="supportUrl">Support address from config.</param>
        public void SetInfo(string playerId, string appVersion, string contentVersion, string privacyPolicyUrl, string supportUrl)
        {
            PlayerId = string.IsNullOrWhiteSpace(playerId) ? UnknownValue : playerId.Trim();
            AppVersion = string.IsNullOrWhiteSpace(appVersion) ? UnknownValue : appVersion.Trim();
            ContentVersion = string.IsNullOrWhiteSpace(contentVersion) ? UnknownValue : contentVersion.Trim();
            PrivacyPolicyUrl = privacyPolicyUrl?.Trim() ?? string.Empty;
            SupportUrl = supportUrl?.Trim() ?? string.Empty;
            Changed?.Invoke();
        }

        /// <summary>Clamps <paramref name="hour"/> to the inclusive range [0, 23].</summary>
        private static int ClampHour(int hour) => hour < 0 ? 0 : (hour > 23 ? 23 : hour);

        /// <summary>Clamps <paramref name="value"/> to the inclusive range [0, 1].</summary>
        private static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);

        /// <summary>Rounds <paramref name="value"/> to two decimal places (whole percent steps) to avoid float drift.</summary>
        private static float RoundToPercent(float value) => (float)(Math.Round(value * 100f) / 100.0);
    }
}
