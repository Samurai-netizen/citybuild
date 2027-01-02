namespace CityBuilder.Api.Contracts;

/// <summary>The exact work state for one building under the founding rules.</summary>
/// <param name="BuildingId">The building id the work belongs to.</param>
/// <param name="Crew">The number of residents on its construction or upgrade.</param>
/// <param name="WorkRemaining">Exact construction work units at the segment start, or zero outside a project.</param>
/// <param name="SegmentStartedAt">City-clock second when the crew segment started, or zero when no segment is active.</param>
/// <param name="WorkPerSecond">Current exact construction work units per second, or zero while waiting.</param>
/// <param name="CycleSpeedPermille">Current production speed in thousandths of normal.</param>
/// <param name="LaborRemainingFraction">Fractional labor remaining at the production segment start, in thousandths of a worker-second.</param>
/// <param name="ShortageSpeedPermille">The building type’s production or research speed while there is a shortage.</param>
/// <param name="ProjectStall">MissingGoods or NoCrew when a project cannot run.</param>
public sealed record SnapshotFoundingWork(
    int BuildingId,
    int Crew,
    long WorkRemaining,
    long SegmentStartedAt,
    long WorkPerSecond,
    int CycleSpeedPermille,
    long LaborRemainingFraction,
    int ShortageSpeedPermille,
    string? ProjectStall);
