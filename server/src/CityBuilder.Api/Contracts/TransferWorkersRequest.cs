using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>The staffing changes proposed from one founding-city snapshot.</summary>
/// <param name="RequestId">The retry key.</param>
/// <param name="ExpectedStateVersion">The version of the snapshot the player used to plan the change.</param>
/// <param name="Assignments">The regular building jobs to change.</param>
/// <param name="Crews">The construction and upgrade crews to change.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public sealed record TransferWorkersRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] long ExpectedStateVersion,
    [property: JsonRequired] IReadOnlyList<WorkerAssignmentRequest?>? Assignments,
    [property: JsonRequired] IReadOnlyList<WorkerAssignmentRequest?>? Crews);
