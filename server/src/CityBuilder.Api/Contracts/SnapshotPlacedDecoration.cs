namespace CityBuilder.Api.Contracts;

/// <summary>One decoration standing on the map, in the <c>placedDecorations</c> list of a <see cref="SnapshotCity"/> (M1-06).</summary>
/// <param name="Id">The decoration's content id, JSON <c>id</c>.</param>
/// <param name="X">The tile column, JSON <c>x</c>.</param>
/// <param name="Y">The tile row, JSON <c>y</c>.</param>
public sealed record SnapshotPlacedDecoration(string Id, int X, int Y);
