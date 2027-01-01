#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>Validated supply roles, resident coverage rates and pantry capacities for a founding city.</summary>
    public sealed class UpkeepDefinition
    {
        /// <summary>Stores the values validated by <see cref="UpkeepRules"/>, including a private copy of the capacities.</summary>
        internal UpkeepDefinition(ItemId timber, ItemId bread, long timberResidentSeconds, long breadResidentSeconds,
            int cottageSelfFedResidents, long foundingGraceSeconds, IEnumerable<long> hallCapacities)
        {
            Timber = timber;
            Bread = bread;
            TimberResidentSeconds = timberResidentSeconds;
            BreadResidentSeconds = breadResidentSeconds;
            CottageSelfFedResidents = cottageSelfFedResidents;
            FoundingGraceSeconds = foundingGraceSeconds;
            HallCapacities = ReadOnlyLists.From(hallCapacities);
        }

        /// <summary>The good that covers upkeep for every resident.</summary>
        public ItemId Timber { get; }

        /// <summary>The good that provides communal food above the cottage allowance.</summary>
        public ItemId Bread { get; }

        /// <summary>Resident-seconds covered by one unit of timber.</summary>
        public long TimberResidentSeconds { get; }

        /// <summary>Resident-seconds covered by one unit of bread.</summary>
        public long BreadResidentSeconds { get; }

        /// <summary>Residents in each completed cottage who need no communal bread.</summary>
        public int CottageSelfFedResidents { get; }

        /// <summary>Active seconds covered once by the founding camp before using delivered stock.</summary>
        public long FoundingGraceSeconds { get; }

        /// <summary>The capacity of each supply good at hall levels 1 through its last level.</summary>
        public IReadOnlyList<long> HallCapacities { get; }
    }
}
