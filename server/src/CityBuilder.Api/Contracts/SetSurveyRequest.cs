using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>The ordered tile selection for the acting player's survey office.</summary>
/// <param name="RequestId">The retry key.</param>
/// <param name="BuildingId">The survey office id.</param>
/// <param name="Tiles">The replacement tile list, or empty to clear the queue.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record SetSurveyRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] int BuildingId,
    [property: JsonRequired] IReadOnlyList<TileRequest?>? Tiles);
