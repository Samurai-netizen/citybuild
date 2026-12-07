#nullable enable

using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One slot of the city's order board (<c>05</c> Snapshot → <c>city.orders.slots</c>, M1-05): its card, or the second it refills.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotOrderSlotDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public SnapshotOrderSlotDto(int slot, SnapshotOrderDto? order, long? refillAt)
        {
            Slot = slot;
            Order = order;
            RefillAt = refillAt;
        }

        /// <summary>The slot's index, from 0; a command names it.</summary>
        public int Slot { get; }

        /// <summary>The card in the slot; <c>null</c> while it waits to refill.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public SnapshotOrderDto? Order { get; }

        /// <summary>The city second the empty slot gets a new card; <c>null</c> while it holds one.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? RefillAt { get; }
    }
}
