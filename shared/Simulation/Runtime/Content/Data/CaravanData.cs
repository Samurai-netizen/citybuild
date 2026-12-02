#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// The daily caravan as the content file writes it (M1-05, <c>29</c> → The caravan): its merchant, how many kinds it mixes, how many times
    /// the tier's amounts it asks, its markup, and the decorations every so many caravans bring in turn.
    /// </summary>
    public sealed class CaravanData
    {
        /// <summary>The caravan's merchant, for example <c>river_trader</c>.</summary>
        public string? Merchant { get; set; }

        /// <summary>How many merchants' kinds a caravan mixes.</summary>
        public RangeData? Kinds { get; set; }

        /// <summary>How many times the tier's amounts the caravan asks for (3).</summary>
        public long? AmountFactor { get; set; }

        /// <summary>The caravan's markup in permille of the reference price (2 000).</summary>
        public int? MarkupPermille { get; set; }

        /// <summary>Every how many caravans one brings a decoration (3: the third, the sixth, …); 0 or left out for never.</summary>
        public int? DecorationEvery { get; set; }

        /// <summary>The decorations those caravans bring, in turn.</summary>
        public List<string?>? Decorations { get; set; }
    }
}
