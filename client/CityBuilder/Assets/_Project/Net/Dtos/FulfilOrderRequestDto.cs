#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/fulfil-order</c> (<c>core-instructions/05-api-contract.md</c>, M1-05): which Trading Post pays the
    /// goods, which card (a board slot, or null for the caravan) and its order number. Intent only: no goods, no price.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class FulfilOrderRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="buildingId">The Trading Post whose store gives the goods.</param>
        /// <param name="slot">The board slot of the card, or null for the caravan.</param>
        /// <param name="orderNumber">The card's order number, so a card replaced meanwhile is refused, not fulfilled.</param>
        [JsonConstructor]
        public FulfilOrderRequestDto(Guid requestId, int buildingId, int? slot, long orderNumber)
        {
            RequestId = requestId;
            BuildingId = buildingId;
            Slot = slot;
            OrderNumber = orderNumber;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The Trading Post whose store gives the goods.</summary>
        public int BuildingId { get; }

        /// <summary>The board slot of the card; null (sent as JSON <c>null</c>) names the caravan.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public int? Slot { get; }

        /// <summary>The card's order number.</summary>
        public long OrderNumber { get; }
    }
}
