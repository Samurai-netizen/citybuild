using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/demolish-building</c> (core-instructions/05-api-contract.md, M1-06): which building and whether the
/// player confirmed losing the goods inside. No refund amount: the server reads it from the content. Every field is required, so a missing
/// <c>confirmLoss</c> never reads as a choice.
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="BuildingId">The building, JSON <c>buildingId</c>: its <c>id</c> in the snapshot.</param>
/// <param name="ConfirmLoss">JSON <c>confirmLoss</c>: <c>true</c> when the player confirmed that the goods inside are lost.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record DemolishBuildingRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] int BuildingId,
    [property: JsonRequired] bool ConfirmLoss);
