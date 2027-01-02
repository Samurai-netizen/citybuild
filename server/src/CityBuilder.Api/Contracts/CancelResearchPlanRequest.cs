using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>Confirmation to cancel both funded research projects in a dependent pair.</summary>
/// <param name="RequestId">The retry key.</param>
/// <param name="ResearchId">The active node id.</param>
/// <param name="PreparedResearchId">The dependent prepared node id.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CancelResearchPlanRequest(
    [property: JsonRequired] Guid RequestId,
    [property: JsonRequired] string? ResearchId,
    [property: JsonRequired] string? PreparedResearchId);
