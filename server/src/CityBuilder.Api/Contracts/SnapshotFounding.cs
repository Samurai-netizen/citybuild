namespace CityBuilder.Api.Contracts;

/// <summary>The workforce, buildings and pantry state of a city running a founding catalog.</summary>
/// <param name="Hall">The existing Hall and its available form change, or null before placement.</param>
/// <param name="Cottages">Placed cottages, including construction sites.</param>
/// <param name="CottageLimit">The cottage cap at the completed Hall level, or zero before founding.</param>
/// <param name="CrewLimit">The current staffing cap for each individual construction project.</param>
/// <param name="CrewWorkScale">Exact work units per worker-second of construction labor.</param>
/// <param name="Labor">Separate counts for each type of job.</param>
/// <param name="Work">Exact project work and building production speed in building id order.</param>
/// <param name="GraceSecondsRemaining">Active seconds left before the pantry starts covering demand.</param>
/// <param name="Supplies">Supply figures by item id.</param>
public sealed record SnapshotFounding(
    SnapshotFoundingHall? Hall,
    int Cottages,
    int CottageLimit,
    int CrewLimit,
    long CrewWorkScale,
    SnapshotFoundingLabor Labor,
    IReadOnlyList<SnapshotFoundingWork> Work,
    long GraceSecondsRemaining,
    IReadOnlyDictionary<string, SnapshotPantryGood> Supplies);
