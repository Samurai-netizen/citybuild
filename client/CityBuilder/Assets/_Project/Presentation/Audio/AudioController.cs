#nullable enable

using System;
using CityBuilder.Client.Presentation.Settings;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Pure C# audio coordinator (M1-08 part A): syncs volumes and mute flags from <see cref="SettingsModel"/>,
    /// selects day/evening/night music and ambience without restarting on menu changes, enforces the concurrent SFX voice cap,
    /// logs missing final clips once with placeholder fallback, and tracks loaded non-streaming SFX memory.
    /// </summary>
    public sealed class AudioController : IDisposable
    {
        /// <summary>Creates an audio controller.</summary>
        /// <param name="config">Voice cap, hour boundaries, and memory budget.</param>
        /// <param name="settings">Player audio preferences (volumes and mutes).</param>
        /// <param name="resolver">Final clip resolver.</param>
        /// <param name="backend">Playback backend.</param>
        /// <param name="missingLogger">Optional logger called once per missing final clip id.</param>
        /// <param name="placeholders">Optional fallback provider for missing final clips; defaults to silence.</param>
        public AudioController(
            AudioConfig config,
            SettingsModel settings,
            IAudioClipResolver resolver,
            IAudioBackend backend,
            Action<string>? missingLogger = null,
            IPlaceholderAudioProvider? placeholders = null)
        {
            throw new NotImplementedException();
        }

        /// <summary>The currently active music track id, or null before any music starts.</summary>
        public string? CurrentMusicId => throw new NotImplementedException();

        /// <summary>The currently active primary ambience id, or null before any ambience starts.</summary>
        public string? CurrentAmbienceId => throw new NotImplementedException();

        /// <summary>Total estimated decompressed RAM bytes of non-streaming SFX clips loaded through this controller.</summary>
        public long LoadedSfxMemoryBytes => throw new NotImplementedException();

        /// <summary>Applies the current <see cref="SettingsModel"/> volumes and mutes to the backend.</summary>
        public void SyncSettings() => throw new NotImplementedException();

        /// <summary>Updates music and ambience for the given local hour without restarting an already-playing track.</summary>
        /// <param name="localHour">Local hour (0..23).</param>
        /// <param name="nearRiver">Whether the camera is currently near river water.</param>
        public void UpdateTimeOfDay(int localHour, bool nearRiver = false) => throw new NotImplementedException();

        /// <summary>Notifies the controller that a menu opened or closed; music playback must never restart.</summary>
        public void NotifyMenuChanged() => throw new NotImplementedException();

        /// <summary>Plays the sound mapped to <paramref name="action"/>.</summary>
        /// <param name="action">The UI action.</param>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        public bool PlayUi(UiAudioAction action, double nowSeconds) => throw new NotImplementedException();

        /// <summary>Plays the sound mapped to <paramref name="kind"/>.</summary>
        /// <param name="kind">The game event kind.</param>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        public bool PlayEvent(AudioEventKind kind, double nowSeconds) => throw new NotImplementedException();

        /// <summary>Plays a sound effect by canonical id if unmuted, within the voice cap, and playable.</summary>
        /// <param name="soundId">The canonical sound id.</param>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        public bool PlaySfx(string soundId, double nowSeconds) => throw new NotImplementedException();

        /// <summary>Returns the number of SFX voices still active at <paramref name="nowSeconds"/>.</summary>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        public int ActiveVoiceCount(double nowSeconds) => throw new NotImplementedException();

        /// <summary>Detaches settings change subscriptions.</summary>
        public void Dispose() => throw new NotImplementedException();
    }
}
