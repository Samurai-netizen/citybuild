#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>A paid research project that can accept goods while it waits for the working slot.</summary>
    public sealed class PreparedResearch
    {
        /// <summary>Undelivered quantities, tracked separately from goods owed to the active project.</summary>
        private readonly ItemTotals _needs = new ItemTotals();

        /// <summary>Holds the node's identity and its outstanding goods after financing.</summary>
        internal PreparedResearch(ResearchId id, IReadOnlyList<ItemQuantity> needs)
        {
            Id = id;
            foreach (ItemQuantity need in needs)
            {
                _needs.Set(need.Item, need.Quantity);
            }
        }

        /// <summary>Restores a paid project with its undelivered goods.</summary>
        /// <param name="id">The paid node.</param>
        /// <param name="needs">Outstanding goods, with one positive quantity per item.</param>
        public PreparedResearch(ResearchId id, IEnumerable<KeyValuePair<ItemId, long>> needs)
        {
            Id = id;
            foreach (KeyValuePair<ItemId, long> need in needs)
            {
                if (need.Value <= 0 || _needs.Get(need.Key) > 0)
                {
                    throw new ArgumentException("Prepared research needs must be positive and unique.", nameof(needs));
                }

                _needs.Set(need.Key, need.Value);
            }
        }

        /// <summary>The node whose coins have been paid.</summary>
        public ResearchId Id { get; }

        /// <summary>Goods still owed to this project, in item order.</summary>
        public IReadOnlyDictionary<ItemId, long> Needs => _needs;

        /// <summary>Outstanding quantity for one item.</summary>
        internal long NeedFor(ItemId item) => _needs.Get(item);

        /// <summary>Uses the incoming goods still needed by this project and returns the quantity taken.</summary>
        internal long FillNeed(ItemId item, long quantity)
        {
            long need = _needs.Get(item);
            long taken = Math.Min(need, quantity);
            _needs.Set(item, checked(need - taken));
            return taken;
        }
    }
}
