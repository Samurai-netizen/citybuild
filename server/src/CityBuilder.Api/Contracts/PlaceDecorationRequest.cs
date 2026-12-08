using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/place-decoration</c> (core-instructions/05-api-contract.md, M1-06): which owned decoration and its
/// tile, nothing else (no count: the server knows what the city owns).
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="DecorationId">The decoration, JSON <c>decorationId</c>: a content id.</param>
/// <param name="X">The tile's column, JSON <c>x</c>.</param>
/// <param name="Y">The tile's row, JSON <c>y</c>.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record PlaceDecorationRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] string? DecorationId,
    [property: JsonRequired] int X,
    [property: JsonRequired] int Y);
