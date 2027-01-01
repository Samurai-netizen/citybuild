namespace CityBuilder.Api.Contracts;

/// <summary>The city's authoritative discovery state for its map and office menu.</summary>
/// <param name="Discovered">Tiles the city permanently opened.</param>
/// <param name="Queue">The active tile followed by pending tiles in order.</param>
/// <param name="WorkDone">Worker-seconds already spent on the active tile.</param>
public sealed record SnapshotSurvey(IReadOnlyList<TileRequest> Discovered, IReadOnlyList<TileRequest> Queue, int WorkDone);
