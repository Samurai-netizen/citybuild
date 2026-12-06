#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One merchant order of the city's board or the caravan in town (<c>05</c> Snapshot → <c>city.orders</c>, M1-05): a card.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotOrderDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public SnapshotOrderDto(long number, string merchantId, Dictionary<string, long> goods, long price, long createdAt, string? decorationId)
        {
            Number = number;
            MerchantId = merchantId;
            Goods = goods;
            Price = price;
            CreatedAt = createdAt;
            DecorationId = decorationId;
        }

        /// <summary>The order's number: board orders and caravans count apart; a command names it.</summary>
        public long Number { get; }

        /// <summary>The merchant who asks, by content id.</summary>
        public string MerchantId { get; }

        /// <summary>The goods asked, item id to quantity, sorted by item id.</summary>
        public Dictionary<string, long> Goods { get; }

        /// <summary>The coins it pays.</summary>
        public long Price { get; }

        /// <summary>The city second it appeared.</summary>
        public long CreatedAt { get; }

        /// <summary>The decoration a caravan brings besides the coins, by id; <c>null</c> for none (and always for a board order).</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? DecorationId { get; }
    }
}
