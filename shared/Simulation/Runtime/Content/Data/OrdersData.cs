#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// The merchant orders and the daily caravan as the content file writes them (M1-05, <c>core-instructions/29-era1-chronicle.md</c> →
    /// Merchant orders and the caravan, <c>04</c> section 21): the building whose store fills orders, the board's slots, the day the caravan
    /// keeps, the reference prices, the merchants, the tiers by chapter and the caravan. Only <see cref="GameContentFactory"/> reads it.
    /// </summary>
    public sealed class OrdersData
    {
        /// <summary>The building type whose store fills orders and whose first finished one opens the board, for example <c>trading_post</c>.</summary>
        public string? Building { get; set; }

        /// <summary>How many orders the board shows at once (3 in Era I).</summary>
        public int? Slots { get; set; }

        /// <summary>The length of a caravan day in seconds (86 400).</summary>
        public long? DaySeconds { get; set; }

        /// <summary>The second of the UTC day at which a new caravan day starts, 0 to <see cref="DaySeconds"/> − 1 (owner, M1-05).</summary>
        public long? DayStartSecond { get; set; }

        /// <summary>The reference price of each good an order may ask for, in coins per unit (<c>28</c> → Reference prices).</summary>
        public Dictionary<string, long?>? Prices { get; set; }

        /// <summary>Every merchant: the ones that buy goods of their own, the one that mixes (the quartermaster) and the caravan's.</summary>
        public List<MerchantData?>? Merchants { get; set; }

        /// <summary>The merchant who asks for the goods of two or more merchants in one order, for example <c>quartermaster</c>.</summary>
        public string? Mixer { get; set; }

        /// <summary>The order tiers, each from a chapter on: who asks, for how many kinds, what amounts and markup, and the refill wait.</summary>
        public List<OrderTierData?>? Tiers { get; set; }

        /// <summary>The daily caravan.</summary>
        public CaravanData? Caravan { get; set; }

        /// <summary>
        /// Each kinds count's share of a tier's order space, split evenly among its shapes (<c>04</c> section 21): it makes 1, 2 and 3 kinds
        /// about equally likely, and a tier's space (no card repeats within it) at least this large.
        /// </summary>
        public long? ShapeBudget { get; set; }

        /// <summary>The target share in permille of board cards with all quantities in the lower third of their ranges.</summary>
        public int? SmallOrderSharePermille { get; set; }

        /// <summary>Units of effective storage to reserve for each good on a new order or caravan.</summary>
        public long? StorageReserve { get; set; }
    }
}
