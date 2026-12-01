using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.ClaimGoalReward;

/// <summary>Claims a completed goal's reward (M1-04; the red step: not built yet).</summary>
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

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <inheritdoc />
    public string? ValidateShape() => null;

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => MutationResult.Ok;

    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => null;
}
