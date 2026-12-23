using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>The confirmed restart of the authenticated player's town.</summary>
/// <param name="RequestId">The UUID reused whenever this restart is retried.</param>
/// <param name="Confirm">Must be true to clear the town's progression.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record RestartCityRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] bool Confirm);
