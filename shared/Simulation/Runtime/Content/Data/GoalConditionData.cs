#nullable enable

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// A goal's condition as the content file writes it: its <c>kind</c> and the values that kind has (<c>04</c> section 20). A value another
    /// kind has is an error.
    /// </summary>
    public sealed class GoalConditionData
    {
        /// <summary>
        /// The condition kind: <c>townNamed</c>, <c>buildingCount</c>, <c>produced</c>, <c>researchDone</c>, <c>roadTiles</c>, <c>routesSet</c>,
        /// <c>ordersFulfilled</c>, <c>caravansFulfilled</c>, <c>everyTypeAtLevel</c>, <c>suppliesDelivered</c>, <c>upkeepConsumed</c>
        /// or <c>tilesDiscovered</c>.
        /// </summary>
        public string? Kind { get; set; }

        /// <summary>The building type of <c>buildingCount</c>; left out for any type.</summary>
        public string? Building { get; set; }

        /// <summary>The lowest level that counts, for <c>buildingCount</c> (1 when left out) and <c>everyTypeAtLevel</c> (required).</summary>
        public int? MinLevel { get; set; }

        /// <summary>The goal's threshold, required by every kind that counts.</summary>
        public long? Count { get; set; }

        /// <summary>The good a production, delivery or consumption condition counts.</summary>
        public string? Item { get; set; }

        /// <summary>The research node of <c>researchDone</c>.</summary>
        public string? Research { get; set; }

        /// <summary>The optional counting window: <c>chapter</c>, <c>city</c> or <c>charter</c>, where supported.</summary>
        public string? Scope { get; set; }

        /// <summary>The map area letter for a discovery goal.</summary>
        public string? Area { get; set; }

        /// <summary>The road kind of <c>roadTiles</c>: <c>road</c> or <c>bridge</c>.</summary>
        public string? Road { get; set; }
    }
}
