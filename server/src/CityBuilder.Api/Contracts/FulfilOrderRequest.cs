using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/fulfil-order</c> (core-instructions/05-api-contract.md, M1-05): which order (its slot, <c>null</c> for
/// the caravan, and its number) and which Trading Post gives the goods. It has no price, goods, merchant, decoration, time or player field,
/// and a body that sends one is refused (400) instead of having it ignored. Every field is required; <c>slot</c> may be <c>null</c>.
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="BuildingId">The Trading Post whose store gives the goods, JSON <c>buildingId</c>.</param>
/// <param name="Slot">The board slot, from 0, JSON <c>slot</c>; <c>null</c> for the caravan in town.</param>
/// <param name="OrderNumber">The order's number as the snapshot shows it, JSON <c>orderNumber</c>.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record FulfilOrderRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] int BuildingId,
    [property: JsonRequired] int? Slot,
    [property: JsonRequired] long OrderNumber);
