#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// One merchant as the content file writes it (M1-05, <c>core-instructions/32-era1-names.md</c>): an id, a display name and the goods it
    /// buys. The mixer and the caravan's merchant buy no goods of their own, so they list none.
    /// </summary>
    public sealed class MerchantData
    {
        /// <summary>The merchant's id, for example <c>woodmonger</c>.</summary>
        public string? Id { get; set; }

        /// <summary>The merchant's display name (the client shows the localized one).</summary>
        public string? Name { get; set; }

        /// <summary>The goods this merchant buys (its kind, <c>29</c>); left out for the mixer and the caravan's merchant.</summary>
        public List<string?>? Items { get; set; }
    }
}
