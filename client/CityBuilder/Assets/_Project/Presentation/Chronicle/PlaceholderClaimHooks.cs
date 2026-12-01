using CityBuilder.Client.Core;
using CityBuilder.Simulation;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// The claim moment's placeholders (M1-04): each call writes one debug line and plays nothing, until M1-08 brings the effect and the sound
    /// (asset request AR-M1-04 lists what they need).
    /// </summary>
    public sealed class PlaceholderClaimHooks : IClaimMomentHooks
    {
        /// <inheritdoc/>
        public void PlayEffect(GoalId goal)
        {
            ClientLog.Debug("Chronicle: claim effect for " + goal.Value + " (placeholder until M1-08).");
        }

        /// <inheritdoc/>
        public void PlaySound(GoalId goal)
        {
            ClientLog.Debug("Chronicle: claim sound for " + goal.Value + " (placeholder until M1-08).");
        }
    }
}
