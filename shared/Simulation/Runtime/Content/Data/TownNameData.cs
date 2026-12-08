#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>The <c>townName</c> section of the content file as JSON gives it (M1-06): the length and word check of a town's name.</summary>
    public sealed class TownNameData
    {
        /// <summary>Required. The fewest characters of a name, at least 1.</summary>
        public int? MinLength { get; set; }

        /// <summary>Required. The most characters of a name, at least <see cref="MinLength"/>.</summary>
        public int? MaxLength { get; set; }

        /// <summary>Required (may be empty). Words no name may contain, in any case; each lower case and not empty.</summary>
        public List<string?>? Deny { get; set; }

        /// <summary>Required. The name a town has until its player names it; it must pass the rules above.</summary>
        public string? DefaultName { get; set; }
    }
}
