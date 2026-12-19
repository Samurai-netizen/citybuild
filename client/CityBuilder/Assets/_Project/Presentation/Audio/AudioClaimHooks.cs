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

        /// <summary>Optional visual effect callback invoked when a goal reward is claimed (M1-08 part B).</summary>
        private readonly Action<GoalId>? _onEffect;

        /// <summary>Creates claim hooks backed by <paramref name="playSound"/> and optional visual effect callback.</summary>
        /// <param name="playSound">Callback invoked with the canonical reward claim sound id.</param>
        /// <param name="onEffect">Optional callback invoked for visual celebration moments.</param>
        public AudioClaimHooks(Action<string> playSound, Action<GoalId>? onEffect = null)
        {
            _playSound = playSound ?? throw new ArgumentNullException(nameof(playSound));
            _onEffect = onEffect;
        }

        /// <inheritdoc />
        public void PlayEffect(GoalId goal)
        {
            _onEffect?.Invoke(goal);
        }

        /// <inheritdoc />
        public void PlaySound(GoalId goal)
        {
            _playSound(SoundMap.ForEvent(AudioEventKind.RewardClaimed));
        }
    }
}
