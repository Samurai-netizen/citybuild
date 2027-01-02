#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// One Chronicle chapter (<c>04</c> section 20): its goals in the order the Chronicle shows them. The next chapter opens at the second the
    /// last of its goals completes (owner, M1-04 decision 3).
    /// </summary>
    public sealed class ChapterDefinition
    {
        /// <summary>Creates a chapter from values the shape phase has read; the content rules check them afterwards.</summary>
        internal ChapterDefinition(int number, string name, IReadOnlyList<GoalDefinition> goals, bool opensWithCharter)
        {
            Number = number;
            OpensWithCharter = opensWithCharter;
            Name = name ?? throw new ArgumentNullException(nameof(name));
            Goals = goals ?? throw new ArgumentNullException(nameof(goals));
        }

        /// <summary>The chapter's number: 1 for the first.</summary>
        public int Number { get; }

        /// <summary>The display name, for example <c>The Crossing</c>.</summary>
        public string Name { get; }

        /// <summary>Whether this final chapter opens on Charter research independently of regular chapters.</summary>
        public bool OpensWithCharter { get; }

        /// <summary>The goals, in the order shown (and checked, at one second); at least one.</summary>
        public IReadOnlyList<GoalDefinition> Goals { get; }
    }
}
