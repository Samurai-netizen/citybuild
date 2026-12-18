#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/demolish-building</c> (<c>core-instructions/05-api-contract.md</c>, M1-06): which building, and whether the player accepted losing the goods inside. Intent only: no refund.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class DemolishBuildingRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="buildingId">The building's id.</param>
        /// <param name="confirmLoss">True when the player accepted that the goods inside are lost.</param>
        [JsonConstructor]
        public DemolishBuildingRequestDto(Guid requestId, int buildingId, bool confirmLoss)
        {
            RequestId = requestId;
            BuildingId = buildingId;
            ConfirmLoss = confirmLoss;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The building's id.</summary>
        public int BuildingId { get; }

        /// <summary>True when the player accepted that the goods inside are lost.</summary>
        public bool ConfirmLoss { get; }
    }
}
