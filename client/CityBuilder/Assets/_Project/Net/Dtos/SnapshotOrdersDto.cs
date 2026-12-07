#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// The city's order board and caravan (<c>05</c> Snapshot → <c>city.orders</c>, M1-05): whether the board has opened, its slots in slot
    /// order, the caravan in town, the second the next one arrives and how many have. It never carries the seed the cards come from.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotOrdersDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public SnapshotOrdersDto(bool open, List<SnapshotOrderSlotDto> slots, SnapshotOrderDto? caravan, long? nextCaravanAt, long caravansArrived)
        {
            Open = open;
            Slots = slots;
            Caravan = caravan;
            NextCaravanAt = nextCaravanAt;
            CaravansArrived = caravansArrived;
        }

        /// <summary>Whether the board has opened (the first Trading Post was finished); a closed board has no slots and no caravan.</summary>
        public bool Open { get; }

        /// <summary>The slots, in slot order; empty while the board is closed.</summary>
        public List<SnapshotOrderSlotDto> Slots { get; }

        /// <summary>The caravan in town; <c>null</c> when there is none.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public SnapshotOrderDto? Caravan { get; }

        /// <summary>The city second the next caravan arrives; <c>null</c> while the board is closed.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? NextCaravanAt { get; }

        /// <summary>How many caravans have arrived.</summary>
        public long CaravansArrived { get; }
    }
}
