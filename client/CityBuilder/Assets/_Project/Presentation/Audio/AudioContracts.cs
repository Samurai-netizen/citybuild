#nullable enable

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>Metadata describing a resolved audio clip (M1-08 part A).</summary>
    public readonly struct AudioClipInfo
    {
        /// <summary>Creates clip metadata.</summary>
        /// <param name="id">Canonical audio clip identifier.</param>
        /// <param name="isPlayable">Whether a playable audio source exists for this clip.</param>
        /// <param name="durationSeconds">Clip duration in seconds.</param>
        /// <param name="memoryBytes">Estimated decompressed memory usage in bytes (0 for streaming clips).</param>
        /// <param name="isStreaming">Whether the clip streams from disk rather than residing in RAM.</param>
        public AudioClipInfo(string id, bool isPlayable, double durationSeconds, long memoryBytes, bool isStreaming)
        {
            Id = id;
            IsPlayable = isPlayable;
            DurationSeconds = durationSeconds;
            MemoryBytes = memoryBytes;
            IsStreaming = isStreaming;
        }

        /// <summary>Canonical audio clip identifier.</summary>
        public string Id { get; }

        /// <summary>Whether a playable clip was resolved (false for silence).</summary>
        public bool IsPlayable { get; }

        /// <summary>Clip duration in seconds.</summary>
        public double DurationSeconds { get; }

        /// <summary>Estimated decompressed RAM usage in bytes (0 when streaming).</summary>
        public long MemoryBytes { get; }

        /// <summary>Whether the clip streams from disk.</summary>
        public bool IsStreaming { get; }

        /// <summary>Returns metadata representing silence for a missing clip.</summary>
        /// <param name="id">The missing clip identifier.</param>
        public static AudioClipInfo Silence(string id) => new AudioClipInfo(id, false, 0.0, 0L, false);
    }

    /// <summary>Resolves final audio clips by canonical <c>AR-M1-08</c> identifier.</summary>
    public interface IAudioClipResolver
    {
        /// <summary>Attempts to resolve the final clip for <paramref name="soundId"/>.</summary>
        /// <param name="soundId">The canonical sound identifier.</param>
        /// <param name="info">Resolved metadata when found.</param>
        /// <returns>True when the final clip exists; false when missing.</returns>
        bool TryResolve(string soundId, out AudioClipInfo info);
    }

    /// <summary>Supplies fallback audio metadata when a final clip is not yet delivered (<c>27-asset-pipeline.md</c>).</summary>
    public interface IPlaceholderAudioProvider
    {
        /// <summary>Attempts to resolve a placeholder for a missing final <paramref name="soundId"/>.</summary>
        /// <param name="soundId">The missing canonical sound identifier.</param>
        /// <param name="info">Placeholder metadata when available.</param>
        /// <returns>True when a playable placeholder is supplied; false for silence.</returns>
        bool TryGetPlaceholder(string soundId, out AudioClipInfo info);
    }

    /// <summary>Silence-only placeholder provider used by default in unit tests.</summary>
    public sealed class SilentPlaceholderAudioProvider : IPlaceholderAudioProvider
    {
        /// <summary>Shared stateless instance.</summary>
        public static readonly SilentPlaceholderAudioProvider Instance = new SilentPlaceholderAudioProvider();

        /// <inheritdoc />
        public bool TryGetPlaceholder(string soundId, out AudioClipInfo info)
        {
            info = AudioClipInfo.Silence(soundId);
            return false;
        }
    }

    /// <summary>Playback sink driven by <see cref="AudioController"/> (faked in unit tests, backed by <c>AudioSource</c> in Unity).</summary>
    public interface IAudioBackend
    {
        /// <summary>Starts or switches the looping music track.</summary>
        /// <param name="soundId">Canonical music track identifier.</param>
        /// <param name="volume">Effective music volume in [0, 1].</param>
        void PlayMusic(string soundId, float volume);

        /// <summary>Updates the active music channel volume without restarting playback.</summary>
        /// <param name="volume">Effective music volume in [0, 1].</param>
        void SetMusicVolume(float volume);

        /// <summary>Starts or switches the primary time-of-day ambience loop.</summary>
        /// <param name="soundId">Canonical ambience clip identifier.</param>
        /// <param name="volume">Effective ambience volume in [0, 1].</param>
        void PlayAmbience(string soundId, float volume);

        /// <summary>Starts or stops the secondary river ambience loop.</summary>
        /// <param name="soundId">Canonical river ambience clip identifier, or null to stop.</param>
        /// <param name="volume">Effective river ambience volume in [0, 1].</param>
        void PlayRiverAmbience(string? soundId, float volume);

        /// <summary>Updates ambience channel volumes without restarting playback.</summary>
        /// <param name="volume">Effective ambience volume in [0, 1].</param>
        void SetAmbienceVolume(float volume);

        /// <summary>Plays a one-shot sound effect at <paramref name="volume"/>.</summary>
        /// <param name="soundId">Canonical sound effect identifier.</param>
        /// <param name="volume">Effective SFX volume in [0, 1].</param>
        void PlaySfx(string soundId, float volume);
    }
}
