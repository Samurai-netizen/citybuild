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
        /// <summary>
        /// Claims a completed goal's reward at the clock: its coins into the purse and one of its decoration into the owned decorations
        /// (<c>04</c> sections 8 and 20). A goal of any chapter can be claimed once it is completed; chapters open on completion, not on claim
        /// (M1-04 decision 3), and the epilogue opens at the Charter. The coins are named as refunded currency so the ledger writes them
        /// as a gain (<c>REWARD_GOAL</c>); they are no
        /// production and count toward no goal.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="goalId">The goal.</param>
        /// <returns>
        /// Ok with the coins as refunded, or the first failed check: <see cref="MutationErrorCode.UnknownGoal"/> (no goal of the content has the
        /// id), <see cref="MutationErrorCode.GoalNotCompleted"/>, <see cref="MutationErrorCode.GoalAlreadyClaimed"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult ClaimGoalReward(CityState city, GameContent content, GoalId goalId)
        {
            if (city is null || content is null)
            {
                throw new ArgumentNullException(city is null ? nameof(city) : nameof(content));
            }

            if (!content.TryGetGoal(goalId, out GoalDefinition? goal))
            {
                return MutationResult.Rejected(MutationErrorCode.UnknownGoal);
            }

            if (!city.Chronicle.TryGetGoal(goalId, out GoalRecord? record))
            {
                return MutationResult.Rejected(MutationErrorCode.GoalNotCompleted);
            }

            if (record.ClaimedAt.HasValue)
            {
                return MutationResult.Rejected(MutationErrorCode.GoalAlreadyClaimed);
            }

            record.Claim(city.Clock);
            city.AddToPurse(goal.Coins);
            if (goal.Decoration.HasValue)
            {
                city.AddDecoration(goal.Decoration.Value);
            }

            return MutationResult.Applied(Costs.AsSpent(content, 0), Costs.AsSpent(content, goal.Coins));
        }
    }
}
