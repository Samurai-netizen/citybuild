using CityBuilder.Simulation;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// What happens on the screen and in the ears when a goal's reward is claimed (M1-04): the effect and the sound. M1-04 ships placeholders
    /// (<see cref="PlaceholderClaimHooks"/>); M1-08 plugs in the real effect and sound behind the same two calls.
    /// </summary>
    public interface IClaimMomentHooks
    {
        /// <summary>Plays the claim's effect for <paramref name="goal"/>.</summary>
        /// <param name="goal">The goal whose reward was claimed.</param>
        void PlayEffect(GoalId goal);

        /// <summary>Plays the claim's sound for <paramref name="goal"/>.</summary>
        /// <param name="goal">The goal whose reward was claimed.</param>
        void PlaySound(GoalId goal);
    }
}
