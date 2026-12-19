#nullable enable

using System;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Simulation;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Connects Chronicle reward claims to the audio system (M1-08 part A), replacing <see cref="PlaceholderClaimHooks"/>.
    /// Visual claim moments attach in Part B.
    /// </summary>
    public sealed class AudioClaimHooks : IClaimMomentHooks
    {
        /// <summary>Callback invoked with the canonical sound id to play.</summary>
        private readonly Action<string> _playSound;

        /// <summary>Creates claim hooks backed by <paramref name="playSound"/>.</summary>
        /// <param name="playSound">Callback invoked with the canonical reward claim sound id.</param>
        public AudioClaimHooks(Action<string> playSound)
        {
            _playSound = playSound ?? throw new ArgumentNullException(nameof(playSound));
        }

        /// <inheritdoc />
        public void PlayEffect(GoalId goal)
        {
            // Visual celebration moments are wired in M1-08 Part B.
        }

        /// <inheritdoc />
        public void PlaySound(GoalId goal)
        {
            _playSound(SoundMap.ForEvent(AudioEventKind.RewardClaimed));
        }
    }
}
