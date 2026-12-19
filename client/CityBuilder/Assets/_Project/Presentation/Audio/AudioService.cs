#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Unity runtime host for the audio system (M1-08 part A): owns one looping music <see cref="AudioSource"/>,
    /// two looping ambience <see cref="AudioSource"/>s (time-of-day and river), and a pooled bank of SFX voices
    /// capped by <see cref="AudioConfig.MaxVoices"/>. Loads clips from <c>Resources/Audio/</c>; any missing clip logs
    /// once via <see cref="Placeholders.ReportMissing"/> and plays silence (<c>27-asset-pipeline.md</c>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioService : MonoBehaviour, IAudioClipResolver, IAudioBackend
    {
        /// <summary>Resources path prefix for final <c>AR-M1-08</c> audio clips.</summary>
        private const string FinalAudioFolder = "Audio/";

        /// <summary>Interval in seconds between local time-of-day music/ambience checks.</summary>
        private const float TimeCheckIntervalSeconds = 1.0f;

        /// <summary>Audio configuration for voice count, hour bands, and memory budget.</summary>
        private AudioConfig _config = AudioConfig.Default;

        /// <summary>Pure C# coordinator driving volumes, voice cap, time-of-day selection, and memory tracking.</summary>
        private AudioController? _controller;

        /// <summary>Cached final clips keyed by canonical sound id (null indicates missing).</summary>
        private readonly Dictionary<string, AudioClip?> _finalClips = new Dictionary<string, AudioClip?>(StringComparer.Ordinal);

        /// <summary>Looping music playback source.</summary>
        private AudioSource? _musicSource;

        /// <summary>Looping time-of-day ambience playback source.</summary>
        private AudioSource? _ambienceSource;

        /// <summary>Looping river ambience playback source.</summary>
        private AudioSource? _riverSource;

        /// <summary>Pooled 2D SFX playback sources capped at <see cref="AudioConfig.MaxVoices"/>.</summary>
        private AudioSource[] _sfxSources = Array.Empty<AudioSource>();

        /// <summary>Round-robin index into <see cref="_sfxSources"/>.</summary>
        private int _nextSfxIndex;

        /// <summary>Countdown until the next time-of-day check.</summary>
        private float _nextTimeCheck;

        /// <summary>Whether the SFX memory budget warning has already been logged.</summary>
        private bool _memoryWarningLogged;

        /// <summary>Whether the camera is currently near river water.</summary>
        public bool IsNearRiver { get; set; }

        /// <summary>Estimated decompressed RAM bytes of loaded non-streaming SFX clips.</summary>
        public long LoadedSfxMemoryBytes => _controller?.LoadedSfxMemoryBytes ?? 0L;

        /// <summary>Creates the audio service under <paramref name="parent"/> and ensures an <see cref="AudioListener"/> exists.</summary>
        /// <param name="parent">Parent transform (normally <c>GameRoot</c>, persisting across content reloads).</param>
        /// <param name="settings">Player settings backing volumes and mute flags.</param>
        /// <param name="listenerCamera">Camera that should host the <see cref="AudioListener"/> when none is present.</param>
        /// <param name="config">Optional config overriding defaults.</param>
        /// <param name="deferMusicStart">When true, holds background music until <see cref="ScheduleMusicStart"/> is called.</param>
        public static AudioService Create(
            Transform parent,
            SettingsModel settings,
            Camera? listenerCamera = null,
            AudioConfig? config = null,
            bool deferMusicStart = false)
        {
            var host = new GameObject("AudioService");
            host.transform.SetParent(parent, false);
            var service = host.AddComponent<AudioService>();
            service.Initialize(settings, listenerCamera, config ?? AudioConfig.Default, deferMusicStart);
            return service;
        }

        /// <summary>Plays the sound mapped to <paramref name="action"/>.</summary>
        /// <param name="action">The UI action.</param>
        public void PlayUi(UiAudioAction action)
        {
            _controller?.PlayUi(action, Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>Plays the sound mapped to <paramref name="kind"/>.</summary>
        /// <param name="kind">The game event kind.</param>
        public void PlayEvent(AudioEventKind kind)
        {
            _controller?.PlayEvent(kind, Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>Plays a canonical sound id by name at full settings volume.</summary>
        /// <param name="soundId">The canonical sound id.</param>
        public void PlaySfx(string soundId)
        {
            _controller?.PlaySfx(soundId, Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>Plays a canonical sound id by name scaled by <paramref name="volumeScale"/> in [0, 1].</summary>
        /// <param name="soundId">The canonical sound id.</param>
        /// <param name="volumeScale">Relative volume multiplier in [0, 1] (e.g. proximity attenuation).</param>
        public void PlayScaledSfx(string soundId, float volumeScale)
        {
            _controller?.PlaySfx(soundId, Time.realtimeSinceStartupAsDouble, volumeScale);
        }

        /// <summary>Schedules deferred background music to begin after the configured startup delay and fade in.</summary>
        public void ScheduleMusicStart()
        {
            _controller?.ScheduleMusicStart(Time.realtimeSinceStartupAsDouble);
        }

        /// <summary>Notifies the audio controller that a menu opened or closed without restarting music.</summary>
        public void NotifyMenuChanged()
        {
            _controller?.NotifyMenuChanged();
        }

        /// <inheritdoc />
        public bool TryResolve(string soundId, out AudioClipInfo info)
        {
            AudioClip? clip = LoadFinalClip(soundId);
            if (clip == null)
            {
                info = AudioClipInfo.Silence(soundId);
                return false;
            }

            bool isStreaming = clip.loadType == AudioClipLoadType.Streaming;
            long memoryBytes = isStreaming
                ? 0L
                : AudioMemoryTracker.EstimateDecompressedBytes(clip.samples, clip.channels);
            info = new AudioClipInfo(soundId, true, clip.length, memoryBytes, isStreaming);
            return true;
        }

        /// <inheritdoc />
        public void PlayMusic(string soundId, float volume)
        {
            if (_musicSource == null)
            {
                return;
            }

            AudioClip? clip = LoadFinalClip(soundId);
            if (clip == null)
            {
                return;
            }

            if (_musicSource.clip == clip && _musicSource.isPlaying)
            {
                _musicSource.volume = volume;
                return;
            }

            _musicSource.clip = clip;
            _musicSource.volume = volume;
            _musicSource.Play();
        }

        /// <inheritdoc />
        public void SetMusicVolume(float volume)
        {
            if (_musicSource != null)
            {
                _musicSource.volume = volume;
            }
        }

        /// <inheritdoc />
        public void PlayAmbience(string soundId, float volume)
        {
            if (_ambienceSource == null)
            {
                return;
            }

            AudioClip? clip = LoadFinalClip(soundId);
            if (clip == null)
            {
                _ambienceSource.Stop();
                return;
            }

            if (_ambienceSource.clip == clip && _ambienceSource.isPlaying)
            {
                _ambienceSource.volume = volume;
                return;
            }

            _ambienceSource.clip = clip;
            _ambienceSource.volume = volume;
            _ambienceSource.Play();
        }

        /// <inheritdoc />
        public void PlayRiverAmbience(string? soundId, float volume)
        {
            if (_riverSource == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(soundId))
            {
                _riverSource.Stop();
                return;
            }

            AudioClip? clip = LoadFinalClip(soundId!);
            if (clip == null)
            {
                _riverSource.Stop();
                return;
            }

            _riverSource.clip = clip;
            _riverSource.volume = volume;
            if (!_riverSource.isPlaying)
            {
                _riverSource.Play();
            }
        }

        /// <inheritdoc />
        public void SetAmbienceVolume(float volume)
        {
            if (_ambienceSource != null)
            {
                _ambienceSource.volume = volume;
            }

            if (_riverSource != null)
            {
                _riverSource.volume = volume;
            }
        }

        /// <inheritdoc />
        public void PlaySfx(string soundId, float volume)
        {
            if (_sfxSources.Length == 0)
            {
                return;
            }

            AudioClip? clip = LoadFinalClip(soundId);
            if (clip == null)
            {
                return;
            }

            AudioSource source = _sfxSources[_nextSfxIndex];
            _nextSfxIndex = (_nextSfxIndex + 1) % _sfxSources.Length;
            source.volume = volume;
            source.PlayOneShot(clip, 1f);

            if (!_memoryWarningLogged
                && _controller != null
                && !AudioMemoryTracker.IsWithinBudget(_controller.LoadedSfxMemoryBytes, _config.SfxMemoryBudgetBytes))
            {
                _memoryWarningLogged = true;
                ClientLog.Warning("AudioService: loaded SFX memory exceeds budget (" + _controller.LoadedSfxMemoryBytes + " bytes).");
            }
        }

        /// <summary>Initializes audio sources, listener, and the pure C# <see cref="AudioController"/>.</summary>
        private void Initialize(SettingsModel settings, Camera? listenerCamera, AudioConfig config, bool deferMusicStart)
        {
            _config = config;
            EnsureListener(listenerCamera);

            _musicSource = CreateSource("MusicSource", loop: true);
            _ambienceSource = CreateSource("AmbienceSource", loop: true);
            _riverSource = CreateSource("RiverAmbienceSource", loop: true);

            int voiceCount = Math.Max(1, _config.MaxVoices);
            _sfxSources = new AudioSource[voiceCount];
            for (int i = 0; i < voiceCount; i++)
            {
                _sfxSources[i] = CreateSource("SfxVoice_" + i, loop: false);
            }

            _controller = new AudioController(
                _config,
                settings,
                this,
                this,
                id => Placeholders.ReportMissing("audio", id),
                SilentPlaceholderAudioProvider.Instance,
                deferMusicStart);
            _controller.SyncSettings();
            _controller.UpdateTimeOfDay(DateTime.Now.Hour, IsNearRiver);
            _nextTimeCheck = TimeCheckIntervalSeconds;
        }

        /// <summary>Advances background music startup/fade-in every frame and updates time-of-day ambience once per second.</summary>
        private void Update()
        {
            if (_controller == null)
            {
                return;
            }

            int hour = DateTime.Now.Hour;
            _controller.TickMusic(Time.realtimeSinceStartupAsDouble, hour);

            _nextTimeCheck -= Time.unscaledDeltaTime;
            if (_nextTimeCheck > 0f)
            {
                return;
            }

            _nextTimeCheck = TimeCheckIntervalSeconds;
            _controller.UpdateTimeOfDay(hour, IsNearRiver);
        }

        /// <summary>Disposes the controller subscription on destroy.</summary>
        private void OnDestroy()
        {
            _controller?.Dispose();
            _controller = null;
        }

        /// <summary>Ensures exactly one <see cref="AudioListener"/> exists when a camera is provided.</summary>
        private void EnsureListener(Camera? listenerCamera)
        {
            if (FindAnyObjectByType<AudioListener>() != null)
            {
                return;
            }

            GameObject target = listenerCamera != null ? listenerCamera.gameObject : gameObject;
            target.AddComponent<AudioListener>();
        }

        /// <summary>Creates a 2D child <see cref="AudioSource"/> configured for manual playback.</summary>
        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        /// <summary>Loads and caches a final audio clip from <c>Resources/Audio/</c>, caching misses as null.</summary>
        private AudioClip? LoadFinalClip(string soundId)
        {
            if (_finalClips.TryGetValue(soundId, out AudioClip? cached))
            {
                return cached;
            }

            AudioClip? loaded = Resources.Load<AudioClip>(FinalAudioFolder + soundId);
            _finalClips[soundId] = loaded;
            return loaded;
        }
    }
}
