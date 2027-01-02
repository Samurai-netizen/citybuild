using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>The player's choice to make the existing Hall permanent.</summary>
/// <param name="RequestId">The retry key, with the Hall resolved from the acting city.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record TransformTownHallRequest([property: JsonRequired] Guid RequestId);
