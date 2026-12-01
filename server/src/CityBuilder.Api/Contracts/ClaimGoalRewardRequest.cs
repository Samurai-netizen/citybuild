using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/claim-goal-reward</c> (core-instructions/05-api-contract.md, M1-04): which goal, nothing else. It has
/// no coins, decoration, chapter, time or player field, and a body that sends one is refused (400) instead of having it ignored, so a client
/// can't believe it set its reward. Every field is required. A number sent for <c>goalId</c> is refused by the binding, as any value that
/// isn't a JSON string.
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="GoalId">The goal to claim, JSON <c>goalId</c>, for example <c>c1_cottage</c>.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record ClaimGoalRewardRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] string? GoalId);
