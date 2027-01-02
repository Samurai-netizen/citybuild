namespace CityBuilder.Api.Contracts;

/// <summary>The form of the existing Hall and its current eligibility for transformation.</summary>
/// <param name="BuildingId">The persistent building id shared by both forms.</param>
/// <param name="Form">Camp or Permanent.</param>
/// <param name="CanTransform">Whether the permanent form can be chosen now.</param>
public sealed record SnapshotFoundingHall(
    int BuildingId,
    string Form,
    bool CanTransform);
