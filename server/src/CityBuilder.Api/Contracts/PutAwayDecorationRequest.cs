using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/put-away-decoration</c> (core-instructions/05-api-contract.md, M1-06): the tile of the decoration to
/// put away, nothing else.
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="X">The decoration's tile column, JSON <c>x</c>.</param>
/// <param name="Y">The decoration's tile row, JSON <c>y</c>.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record PutAwayDecorationRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] int X,
    [property: JsonRequired] int Y);
