using CityBuilder.Simulation;
using CityBuilder.Simulation.Settlement;

namespace CityBuilder.Application.Cities;

/// <summary>
/// What an advance, or a whole settlement, did to the city's totals per item (<c>core-instructions/04-simulation-model.md</c>, sections 10 and
/// 11): produced, consumed by recipes or upkeep, delivered to projects, and refunded by upgrades a delivery started. Goods moved between stores change no total, so
/// they are not here. The ledger writes one row per item and kind from it (<see cref="LedgerWriter.AddSettlement"/>). Immutable.
/// </summary>
/// <param name="Produced">The outputs of the cycles that completed, per item.</param>
/// <param name="Consumed">The inputs of the cycles that started, per item.</param>
/// <param name="UpkeepConsumed">Whole pantry units opened, per item.</param>
/// <param name="Delivered">The goods walkers handed to projects, per item.</param>
/// <param name="Refunded">The inputs given back when an upgrade started at its last delivery, per item.</param>
internal sealed record SettlementTotals(
    IReadOnlyDictionary<ItemId, long> Produced,
    IReadOnlyDictionary<ItemId, long> Consumed,
    IReadOnlyDictionary<ItemId, long> UpkeepConsumed,
    IReadOnlyDictionary<ItemId, long> Delivered,
    IReadOnlyDictionary<ItemId, long> Refunded)
{
    /// <summary>The totals of one engine report.</summary>
    /// <param name="report">The report of an advance.</param>
    /// <returns>The advance’s production, consumption, delivery and refund quantities.</returns>
    public static SettlementTotals Of(SettlementReport report) =>
        new(report.Produced, report.Consumed, report.UpkeepConsumed, report.Delivered, report.Refunded);
}
