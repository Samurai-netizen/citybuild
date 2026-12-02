#nullable enable
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// The order board's events inside <see cref="Simulator.Advance"/> (M1-05, <c>04</c> section 21): the board opens at the second the
    /// city's first order building is finished, an empty slot refills at its second, and a caravan arrives at its second.
    /// </summary>
    internal sealed class OrderBoardSource : IEventSource
    {
        /// <inheritdoc />
        public long? NextDueAt(CityState city) => null;

        /// <inheritdoc />
        public void CompleteDue(CityState city, GameContent content, long time, SettlementReportBuilder report)
        {
        }
    }
}
