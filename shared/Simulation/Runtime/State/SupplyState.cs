#nullable enable
using System;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>The founding hall's delivered stock reserved for city upkeep.</summary>
    public sealed class SupplyState
    {
        /// <summary>The number of delivered timber units awaiting consumption.</summary>
        public long TimberStock { get; private set; }

        /// <summary>The number of delivered bread units awaiting consumption.</summary>
        public long BreadStock { get; private set; }

        /// <summary>Returns the stored quantity of a good reserved for upkeep. An unrelated good has no pantry stock.</summary>
        public long StockOf(UpkeepDefinition rules, ItemId item) =>
            item == rules.Timber ? TimberStock : item == rules.Bread ? BreadStock : 0;

        /// <summary>Receives a known supply good up to the current hall capacity. The caller keeps goods that do not fit.</summary>
        internal long Receive(UpkeepDefinition rules, ItemId item, long capacity, long offered)
        {
            long stored = StockOf(rules, item);
            long accepted = Math.Min(offered, Math.Max(0, capacity - stored));
            if (item == rules.Timber)
            {
                TimberStock = checked(stored + accepted);
            }
            else
            {
                BreadStock = checked(stored + accepted);
            }

            return accepted;
        }
    }
}
