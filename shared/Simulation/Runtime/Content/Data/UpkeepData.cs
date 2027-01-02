#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>Optional hall pantry and upkeep values as read from content, before validation.</summary>
    public sealed class UpkeepData
    {
        /// <summary>The item id of the good that covers upkeep for all residents.</summary>
        public string? Timber { get; set; }

        /// <summary>The item id of the good that feeds residents above the cottage allowance.</summary>
        public string? Bread { get; set; }

        /// <summary>How many resident-seconds one unit of timber covers.</summary>
        public long? TimberResidentSeconds { get; set; }

        /// <summary>How many resident-seconds one unit of bread covers.</summary>
        public long? BreadResidentSeconds { get; set; }

        /// <summary>How many residents per completed cottage are fed without bread from the hall.</summary>
        public int? CottageSelfFedResidents { get; set; }

        /// <summary>Active seconds covered once by the founding camp before using delivered stock.</summary>
        public long? FoundingGraceSeconds { get; set; }

        /// <summary>One capacity per hall level, applied separately to each supply good.</summary>
        public List<long?>? HallCapacities { get; set; }
    }
}
