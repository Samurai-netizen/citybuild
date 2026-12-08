#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/move-building</c> (<c>core-instructions/05-api-contract.md</c>, M1-06): which finished building and the tile it moves to. Intent only: moving is free.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class MoveBuildingRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="buildingId">The building's id.</param>
        /// <param name="x">The new tile's column.</param>
        /// <param name="y">The new tile's row.</param>
        [JsonConstructor]
        public MoveBuildingRequestDto(Guid requestId, int buildingId, int x, int y)
        {
            RequestId = requestId;
            BuildingId = buildingId;
            X = x;
            Y = y;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The building's id.</summary>
        public int BuildingId { get; }

        /// <summary>The new tile's column.</summary>
        public int X { get; }

        /// <summary>The new tile's row.</summary>
        public int Y { get; }
    }
}
