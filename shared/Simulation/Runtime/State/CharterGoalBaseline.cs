#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CityBuilder.Simulation.State
{
    /// <summary>The cumulative counters at the Charter, kept so the epilogue credits only later activity.</summary>
    public sealed class CharterGoalBaseline
    {
        /// <summary>The upkeep counters copied at the Charter.</summary>
        private readonly ItemTotals _upkeepConsumed = new ItemTotals();

        /// <summary>Restores the baseline recorded at the Charter.</summary>
        /// <param name="ordersFulfilled">The number of fulfilled orders at the Charter.</param>
        /// <param name="upkeepConsumed">Whole units of each supply good already used, with positive counts and unique items.</param>
        /// <param name="tilesDiscovered">Previously discovered surveyable land, with a positive count per area.</param>
        public CharterGoalBaseline(long ordersFulfilled, IEnumerable<KeyValuePair<ItemId, long>> upkeepConsumed,
            IEnumerable<KeyValuePair<char, int>> tilesDiscovered)
        {
            if (ordersFulfilled < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(ordersFulfilled));
            }

            OrdersFulfilled = ordersFulfilled;
            foreach (KeyValuePair<ItemId, long> entry in upkeepConsumed)
            {
                if (entry.Value < 1 || _upkeepConsumed.ContainsKey(entry.Key))
                {
                    throw new ArgumentException("Supply baselines must be positive with one entry per item.", nameof(upkeepConsumed));
                }

                _upkeepConsumed.Set(entry.Key, entry.Value);
            }

            var areas = new SortedDictionary<char, int>();
            foreach (KeyValuePair<char, int> entry in tilesDiscovered)
            {
                if (entry.Key < 'A' || entry.Key > 'Z' || entry.Value < 1 || !areas.TryAdd(entry.Key, entry.Value))
                {
                    throw new ArgumentException("Survey baselines must be positive with one entry per area.", nameof(tilesDiscovered));
                }
            }

            TilesDiscovered = new ReadOnlyDictionary<char, int>(areas);
        }

        /// <summary>Orders fulfilled when the Charter was earned.</summary>
        public long OrdersFulfilled { get; }

        /// <summary>Whole upkeep units used by item when the Charter was earned.</summary>
        public IReadOnlyDictionary<ItemId, long> UpkeepConsumed => _upkeepConsumed;

        /// <summary>Tiles discovered by area when the Charter was earned.</summary>
        public IReadOnlyDictionary<char, int> TilesDiscovered { get; }

        /// <summary>How many units of this good were used before the Charter.</summary>
        internal long UpkeepOf(ItemId item) => _upkeepConsumed.Get(item);

        /// <summary>How many eligible tiles in this area were found before the Charter.</summary>
        internal int DiscoveriesIn(char area) => TilesDiscovered.TryGetValue(area, out int count) ? count : 0;
    }
}
