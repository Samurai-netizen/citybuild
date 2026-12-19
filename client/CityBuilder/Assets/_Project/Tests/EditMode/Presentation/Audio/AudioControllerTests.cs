#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.Audio;
using CityBuilder.Client.Presentation.Settings;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Audio
{
    /// <summary>
    /// EditMode tests for <see cref="AudioController"/> and <see cref="AudioMemoryTracker"/> (M1-08 part A):
    /// settings volume/mute propagation, day/evening/night music switching without restarting on menus,
    /// missing-clip silence + log-once, concurrent SFX voice capping, and SFX RAM budget calculation.
    /// </summary>
    public sealed class AudioControllerTests
    {
        /// <summary>Effective music, ambience, and SFX volumes follow settings volume and mute toggles live.</summary>
        [Test]
        public void VolumesAndMutes_FollowSettingsLive()
        {
            var settings = new SettingsModel(new InMemorySettingsStore());
            var resolver = new FakeClipResolver(allPlayable: true);
            var backend = new RecordingAudioBackend();
            var config = new AudioConfig { AmbienceVolumeScale = 0.5f };

            using (var controller = new AudioController(config, settings, resolver, backend))
            {
                controller.UpdateTimeOfDay(12, nearRiver: false);
                Assert.That(backend.LastMusicVolume, Is.EqualTo(settings.MusicVolume).Within(0.001f));
                Assert.That(backend.LastAmbienceVolume, Is.EqualTo(settings.MusicVolume * 0.5f).Within(0.001f));

                settings.SetMusicVolume(0.4f);
                Assert.That(backend.LastMusicVolume, Is.EqualTo(0.4f).Within(0.001f));
                Assert.That(backend.LastAmbienceVolume, Is.EqualTo(0.2f).Within(0.001f));

                settings.SetMusicMuted(true);
                Assert.That(backend.LastMusicVolume, Is.EqualTo(0f));
                Assert.That(backend.LastAmbienceVolume, Is.EqualTo(0f));

                settings.SetSoundMuted(true);
                bool playedMuted = controller.PlayUi(UiAudioAction.Tap, 1.0);
                Assert.That(playedMuted, Is.False);
                Assert.That(backend.SfxPlayed.Count, Is.EqualTo(0));

                settings.SetSoundMuted(false);
                settings.SetSoundVolume(0.6f);
                bool playedUnmuted = controller.PlayUi(UiAudioAction.Tap, 1.0);
                Assert.That(playedUnmuted, Is.True);
                Assert.That(backend.LastSfxVolume, Is.EqualTo(0.6f).Within(0.001f));
            }
        }

        /// <summary>Music tracks change across day, evening, and night and never restart on same band or menu open/close.</summary>
        [Test]
        public void Music_ChangesWithTimeOfDay_AndNeverRestartsOnMenus()
        {
            var settings = new SettingsModel(new InMemorySettingsStore());
            var resolver = new FakeClipResolver(allPlayable: true);
            var backend = new RecordingAudioBackend();

            using (var controller = new AudioController(new AudioConfig(), settings, resolver, backend))
            {
                controller.UpdateTimeOfDay(10);
                Assert.That(controller.CurrentMusicId, Is.EqualTo("music_day"));
                Assert.That(controller.CurrentAmbienceId, Is.EqualTo("amb_day"));
                Assert.That(backend.MusicPlayCalls.Count, Is.EqualTo(1));

                controller.UpdateTimeOfDay(14);
                controller.NotifyMenuChanged();
                controller.NotifyMenuChanged();
                Assert.That(backend.MusicPlayCalls.Count, Is.EqualTo(1), "Same band and menu changes must not restart music");

                controller.UpdateTimeOfDay(19);
                Assert.That(controller.CurrentMusicId, Is.EqualTo("music_evening"));
                Assert.That(backend.MusicPlayCalls.Count, Is.EqualTo(2));

                controller.UpdateTimeOfDay(22);
                Assert.That(controller.CurrentMusicId, Is.EqualTo("music_night"));
                Assert.That(controller.CurrentAmbienceId, Is.EqualTo("amb_night"));
                Assert.That(backend.MusicPlayCalls.Count, Is.EqualTo(3));
            }
        }

        /// <summary>Missing clips with the silent placeholder play silence, never throw, and log exactly once per id.</summary>
        [Test]
        public void MissingClip_PlaysSilence_AndLogsOncePerId()
        {
            var settings = new SettingsModel(new InMemorySettingsStore());
            var resolver = new FakeClipResolver(allPlayable: false);
            var backend = new RecordingAudioBackend();
            var missingLogs = new List<string>();

            using (var controller = new AudioController(new AudioConfig(), settings, resolver, backend, missingLogs.Add))
            {
                Assert.That(controller.PlaySfx("sfx_ui_tap", 1.0), Is.False);
                Assert.That(controller.PlaySfx("sfx_ui_tap", 2.0), Is.False);
                Assert.That(controller.PlaySfx("sfx_coin_gain", 3.0), Is.False);

                Assert.That(backend.SfxPlayed, Is.Empty);
                Assert.That(missingLogs, Is.EqualTo(new[] { "sfx_ui_tap", "sfx_coin_gain" }));
            }
        }

        /// <summary>Concurrent SFX playback is strictly capped at <see cref="AudioConfig.MaxVoices"/> and frees slots when clips end.</summary>
        [Test]
        public void PlaySfx_CapsConcurrentVoicesAtConfigLimit()
        {
            var settings = new SettingsModel(new InMemorySettingsStore());
            var resolver = new FakeClipResolver(allPlayable: true, sfxDuration: 0.5);
            var backend = new RecordingAudioBackend();
            var config = new AudioConfig { MaxVoices = 3 };

            using (var controller = new AudioController(config, settings, resolver, backend))
            {
                Assert.That(controller.PlaySfx("sfx_ui_tap", 10.0), Is.True);
                Assert.That(controller.PlaySfx("sfx_coin_gain", 10.1), Is.True);
                Assert.That(controller.PlaySfx("sfx_place_ok", 10.2), Is.True);
                Assert.That(controller.PlaySfx("sfx_build_start", 10.3), Is.False);
                Assert.That(controller.PlaySfx("sfx_move", 10.35), Is.False);
                Assert.That(controller.ActiveVoiceCount(10.35), Is.EqualTo(3));

                Assert.That(controller.PlaySfx("sfx_build_start", 10.55), Is.True);
                Assert.That(controller.ActiveVoiceCount(10.55), Is.EqualTo(3));
            }
        }

        /// <summary>Memory tracker measures decompressed SFX PCM bytes and ignores streaming music/ambience.</summary>
        [Test]
        public void MemoryTracker_ComputesBudgetCorrectly_AndStreamingCountsAsZero()
        {
            long oneSecondMono = AudioMemoryTracker.EstimateDecompressedBytes(44100, 1);
            Assert.That(oneSecondMono, Is.EqualTo(44100L * 2L));
            Assert.That(AudioMemoryTracker.IsWithinBudget(oneSecondMono, AudioConfig.Default.SfxMemoryBudgetBytes), Is.True);
            Assert.That(AudioMemoryTracker.IsWithinBudget(AudioConfig.Default.SfxMemoryBudgetBytes + 1, AudioConfig.Default.SfxMemoryBudgetBytes), Is.False);

            var settings = new SettingsModel(new InMemorySettingsStore());
            var resolver = new FakeClipResolver(allPlayable: true, sfxMemoryBytes: 512_000L);
            var backend = new RecordingAudioBackend();

            using (var controller = new AudioController(AudioConfig.Default, settings, resolver, backend))
            {
                controller.UpdateTimeOfDay(12, nearRiver: true);
                Assert.That(controller.LoadedSfxMemoryBytes, Is.EqualTo(0L));

                controller.PlaySfx("sfx_ui_tap", 1.0);
                controller.PlaySfx("sfx_ui_tap", 2.0);
                Assert.That(controller.LoadedSfxMemoryBytes, Is.EqualTo(512_000L));
            }
        }

        /// <summary>Deferred background music stays silent until scheduled, waits out the startup delay, and fades in smoothly.</summary>
        [Test]
        public void DeferredMusic_WaitsUntilScheduledThenDelaysAndFadesIn()
        {
            var settings = new SettingsModel(new InMemorySettingsStore());
            settings.SetMusicVolume(0.8f);
            var resolver = new FakeClipResolver(allPlayable: true);
            var backend = new RecordingAudioBackend();
            var config = new AudioConfig
            {
                MusicStartDelaySeconds = 4.0f,
                MusicFadeInSeconds = 3.0f,
            };

            using (var controller = new AudioController(config, settings, resolver, backend, deferMusicStart: true))
            {
                controller.UpdateTimeOfDay(12, nearRiver: false);
                controller.TickMusic(2.0, 12);
                Assert.That(backend.MusicPlayCalls, Is.Empty, "Music must stay silent while startup/welcome-back holds it");

                controller.ScheduleMusicStart(5.0);
                controller.TickMusic(8.5, 12);
                Assert.That(backend.MusicPlayCalls, Is.Empty, "Music must wait out the 4s delay after welcome-back closes");

                controller.TickMusic(9.0, 12);
                Assert.That(backend.MusicPlayCalls, Is.EqualTo(new[] { "music_day" }));
                Assert.That(backend.LastMusicVolume, Is.EqualTo(0f).Within(0.001f));

                controller.TickMusic(10.5, 12);
                Assert.That(backend.LastMusicVolume, Is.EqualTo(0.4f).Within(0.01f));

                controller.TickMusic(12.0, 12);
                Assert.That(backend.LastMusicVolume, Is.EqualTo(0.8f).Within(0.001f));
                Assert.That(backend.MusicPlayCalls.Count, Is.EqualTo(1));
            }
        }

        /// <summary>Proximity volume scale multiplies the effective sound volume for one-shot SFX.</summary>
        [Test]
        public void PlaySfx_AppliesVolumeScale()
        {
            var settings = new SettingsModel(new InMemorySettingsStore());
            settings.SetSoundVolume(0.5f);
            var resolver = new FakeClipResolver(allPlayable: true);
            var backend = new RecordingAudioBackend();

            using (var controller = new AudioController(new AudioConfig(), settings, resolver, backend))
            {
                Assert.That(controller.PlaySfx("sfx_axe_chop", 1.0, 0.4f), Is.True);
                Assert.That(backend.LastSfxVolume, Is.EqualTo(0.2f).Within(0.001f));
            }
        }

        /// <summary>Fake clip resolver for unit tests.</summary>
        private sealed class FakeClipResolver : IAudioClipResolver
        {
            /// <summary>Whether clips report playable.</summary>
            private readonly bool _allPlayable;

            /// <summary>Duration reported for SFX clips.</summary>
            private readonly double _sfxDuration;

            /// <summary>Memory bytes reported for SFX clips.</summary>
            private readonly long _sfxMemoryBytes;

            /// <summary>Creates a fake resolver.</summary>
            public FakeClipResolver(bool allPlayable, double sfxDuration = 0.25, long sfxMemoryBytes = 1024L)
            {
                _allPlayable = allPlayable;
                _sfxDuration = sfxDuration;
                _sfxMemoryBytes = sfxMemoryBytes;
            }

            /// <inheritdoc />
            public bool TryResolve(string soundId, out AudioClipInfo info)
            {
                if (!_allPlayable)
                {
                    info = AudioClipInfo.Silence(soundId);
                    return false;
                }

                bool streaming = soundId.StartsWith("music_", StringComparison.Ordinal)
                    || soundId.StartsWith("amb_", StringComparison.Ordinal);
                info = new AudioClipInfo(soundId, true, streaming ? 60.0 : _sfxDuration, streaming ? 0L : _sfxMemoryBytes, streaming);
                return true;
            }
        }

        /// <summary>Recording playback backend for unit tests.</summary>
        private sealed class RecordingAudioBackend : IAudioBackend
        {
            /// <summary>Music start/switch calls recorded in order.</summary>
            public List<string> MusicPlayCalls { get; } = new List<string>();

            /// <summary>SFX ids played in order.</summary>
            public List<string> SfxPlayed { get; } = new List<string>();

            /// <summary>Most recent music volume sent.</summary>
            public float LastMusicVolume { get; private set; }

            /// <summary>Most recent ambience volume sent.</summary>
            public float LastAmbienceVolume { get; private set; }

            /// <summary>Most recent SFX volume sent.</summary>
            public float LastSfxVolume { get; private set; }

            /// <inheritdoc />
            public void PlayMusic(string soundId, float volume)
            {
                MusicPlayCalls.Add(soundId);
                LastMusicVolume = volume;
            }

            /// <inheritdoc />
            public void SetMusicVolume(float volume) => LastMusicVolume = volume;

            /// <inheritdoc />
            public void PlayAmbience(string soundId, float volume) => LastAmbienceVolume = volume;

            /// <inheritdoc />
            public void PlayRiverAmbience(string? soundId, float volume) => LastAmbienceVolume = volume;

            /// <inheritdoc />
            public void SetAmbienceVolume(float volume) => LastAmbienceVolume = volume;

            /// <inheritdoc />
            public void PlaySfx(string soundId, float volume)
            {
                SfxPlayed.Add(soundId);
                LastSfxVolume = volume;
            }
        }
    }
}
