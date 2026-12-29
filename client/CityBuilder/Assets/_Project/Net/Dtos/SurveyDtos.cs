#nullable enable

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>The complete replacement queue sent to the survey command.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SetSurveyRequestDto
    {
        /// <summary>Creates a request for the office and the tiles in the player's order.</summary>
        public SetSurveyRequestDto(Guid requestId, int buildingId, IReadOnlyList<RoadTileRequestDto> tiles)
        {
            RequestId = requestId;
            BuildingId = buildingId;
            Tiles = tiles;
        }

        /// <summary>The retry key.</summary>
        public Guid RequestId { get; }

        /// <summary>The office in the city.</summary>
        public int BuildingId { get; }

        /// <summary>Active and pending tiles, in order.</summary>
        public IReadOnlyList<RoadTileRequestDto> Tiles { get; }
    }

    /// <summary>The city's authoritative map discoveries and queue progress.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotSurveyDto
    {
        /// <summary>Creates the survey snapshot through JSON binding.</summary>
        [JsonConstructor]
        public SnapshotSurveyDto(List<RoadTileRequestDto> discovered, List<RoadTileRequestDto> queue, int workDone)
        {
            Discovered = discovered;
            Queue = queue;
            WorkDone = workDone;
        }

        /// <summary>Discovered tile coordinates.</summary>
        public List<RoadTileRequestDto> Discovered { get; }

        /// <summary>Active and pending tiles in order.</summary>
        public List<RoadTileRequestDto> Queue { get; }

        /// <summary>Worker-seconds spent on the current tile.</summary>
        public int WorkDone { get; }
    }
}
