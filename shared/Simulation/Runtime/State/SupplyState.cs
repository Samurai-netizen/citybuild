#nullable enable

namespace CityBuilder.Simulation.State
{
    /// <summary>The founding hall's delivered stock reserved for city upkeep.</summary>
    public sealed class SupplyState
    {
        /// <summary>The number of delivered timber units awaiting consumption.</summary>
        public long TimberStock { get; private set; }

        /// <summary>The number of delivered bread units awaiting consumption.</summary>
        public long BreadStock { get; private set; }
    }
}
