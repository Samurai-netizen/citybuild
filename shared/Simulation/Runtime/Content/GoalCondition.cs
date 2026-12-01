#nullable enable
namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// A goal's condition (<c>04</c> section 20): its kind and the values that kind uses; the others are their defaults. The content rules have
    /// checked that the kind's values exist in the content and can be reached.
    /// </summary>
    public sealed class GoalCondition
    {
        /// <summary>Creates a condition from values the shape phase has read; the content rules check them afterwards.</summary>
        internal GoalCondition(
            GoalConditionKind kind, BuildingTypeId? building, int minLevel, long count, ItemId? item, ResearchId? research, bool bridges)
        {
            Kind = kind;
            Building = building;
            MinLevel = minLevel;
            Count = count;
            Item = item;
            Research = research;
            Bridges = bridges;
        }

        /// <summary>What the condition checks.</summary>
        public GoalConditionKind Kind { get; }

        /// <summary>The building type of <see cref="GoalConditionKind.BuildingCount"/>, or null for any type (and for other kinds).</summary>
        public BuildingTypeId? Building { get; }

        /// <summary>The lowest level that counts (<see cref="GoalConditionKind.BuildingCount"/>, <see cref="GoalConditionKind.EveryTypeAtLevel"/>); 0 for other kinds.</summary>
        public int MinLevel { get; }

        /// <summary>The number to reach for the kinds that count; 1 for the kinds that are true or false.</summary>
        public long Count { get; }

        /// <summary>The item of <see cref="GoalConditionKind.Produced"/>, or null.</summary>
        public ItemId? Item { get; }

        /// <summary>The research node of <see cref="GoalConditionKind.ResearchDone"/>, or null.</summary>
        public ResearchId? Research { get; }

        /// <summary>For <see cref="GoalConditionKind.RoadTiles"/>: true counts bridges, false counts roads on land.</summary>
        public bool Bridges { get; }
    }
}
