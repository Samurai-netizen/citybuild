#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// One Chronicle goal as the content file writes it (<c>core-instructions/29-era1-chronicle.md</c> → The Chronicle): its id, the advisor
    /// who says its line, its condition and its reward (coins, a decoration, both or neither: every goal also has a story line).
    /// </summary>
    public sealed class GoalData
    {
        /// <summary>The goal's id, unique over every chapter, for example <c>c1_cottage</c>.</summary>
        public string? Id { get; set; }

        /// <summary>The id of the advisor who says the goal's line (<c>32-era1-names.md</c> → Lines), for example <c>builder</c>.</summary>
        public string? Advisor { get; set; }

        /// <summary>What the city must reach.</summary>
        public GoalConditionData? Condition { get; set; }

        /// <summary>Other conditions the city must meet together with the primary condition.</summary>
        public List<GoalConditionData?>? AdditionalConditions { get; set; }

        /// <summary>The coins the claim pays; 0 or left out for none.</summary>
        public long? Coins { get; set; }

        /// <summary>The id of the decoration the claim gives, or null for none.</summary>
        public string? Decoration { get; set; }
    }
}
