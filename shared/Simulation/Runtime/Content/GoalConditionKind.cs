#nullable enable
namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// What a Chronicle goal checks (<c>core-instructions/29-era1-chronicle.md</c> → The Chronicle, <c>04</c> section 20). Every kind is true
    /// from the second the city's state meets it; a goal completes at the first such second while its chapter is open.
    /// </summary>
    public enum GoalConditionKind
    {
        /// <summary>The town has a name (the name itself is M1-06's: RenameCity).</summary>
        TownNamed,

        /// <summary>At least <c>Count</c> built buildings (not constructing or queued) of a type, or of any type, at <c>MinLevel</c> or above.</summary>
        BuildingCount,

        /// <summary>At least <c>Count</c> of an item produced by recipes within the configured counting window (the currency: only a recipe's coins).</summary>
        Produced,

        /// <summary>A research node is completed.</summary>
        ResearchDone,

        /// <summary>At least <c>Count</c> tiles of a road kind (roads or bridges) on the map now.</summary>
        RoadTiles,

        /// <summary>At least <c>Count</c> courier slots with a route now.</summary>
        RoutesSet,

        /// <summary>At least <c>Count</c> merchant orders fulfilled in the configured counting window (the counter is M1-05's).</summary>
        OrdersFulfilled,

        /// <summary>At least <c>Count</c> caravans fulfilled since the city began (the counter is M1-05's).</summary>
        CaravansFulfilled,

        /// <summary>
        /// Every building type of the city's era or earlier that can reach <c>MinLevel</c> has a built building at that level or above
        /// (owner, M1-04 decision 8: chapter 6).
        /// </summary>
        EveryTypeAtLevel,

        /// <summary>At least <c>Count</c> units of a supply good received into the town pantry.</summary>
        SuppliesDelivered,

        /// <summary>At least <c>Count</c> units of a supply good actually opened for upkeep in the configured counting window.</summary>
        UpkeepConsumed,

        /// <summary>At least <c>Count</c> newly surveyed land tiles in the given area and counting window.</summary>
        TilesDiscovered,
    }
}
