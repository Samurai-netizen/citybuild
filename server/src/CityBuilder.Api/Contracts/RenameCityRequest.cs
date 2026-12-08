using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// The body of <c>POST /api/v1/commands/rename-city</c> (core-instructions/05-api-contract.md, M1-06): the new name, nothing else. An unknown
/// property is refused (400); a missing or null <c>name</c> too.
/// </summary>
/// <param name="RequestId">The command's id, JSON <c>requestId</c>: a UUID the client made and reuses on every retry.</param>
/// <param name="Name">The new name, JSON <c>name</c>, as typed: nothing is trimmed.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record RenameCityRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] string? Name);
