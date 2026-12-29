#nullable enable
using System.Collections.Generic;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Content
{
    /// <summary>The checked settings for individual tile discovery.</summary>
    public sealed class SurveyDefinition
    {
        /// <summary>Copies the map's discovery settings into immutable content.</summary>
        internal SurveyDefinition(SurveyData data)
        {
            MinimumWorkers = data.MinimumWorkers;
            TileWork = data.TileWork;
            QueueLimits = ReadOnlyLists.From(data.QueueLimits ?? new List<int>());
            SurveyableRows = data.SurveyableRows;
        }

        /// <summary>Maximum length the command protocol accepts.</summary>
        public const int MaximumQueueLength = 64;

        /// <summary>Minimum assigned crew to make progress.</summary>
        public int MinimumWorkers { get; }

        /// <summary>Worker-seconds required by a tile.</summary>
        public int TileWork { get; }

        /// <summary>Queue limits in building-level order.</summary>
        public IReadOnlyList<int> QueueLimits { get; }

        /// <summary>Number of rows available for new surveys.</summary>
        public int SurveyableRows { get; }
    }
}
