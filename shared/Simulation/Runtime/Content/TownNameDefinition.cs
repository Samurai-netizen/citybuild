#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// The rules a town's name must pass (M1-06, <c>22</c> → Ownership): a length range and a deny list. The characters a name may hold are
    /// the code's (<see cref="Rules.TownNameRules"/>), the numbers and words the content's.
    /// </summary>
    public sealed class TownNameDefinition
    {
        /// <summary>Creates the rules from values the shape phase has read.</summary>
        internal TownNameDefinition(int minLength, int maxLength, IReadOnlyList<string> deny, string defaultName)
        {
            MinLength = minLength;
            MaxLength = maxLength;
            Deny = deny ?? throw new ArgumentNullException(nameof(deny));
            DefaultName = defaultName ?? throw new ArgumentNullException(nameof(defaultName));
        }

        /// <summary>The fewest characters (UTF-16 code units) of a name, at least 1.</summary>
        public int MinLength { get; }

        /// <summary>The most characters (UTF-16 code units) of a name, at least <see cref="MinLength"/>.</summary>
        public int MaxLength { get; }

        /// <summary>Words, in lower case, that no name may contain in any case; in content order.</summary>
        public IReadOnlyList<string> Deny { get; }

        /// <summary>The name a town has until its player names it (M1-06 decision 9); it passes these rules.</summary>
        public string DefaultName { get; }
    }
}
