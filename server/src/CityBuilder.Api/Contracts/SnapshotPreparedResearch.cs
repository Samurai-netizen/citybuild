namespace CityBuilder.Api.Contracts;

/// <summary>The paid research project that waits for the active slot even if all goods have arrived.</summary>
/// <param name="Id">The prepared research id.</param>
/// <param name="Needs">The remaining delivery quantities by item id.</param>
public sealed record SnapshotPreparedResearch(
    string Id,
    IReadOnlyDictionary<string, long> Needs);
