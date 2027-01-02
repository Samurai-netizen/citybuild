namespace CityBuilder.Api.Contracts;

/// <summary>A good’s available stock, coverage, demand and cumulative movements in the city pantry.</summary>
/// <param name="Stock">Whole unopened units of stock.</param>
/// <param name="Capacity">Maximum unopened stock at the current Hall level.</param>
/// <param name="Coverage">Paid resident-seconds remaining.</param>
/// <param name="Residents">Residents covered by the pantry every active second for this good.</param>
/// <param name="Shortage">Whether positive demand is uncovered after grace.</param>
/// <param name="Delivered">Whole units delivered to the pantry since founding.</param>
/// <param name="Consumed">Whole units consumed from the pantry since founding.</param>
public sealed record SnapshotPantryGood(
    long Stock,
    long Capacity,
    long Coverage,
    long Residents,
    bool Shortage,
    long Delivered,
    long Consumed);
