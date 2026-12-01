#nullable enable
using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// The Chronicle's one player rule (<c>04</c> sections 8 and 20, M1-04): claiming a completed goal's reward, its coins into the purse and
    /// its decoration into the city's owned decorations, once.
    /// </summary>
    public static class GoalRules
    {
        /// <summary>Claims the reward of a completed goal (not implemented yet: the red step).</summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="goalId">The goal.</param>
        /// <returns>The result.</returns>
        public static MutationResult ClaimGoalReward(CityState city, GameContent content, GoalId goalId)
        {
            if (city is null || content is null)
            {
                throw new ArgumentNullException(city is null ? nameof(city) : nameof(content));
            }

            return MutationResult.Ok;
        }
    }
}
