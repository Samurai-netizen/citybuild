#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// One Chronicle chapter as the content file writes it (<c>core-instructions/29-era1-chronicle.md</c> → The Chronicle): its number, its
    /// name and its goals in the order the Chronicle shows them. Only <see cref="GameContentFactory"/> reads it.
    /// </summary>
    public sealed class ChapterData
    {
        /// <summary>The chapter's number: 1 for the first, without gaps.</summary>
        public int? Number { get; set; }

        /// <summary>The chapter's display name (the client shows the localized one).</summary>
        public string? Name { get; set; }

        /// <summary>Whether the final chapter opens in parallel with regular chapters after the Charter.</summary>
        public bool OpensWithCharter { get; set; }

        /// <summary>The chapter's goals, in the order shown; at least one.</summary>
        public List<GoalData?>? Goals { get; set; }
    }
}
