#nullable enable

using System;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// Body of <c>POST /api/v1/commands/dismiss-order</c> (<c>core-instructions/05-api-contract.md</c>, M1-05): which board card to send
    /// away, by slot and order number. Nothing is paid; the caravan can't be dismissed.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class DismissOrderRequestDto
    {
        /// <summary>Creates the request body.</summary>
        /// <param name="requestId">The idempotency key for this command.</param>
        /// <param name="slot">The board slot of the card.</param>
        /// <param name="orderNumber">The card's order number, so a card replaced meanwhile is refused, not dismissed.</param>
        [JsonConstructor]
        public DismissOrderRequestDto(Guid requestId, int slot, long orderNumber)
        {
            RequestId = requestId;
            Slot = slot;
            OrderNumber = orderNumber;
        }

        /// <summary>The command's id, reused on every retry.</summary>
        public Guid RequestId { get; }

        /// <summary>The board slot of the card.</summary>
        public int Slot { get; }

        /// <summary>The card's order number.</summary>
        public long OrderNumber { get; }
    }
}
