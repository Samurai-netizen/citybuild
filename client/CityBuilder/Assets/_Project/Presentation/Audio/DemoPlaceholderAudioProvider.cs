#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Temporary runtime placeholder provider backed solely by the owner-supplied <c>UI_sounds_demo</c> clips
    /// staged under <c>Resources/Audio/Placeholders/</c> (M1-08 part A). Generates no procedural audio: any
    /// undelivered sound without a matching demo clip returns silence until the full <c>AR-M1-08</c> pack arrives.
    /// </summary>
    public sealed class DemoPlaceholderAudioProvider : IPlaceholderAudioProvider
    {
        /// <summary>Resources path prefix for temporary owner-supplied placeholder audio.</summary>
        private const string PlaceholderFolder = "Audio/Placeholders/";

        /// <summary>Maps canonical <c>AR-M1-08</c> sound ids to temporary demo placeholder file names.</summary>
        private static readonly Dictionary<string, string> PlaceholderMap = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["music_day"] = "demo_music_pipes",
            ["music_day_b"] = "demo_music_pipes",
            ["music_evening"] = "demo_music_harp",
            ["music_night"] = "demo_music_harp",
            ["sfx_ui_tap"] = "ui_tap-1",
            ["sfx_ui_open"] = "ui_tap-2",
            ["sfx_ui_close"] = "ui_tap-3",
            ["sfx_ui_tab"] = "ui_tap-4",
            ["sfx_ui_toggle"] = "ui_tap-2",
            ["sfx_place_ok"] = "ui_tap-1",
            ["sfx_road_place"] = "ui_tap-3",
            ["sfx_bridge_place"] = "ui_tap-3",
            ["sfx_deco_place"] = "ui_tap-4",
            ["sfx_worker_assign"] = "ui_tap-1",
            ["sfx_worker_remove"] = "ui_tap-2",
            ["sfx_move"] = "ui_tap-3",
            ["sfx_courier_go"] = "ui_tap-4",
            ["sfx_courier_wake"] = "ui_tap-1",
            ["sfx_build_start"] = "build_loop",
            ["sfx_demolish"] = "build_loop",
            ["sfx_axe_chop"] = "build_loop",
            ["sfx_saw"] = "build_loop",
            ["sfx_quarry_hit"] = "build_loop",
            ["sfx_stone_chisel"] = "build_loop",
            ["sfx_windmill_creak"] = "build_loop",
            ["sfx_bakery_oven"] = "build_loop",
            ["sfx_farm_rustle"] = "build_loop",
        };

        /// <summary>Cached loaded placeholder clips keyed by demo file name (null when missing).</summary>
        private readonly Dictionary<string, AudioClip?> _clips = new Dictionary<string, AudioClip?>(StringComparer.Ordinal);

        /// <inheritdoc />
        public bool TryGetPlaceholder(string soundId, out AudioClipInfo info)
        {
            AudioClip? clip = TryGetClip(soundId);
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

        /// <summary>Loads and caches the temporary demo <see cref="AudioClip"/> mapped to <paramref name="soundId"/>, or null for silence.</summary>
        /// <param name="soundId">Canonical <c>AR-M1-08</c> sound identifier.</param>
        public AudioClip? TryGetClip(string soundId)
        {
            if (!PlaceholderMap.TryGetValue(soundId, out string? demoName))
            {
                return null;
            }

            if (_clips.TryGetValue(demoName, out AudioClip? cached))
            {
                return cached;
            }

            AudioClip? loaded = Resources.Load<AudioClip>(PlaceholderFolder + demoName);
            _clips[demoName] = loaded;
            return loaded;
        }
    }
}
