using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>One target in a workforce batch. The server resolves the building and computes its staffing limits.</summary>
/// <param name="BuildingId">The building or project id in the caller's city.</param>
/// <param name="Workers">The desired absolute count, with zero releasing the job's residents.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record WorkerAssignmentRequest(
    [property: JsonRequired] int BuildingId,
    [property: JsonRequired] int Workers);
