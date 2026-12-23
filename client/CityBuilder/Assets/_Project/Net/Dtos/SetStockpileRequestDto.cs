#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>The sale-mode command body for a Trading Post (CR-0028).</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SetStockpileRequestDto
    {
        /// <summary>Creates the intent body.</summary>
        [JsonConstructor]
        public SetStockpileRequestDto(Guid requestId, int buildingId, bool stockpile)
        {
            RequestId = requestId;
            BuildingId = buildingId;
            Stockpile = stockpile;
        }

        /// <summary>The command id, reused on retries.</summary>
        public Guid RequestId { get; }

        /// <summary>The Trading Post's id.</summary>
        public int BuildingId { get; }

        /// <summary>Whether ordinary sales wait for full input stock.</summary>
        public bool Stockpile { get; }
    }
}
