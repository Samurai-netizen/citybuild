using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>The required intent fields of <c>POST /api/v1/commands/set-stockpile</c> (CR-0028).</summary>
/// <param name="RequestId">The UUID the client makes and reuses on retries.</param>
/// <param name="BuildingId">The Trading Post's id in the city snapshot.</param>
/// <param name="Stockpile">Whether ordinary sales wait for full input stock.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record SetStockpileRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] int BuildingId,
    [property: JsonRequired] bool Stockpile);
