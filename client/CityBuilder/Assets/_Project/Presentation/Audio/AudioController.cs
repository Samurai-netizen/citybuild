#nullable enable

using System;
using System.Collections.Generic;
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
        /// <summary>Audio configuration values (voice cap, hour boundaries, memory budget).</summary>
        private readonly AudioConfig _config;

        /// <summary>Player audio preferences (volumes and mutes).</summary>
        private readonly SettingsModel _settings;

        /// <summary>Final clip resolver.</summary>
        private readonly IAudioClipResolver _resolver;

        /// <summary>Playback backend sink.</summary>
        private readonly IAudioBackend _backend;

        /// <summary>Optional callback invoked once per missing final clip id.</summary>
        private readonly Action<string>? _missingLogger;

        /// <summary>Placeholder provider invoked when a final clip is missing.</summary>
        private readonly IPlaceholderAudioProvider _placeholders;

        /// <summary>End times (in seconds) of currently reserved SFX voices.</summary>
        private readonly List<double> _voiceEnds = new List<double>();

        /// <summary>Final clip ids already logged as missing so each logs at most once.</summary>
        private readonly HashSet<string> _loggedMissing = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Non-streaming SFX ids already counted in <see cref="_loadedSfxMemoryBytes"/>.</summary>
        private readonly HashSet<string> _countedSfx = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Total estimated decompressed RAM bytes of loaded non-streaming SFX clips.</summary>
        private long _loadedSfxMemoryBytes;

        /// <summary>Whether the river ambience loop is currently active.</summary>
        private bool _riverActive;

        /// <summary>Whether initial background music start is deferred until scheduled and delayed.</summary>
        private bool _musicStartPending;

        /// <summary>Monotonic time when deferred music start was scheduled, or null while still held.</summary>
        private double? _musicStartScheduledAt;

        /// <summary>Monotonic time when the current music fade-in began, or null when not fading.</summary>
        private double? _musicFadeStartAt;

        /// <summary>Current music fade-in multiplier in [0, 1].</summary>
        private float _musicFadeFactor = 1f;

        /// <summary>Whether <see cref="Dispose"/> has run.</summary>
        private bool _disposed;

        /// <summary>Creates an audio controller.</summary>
        /// <param name="config">Voice cap, hour boundaries, and memory budget.</param>
        /// <param name="settings">Player audio preferences (volumes and mutes).</param>
        /// <param name="resolver">Final clip resolver.</param>
        /// <param name="backend">Playback backend.</param>
        /// <param name="missingLogger">Optional logger called once per missing final clip id.</param>
        /// <param name="placeholders">Optional fallback provider for missing final clips; defaults to silence.</param>
        /// <param name="deferMusicStart">When true, holds background music until <see cref="ScheduleMusicStart"/> and the startup delay elapse.</param>
        public AudioController(
            AudioConfig config,
            SettingsModel settings,
            IAudioClipResolver resolver,
            IAudioBackend backend,
            Action<string>? missingLogger = null,
            IPlaceholderAudioProvider? placeholders = null,
            bool deferMusicStart = false)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _resolver = resolver ?? throw new ArgumentNullException(nameof(resolver));
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _missingLogger = missingLogger;
            _placeholders = placeholders ?? SilentPlaceholderAudioProvider.Instance;
            _musicStartPending = deferMusicStart;
            _musicFadeFactor = deferMusicStart ? 0f : 1f;
            _settings.Changed += SyncSettings;
        }

        /// <summary>The currently active music track id, or null before any music starts.</summary>
        public string? CurrentMusicId { get; private set; }

        /// <summary>The currently active primary ambience id, or null before any ambience starts.</summary>
        public string? CurrentAmbienceId { get; private set; }

        /// <summary>Total estimated decompressed RAM bytes of non-streaming SFX clips loaded through this controller.</summary>
        public long LoadedSfxMemoryBytes => _loadedSfxMemoryBytes;

        /// <summary>Applies the current <see cref="SettingsModel"/> volumes and mutes to the backend.</summary>
        public void SyncSettings()
        {
            float musicVol = _settings.EffectiveMusicVolume;
            float ambVol = musicVol * Clamp01(_config.AmbienceVolumeScale);
            _backend.SetMusicVolume(musicVol * _musicFadeFactor);
            _backend.SetAmbienceVolume(ambVol);
        }

        /// <summary>Schedules deferred background music to start after <see cref="AudioConfig.MusicStartDelaySeconds"/> and fade in.</summary>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        public void ScheduleMusicStart(double nowSeconds)
        {
            if (!_musicStartPending || _musicStartScheduledAt.HasValue)
            {
                return;
            }

            _musicStartScheduledAt = nowSeconds;
        }

        /// <summary>Advances the deferred background music start delay and fade-in ramp.</summary>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        /// <param name="localHour">Local hour (0..23) used when starting the initial track.</param>
        public void TickMusic(double nowSeconds, int localHour)
        {
            if (_musicStartPending)
            {
                if (!_musicStartScheduledAt.HasValue)
                {
                    return;
                }

                if (nowSeconds < _musicStartScheduledAt.Value + Math.Max(0f, _config.MusicStartDelaySeconds))
                {
                    return;
                }

                _musicStartPending = false;
                _musicFadeStartAt = nowSeconds;
                _musicFadeFactor = _config.MusicFadeInSeconds > 0f ? 0f : 1f;
                TimeOfDayBand band = TimeOfDayClock.BandForHour(localHour, _config);
                string musicId = SoundMap.ForMusic(band);
                CurrentMusicId = musicId;
                AudioClipInfo info = ResolveWithFallback(musicId);
                if (info.IsPlayable)
                {
                    _backend.PlayMusic(musicId, _settings.EffectiveMusicVolume * _musicFadeFactor);
                }

                if (_musicFadeFactor >= 1f)
                {
                    _musicFadeStartAt = null;
                }

                return;
            }

            if (_musicFadeStartAt.HasValue)
            {
                float fadeDuration = _config.MusicFadeInSeconds;
                float factor = fadeDuration > 0f
                    ? Clamp01((float)((nowSeconds - _musicFadeStartAt.Value) / fadeDuration))
                    : 1f;
                _musicFadeFactor = factor;
                _backend.SetMusicVolume(_settings.EffectiveMusicVolume * factor);
                if (factor >= 1f)
                {
                    _musicFadeStartAt = null;
                }
            }
        }

        /// <summary>Updates music and ambience for the given local hour without restarting an already-playing track.</summary>
        /// <param name="localHour">Local hour (0..23).</param>
        /// <param name="nearRiver">Whether the camera is currently near river water.</param>
        public void UpdateTimeOfDay(int localHour, bool nearRiver = false)
        {
            TimeOfDayBand band = TimeOfDayClock.BandForHour(localHour, _config);
            string musicId = SoundMap.ForMusic(band);
            string ambId = SoundMap.ForAmbience(band);
            float musicVol = _settings.EffectiveMusicVolume;
            float ambVol = musicVol * Clamp01(_config.AmbienceVolumeScale);

            if (!_musicStartPending)
            {
                float effectiveMusicVol = musicVol * _musicFadeFactor;
                if (!string.Equals(CurrentMusicId, musicId, StringComparison.Ordinal))
                {
                    CurrentMusicId = musicId;
                    AudioClipInfo info = ResolveWithFallback(musicId);
                    if (info.IsPlayable)
                    {
                        _backend.PlayMusic(musicId, effectiveMusicVol);
                    }
                }
                else
                {
                    _backend.SetMusicVolume(effectiveMusicVol);
                }
            }

            if (!string.Equals(CurrentAmbienceId, ambId, StringComparison.Ordinal))
            {
                CurrentAmbienceId = ambId;
                AudioClipInfo info = ResolveWithFallback(ambId);
                if (info.IsPlayable)
                {
                    _backend.PlayAmbience(ambId, ambVol);
                }
            }
            else
            {
                _backend.SetAmbienceVolume(ambVol);
            }

            if (nearRiver != _riverActive)
            {
                _riverActive = nearRiver;
                if (nearRiver)
                {
                    AudioClipInfo info = ResolveWithFallback(SoundMap.RiverAmbienceId);
                    if (info.IsPlayable)
                    {
                        _backend.PlayRiverAmbience(SoundMap.RiverAmbienceId, ambVol);
                    }
                }
                else
                {
                    _backend.PlayRiverAmbience(null, 0f);
                }
            }
        }

        /// <summary>Notifies the controller that a menu opened or closed; music playback must never restart.</summary>
        public void NotifyMenuChanged()
        {
            // Intentionally does not restart music or ambience; volume stays synced.
            SyncSettings();
        }

        /// <summary>Plays the sound mapped to <paramref name="action"/>.</summary>
        /// <param name="action">The UI action.</param>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        public bool PlayUi(UiAudioAction action, double nowSeconds)
        {
            return PlaySfx(SoundMap.ForUi(action), nowSeconds);
        }

        /// <summary>Plays the sound mapped to <paramref name="kind"/>.</summary>
        /// <param name="kind">The game event kind.</param>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        public bool PlayEvent(AudioEventKind kind, double nowSeconds)
        {
            return PlaySfx(SoundMap.ForEvent(kind), nowSeconds);
        }

        /// <summary>Plays a sound effect by canonical id if unmuted, within the voice cap, and playable.</summary>
        /// <param name="soundId">The canonical sound id.</param>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        /// <param name="volumeScale">Optional relative volume multiplier in [0, 1] (e.g. proximity attenuation).</param>
        public bool PlaySfx(string soundId, double nowSeconds, float volumeScale = 1f)
        {
            if (string.IsNullOrEmpty(soundId))
            {
                return false;
            }

            float volume = _settings.EffectiveSoundVolume * Clamp01(volumeScale);
            if (volume <= 0f)
            {
                return false;
            }

            PruneVoices(nowSeconds);
            if (_config.MaxVoices <= 0 || _voiceEnds.Count >= _config.MaxVoices)
            {
                return false;
            }

            AudioClipInfo info = ResolveWithFallback(soundId);
            if (!info.IsPlayable)
            {
                return false;
            }

            double duration = info.DurationSeconds > 0.0 ? info.DurationSeconds : 0.2;
            _voiceEnds.Add(nowSeconds + duration);
            _backend.PlaySfx(soundId, volume);
            return true;
        }

        /// <summary>Returns the number of SFX voices still active at <paramref name="nowSeconds"/>.</summary>
        /// <param name="nowSeconds">Monotonic clock time in seconds.</param>
        public int ActiveVoiceCount(double nowSeconds)
        {
            PruneVoices(nowSeconds);
            return _voiceEnds.Count;
        }

        /// <summary>Detaches settings change subscriptions.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _settings.Changed -= SyncSettings;
        }

        /// <summary>Resolves a final clip, logging once and falling back to <see cref="_placeholders"/> when missing.</summary>
        private AudioClipInfo ResolveWithFallback(string soundId)
        {
            if (_resolver.TryResolve(soundId, out AudioClipInfo info))
            {
                TrackMemory(info);
                return info;
            }

            if (_loggedMissing.Add(soundId))
            {
                _missingLogger?.Invoke(soundId);
            }

            if (_placeholders.TryGetPlaceholder(soundId, out AudioClipInfo placeholder) && placeholder.IsPlayable)
            {
                TrackMemory(placeholder);
                return placeholder;
            }

            return AudioClipInfo.Silence(soundId);
        }

        /// <summary>Counts non-streaming SFX clip memory once per id.</summary>
        private void TrackMemory(AudioClipInfo info)
        {
            if (info.IsStreaming || info.MemoryBytes <= 0L)
            {
                return;
            }

            if (_countedSfx.Add(info.Id))
            {
                _loadedSfxMemoryBytes += info.MemoryBytes;
            }
        }

        /// <summary>Removes voices whose playback ended at or before <paramref name="nowSeconds"/>.</summary>
        private void PruneVoices(double nowSeconds)
        {
            for (int i = _voiceEnds.Count - 1; i >= 0; i--)
            {
                if (_voiceEnds[i] <= nowSeconds)
                {
                    _voiceEnds.RemoveAt(i);
                }
            }
        }

        /// <summary>Clamps <paramref name="value"/> to [0, 1].</summary>
        private static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);
    }
}
