#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>Calculates estimated decompressed memory for loaded audio clips against the budget in <c>docs/assets/STYLE.md</c>.</summary>
    public static class AudioMemoryTracker
    {
        /// <summary>Estimates decompressed memory in bytes for an uncompressed Unity audio clip (float PCM samples).</summary>
        /// <param name="samples">Number of samples per channel.</param>
        /// <param name="channels">Number of audio channels.</param>
        public static long EstimateDecompressedBytes(int samples, int channels)
        {
            throw new NotImplementedException();
        }

        /// <summary>Returns whether <paramref name="totalBytes"/> fits within <paramref name="budgetBytes"/>.</summary>
        /// <param name="totalBytes">Total measured SFX memory bytes.</param>
        /// <param name="budgetBytes">Maximum allowed bytes.</param>
        public static bool IsWithinBudget(long totalBytes, long budgetBytes)
        {
            throw new NotImplementedException();
        }
    }
}
