#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>The content settings for a map that uses worker-led discovery.</summary>
    public sealed class SurveyData
    {
        /// <summary>Smallest active crew.</summary>
        public int MinimumWorkers { get; set; }

        /// <summary>Total work per discovery, measured in worker-seconds.</summary>
        public int TileWork { get; set; }

        /// <summary>Maximum queue size at each building level, including the active tile.</summary>
        public List<int> QueueLimits { get; set; } = new List<int>();

        /// <summary>Rows available to survey. Remaining rows preserve older cities.</summary>
        public int SurveyableRows { get; set; }
    }
}
