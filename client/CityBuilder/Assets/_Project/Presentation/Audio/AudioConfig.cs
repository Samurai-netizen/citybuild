#nullable enable

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Configuration values for the client audio system (M1-08 part A): voice cap, memory budgets from <c>docs/assets/STYLE.md</c>,
    /// spatial radius and cooldown for production sounds, ambience mix scaling, and local-time hour boundaries for music bands.
    /// </summary>
    public sealed class AudioConfig
    {
        /// <summary>Default audio configuration matching <c>docs/assets/STYLE.md</c>.</summary>
        public static readonly AudioConfig Default = new AudioConfig();

        /// <summary>Maximum number of sound effects that may play simultaneously.</summary>
        public int MaxVoices { get; set; } = 8;

        /// <summary>Maximum decompressed memory budget for loaded non-streaming sound effects (16 MB, <c>STYLE.md</c>).</summary>
        public long SfxMemoryBudgetBytes { get; set; } = 16L * 1024L * 1024L;

        /// <summary>Maximum total audio file size on disk budget (30 MB, <c>STYLE.md</c>, decision 057).</summary>
        public long TotalAudioFileBudgetBytes { get; set; } = 30L * 1024L * 1024L;

        /// <summary>Maximum distance in tiles from the camera focus for ambient production cycle sounds.</summary>
        public float ProductionSoundRadiusTiles { get; set; } = 4.5f;

        /// <summary>Camera distance (world units) at or below which zoomed-in proximity volume reaches full strength.</summary>
        public float ProductionSoundMinCameraDistance { get; set; } = 3.0f;

        /// <summary>Camera distance (world units) at or above which ambient building sounds are silent.</summary>
        public float ProductionSoundMaxCameraDistance { get; set; } = 10.0f;

        /// <summary>Minimum delay in seconds between automatic production cycle sound triggers.</summary>
        public float ProductionSoundCooldownSeconds { get; set; } = 2.0f;

        /// <summary>Delay in seconds after closing the welcome-back screen (or entering the city) before background music starts.</summary>
        public float MusicStartDelaySeconds { get; set; } = 4.0f;

        /// <summary>Duration in seconds of the background music fade-in when playback begins.</summary>
        public float MusicFadeInSeconds { get; set; } = 3.0f;

        /// <summary>Relative volume multiplier applied to ambience channels under the music volume control.</summary>
        public float AmbienceVolumeScale { get; set; } = 0.65f;

        /// <summary>Local hour (inclusive, 0..23) when daytime music and ambience begin.</summary>
        public int DayStartHour { get; set; } = 6;

        /// <summary>Local hour (inclusive, 0..23) when evening music begins.</summary>
        public int EveningStartHour { get; set; } = 18;

        /// <summary>Local hour (inclusive, 0..23) when night music and ambience begin.</summary>
        public int NightStartHour { get; set; } = 21;
    }
}
