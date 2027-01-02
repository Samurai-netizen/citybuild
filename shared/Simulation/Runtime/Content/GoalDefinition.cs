#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// One Chronicle goal (<c>core-instructions/29-era1-chronicle.md</c> → The Chronicle, <c>04</c> section 20): what the city must reach,
    /// in which chapter, who says its line, and what its claim gives.
    /// </summary>
    public sealed class GoalDefinition
    {
        /// <summary>Creates a goal from values the shape phase has read; the content rules check them afterwards.</summary>
        internal GoalDefinition(GoalId id, int chapter, string advisor, IReadOnlyList<GoalCondition> conditions, long coins, DecorationId? decoration)
        {
            Id = id;
            Chapter = chapter;
            Advisor = advisor ?? throw new ArgumentNullException(nameof(advisor));
            Conditions = conditions ?? throw new ArgumentNullException(nameof(conditions));
            Coins = coins;
            Decoration = decoration;
        }

        /// <summary>The goal's id, unique over every chapter.</summary>
        public GoalId Id { get; }

        /// <summary>The number of the chapter the goal belongs to.</summary>
        public int Chapter { get; }

        /// <summary>The id of the advisor who says the goal's line: a content id the client turns into a name and a portrait.</summary>
        public string Advisor { get; }

        /// <summary>The primary condition, also the only condition for existing single-condition goals.</summary>
        public GoalCondition Condition => Conditions[0];

        /// <summary>Every condition the city must meet together, ordered primary first.</summary>
        public IReadOnlyList<GoalCondition> Conditions { get; }

        /// <summary>The coins the claim pays into the purse, at least 0.</summary>
        public long Coins { get; }

        /// <summary>The decoration the claim gives, or null for none.</summary>
        public DecorationId? Decoration { get; }
    }
}
