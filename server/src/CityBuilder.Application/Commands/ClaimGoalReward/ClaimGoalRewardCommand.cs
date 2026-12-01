using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.ClaimGoalReward;

/// <summary>
/// Claims the reward of a completed Chronicle goal in the acting player's city (<c>core-instructions/05-api-contract.md</c>,
/// <c>POST /api/v1/commands/claim-goal-reward</c>; the rule is <see cref="GoalRules.ClaimGoalReward"/>, <c>04</c> sections 8 and 20, M1-04).
/// It pays nothing; the goal's coins go into the purse under <c>REWARD_GOAL</c>, once, and its decoration into the owned decorations. The
/// data is the goal's id and nothing else: the reward and whether the goal is completed come from the content and the city.
/// <see cref="CommandPipeline"/> runs it.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="GoalId">The goal, a goal id of the content.</param>
public sealed record ClaimGoalRewardCommand(Guid RequestId, string GoalId) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "claim-goal-reward";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <summary><c>REWARD_GOAL</c>: the rule names the reward's coins as refunded, which the ledger writes as a gain.</summary>
    public LedgerReason? RefundReason => LedgerReason.RewardGoal;

    /// <summary>
    /// Refuses a goal id that can't be a content id (<see cref="ContentIds"/>: blank, a number, too long, other characters), which no content
    /// could make valid, so such a request never locks or settles the city (owner directive OD-13; M1-04 decision 1). An id of the right form
    /// is a question for the content and the city: <c>UNKNOWN_GOAL</c>, <c>GOAL_NOT_COMPLETED</c> and <c>GOAL_ALREADY_CLAIMED</c> are the rule's.
    /// </summary>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateShape() =>
        ContentIds.IsValid(GoalId) ? null : "goalId must be a content id: " + ContentIds.FormatDescription + ".";

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) =>
        GoalRules.ClaimGoalReward(city, content, new GoalId(GoalId));

    /// <summary>The goal, when the content has it.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.Goal(content, GoalId);
}
