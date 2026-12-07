#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// One order tier as the content file writes it (M1-05, a row of the table in <c>29</c> → Merchant orders): from which chapter it applies,
    /// which merchants ask, how many kinds (merchants' goods) an order mixes, the amount range of each good, the markup band and the wait
    /// before an emptied slot refills.
    /// </summary>
    public sealed class OrderTierData
    {
        /// <summary>The first chapter this tier applies to; the first tier starts at 1.</summary>
        public int? FromChapter { get; set; }

        /// <summary>The merchants with goods of their own who ask in this tier.</summary>
        public List<string?>? Merchants { get; set; }

        /// <summary>How many merchants' kinds one order mixes; more than one makes it the mixer's order.</summary>
        public RangeData? Kinds { get; set; }

        /// <summary>The amount range of every good of the tier's merchants.</summary>
        public Dictionary<string, RangeData?>? Amounts { get; set; }

        /// <summary>The markup band in permille of the reference price, at least 1 000.</summary>
        public RangeData? MarkupPermille { get; set; }

        /// <summary>The seconds an emptied slot waits before a new order appears in it.</summary>
        public long? RefillSeconds { get; set; }
    }
}
