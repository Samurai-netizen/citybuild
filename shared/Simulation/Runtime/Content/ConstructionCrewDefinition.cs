#nullable enable
using System;

namespace CityBuilder.Simulation.Content
{
    /// <summary>The valid crew sizes and exact work rates for a catalog with per-project construction crews.</summary>
    public sealed class ConstructionCrewDefinition
    {
        /// <summary>Exact work units per second at full speed, indexed by crew size.</summary>
        private readonly long[] _fullRates;

        /// <summary>Exact work units per second during a shortage, indexed by crew size.</summary>
        private readonly long[] _shortageRates;

        /// <summary>Takes ownership of the exact rate tables built by <see cref="ConstructionCrewRules"/>.</summary>
        internal ConstructionCrewDefinition(int baseLimit, long workUnitsPerWorkerSecond, long[] fullRates, long[] shortageRates)
        {
            BaseLimit = baseLimit;
            WorkUnitsPerWorkerSecond = workUnitsPerWorkerSecond;
            _fullRates = fullRates;
            _shortageRates = shortageRates;
        }

        /// <summary>The crew limit at each site before applying research bonuses.</summary>
        public int BaseLimit { get; }

        /// <summary>The crew limit at each site after every crew bonus is researched.</summary>
        public int MaxLimit => _fullRates.Length - 1;

        /// <summary>The number of exact work units in one worker-second of construction labor.</summary>
        public long WorkUnitsPerWorkerSecond { get; }

        /// <summary>The work units completed per second by a crew of the given size and supply state.</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="workers"/> is outside zero through <see cref="MaxLimit"/>.</exception>
        public long WorkUnitsPerSecond(int workers, bool underShortage)
        {
            if (workers < 0 || workers > MaxLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(workers), workers, "The crew size is outside the validated rate table.");
            }

            return underShortage ? _shortageRates[workers] : _fullRates[workers];
        }
    }
}
