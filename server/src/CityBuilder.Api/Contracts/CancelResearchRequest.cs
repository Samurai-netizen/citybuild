using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/cancel-research</c> (core-instructions/05-api-contract.md, M1-06): the research the player means to
/// cancel, nothing else (no refund amount: the server reads it from the content).
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="ResearchId">The research, JSON <c>researchId</c>: the running research's id.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record CancelResearchRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] string? ResearchId);
