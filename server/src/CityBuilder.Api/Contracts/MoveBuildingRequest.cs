using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/move-building</c> (core-instructions/05-api-contract.md, M1-06): which building and its new tile, nothing
/// else (no cost: moving is free). An unknown property, a missing field or a value of the wrong type is refused (400).
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="BuildingId">The building, JSON <c>buildingId</c>: its <c>id</c> in the snapshot.</param>
/// <param name="X">The new tile's column, JSON <c>x</c>.</param>
/// <param name="Y">The new tile's row, JSON <c>y</c>.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record MoveBuildingRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] int BuildingId,
    [property: JsonRequired] int X,
    [property: JsonRequired] int Y);
