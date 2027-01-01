#nullable enable
using System;

namespace CityBuilder.Simulation.Content
{
    /// <summary>The valid crew sizes and exact work rates for a catalog with per-project construction crews.</summary>
    public sealed class ConstructionCrewDefinition
    {
        /// <summary>The crew limit at each site before applying research bonuses.</summary>
        public int BaseLimit { get; }

        /// <summary>The crew limit at each site after every crew bonus is researched.</summary>
        public int MaxLimit { get; }

        /// <summary>The number of exact work units in one worker-second of construction labor.</summary>
        public long WorkUnitsPerWorkerSecond { get; }

        /// <summary>The work units completed per second by a crew of the given size and supply state.</summary>
        public long WorkUnitsPerSecond(int workers, bool underShortage) => throw new NotSupportedException();
    }
}
