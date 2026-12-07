#nullable enable

namespace CityBuilder.Simulation.Content
{
    /// <summary>The amount range of one good in an order tier (M1-05, <c>29</c> → Merchant orders).</summary>
    public sealed class OrderAmount
    {
        /// <summary>Creates the entry from values the shape phase has read.</summary>
        internal OrderAmount(ItemId item, ValueRange range)
        {
            Item = item;
            Range = range;
        }

        /// <summary>The good.</summary>
        public ItemId Item { get; }

        /// <summary>How much of it one order asks for, before the caravan's factor and the store cap.</summary>
        public ValueRange Range { get; }
    }
}
