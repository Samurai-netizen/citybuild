namespace CityBuilder.Api.Contracts;

/// <summary>Disjoint roles in the shared resident workforce.</summary>
/// <param name="Production">Regular building jobs other than research, surveying or courier work.</param>
/// <param name="Research">Residents assigned to the Scriptorium.</param>
/// <param name="Survey">Residents assigned to survey work.</param>
/// <param name="Couriers">Residents assigned as station couriers.</param>
/// <param name="Construction">Residents assigned to construction or upgrade projects.</param>
/// <param name="OnTrips">Residents on manual trips.</param>
/// <param name="Free">Residents without an assignment.</param>
public sealed record SnapshotFoundingLabor(
    long Production,
    long Research,
    long Survey,
    long Couriers,
    long Construction,
    int OnTrips,
    long Free);
