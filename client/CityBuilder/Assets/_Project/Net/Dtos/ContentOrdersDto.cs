#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// The merchant orders of <c>GET /content</c> (M1-05, <c>05</c> Content): the order board's building, slots and day, the goods' prices, the
    /// merchants, the tiers by chapter and the daily caravan, in the content file's form.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentOrdersDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentOrdersDto(
            string building,
            int slots,
            long daySeconds,
            long dayStartSecond,
            long shapeBudget,
            Dictionary<string, long> prices,
            List<ContentMerchantDto> merchants,
            string mixer,
            List<ContentOrderTierDto> tiers,
            ContentCaravanDto caravan)
        {
            Building = building;
            Slots = slots;
            DaySeconds = daySeconds;
            DayStartSecond = dayStartSecond;
            ShapeBudget = shapeBudget;
            Prices = prices;
            Merchants = merchants;
            Mixer = mixer;
            Tiers = tiers;
            Caravan = caravan;
        }

        /// <summary>The building type that holds the board, such as <c>trading_post</c>.</summary>
        public string Building { get; }

        /// <summary>How many cards the board shows.</summary>
        public int Slots { get; }

        /// <summary>The seconds of a caravan day.</summary>
        public long DaySeconds { get; }

        /// <summary>The second of the UTC day a caravan day starts.</summary>
        public long DayStartSecond { get; }

        /// <summary>The shape budget of each kinds count (the order space the generator walks).</summary>
        public long ShapeBudget { get; }

        /// <summary>The target small-card share in permille, absent for older content with the original distribution.</summary>
        [JsonProperty(Required = Required.DisallowNull, NullValueHandling = NullValueHandling.Ignore)]
        public int? SmallOrderSharePermille { get; private set; }

        /// <summary>Units to keep free per good on new cards, absent on older server responses.</summary>
        [JsonProperty(Required = Required.DisallowNull, NullValueHandling = NullValueHandling.Ignore)]
        public long? StorageReserve { get; private set; }

        /// <summary>The value of one of each good in coins, by item id.</summary>
        public Dictionary<string, long> Prices { get; }

        /// <summary>The merchants, in content order.</summary>
        public List<ContentMerchantDto> Merchants { get; }

        /// <summary>The merchant who mixes goods of several groups.</summary>
        public string Mixer { get; }

        /// <summary>The tiers, by first chapter.</summary>
        public List<ContentOrderTierDto> Tiers { get; }

        /// <summary>The daily caravan.</summary>
        public ContentCaravanDto Caravan { get; }
    }
}
