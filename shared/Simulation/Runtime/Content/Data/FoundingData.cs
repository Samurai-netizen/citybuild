#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>The optional founding and housing rules as read from content.</summary>
    public sealed class FoundingData
    {
        /// <summary>Required. The number of residents present before the first construction.</summary>
        public int? Founders { get; set; }

        /// <summary>Required. The id of the unique building that must be completed first.</summary>
        public string? Hall { get; set; }

        /// <summary>Required. The id of the housing type subject to the level-based limit.</summary>
        public string? Cottage { get; set; }

        /// <summary>Required. The cottage limits, one per hall level starting at level one.</summary>
        public List<int?>? CottageLimits { get; set; }
    }
}
