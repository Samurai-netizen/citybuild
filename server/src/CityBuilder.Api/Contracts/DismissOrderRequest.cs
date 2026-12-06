using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/dismiss-order</c> (core-instructions/05-api-contract.md, M1-05): which board order, by slot and number.
/// The caravan can't be dismissed, so <c>slot</c> is a number; a body with an unknown property is refused (400) instead of having it ignored.
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="Slot">The board slot, from 0, JSON <c>slot</c>.</param>
/// <param name="OrderNumber">The order's number as the snapshot shows it, JSON <c>orderNumber</c>.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record DismissOrderRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] int Slot,
    [property: JsonRequired] long OrderNumber);
