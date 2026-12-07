#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One tier of <c>GET /content</c>'s orders (M1-05): what the board asks from a chapter on.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentOrderTierDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentOrderTierDto(int fromChapter, List<string> merchants, ContentRangeDto kinds, Dictionary<string, ContentRangeDto> amounts, ContentRangeDto markupPermille, long refillSeconds)
        {
            FromChapter = fromChapter;
            Merchants = merchants;
            Kinds = kinds;
            Amounts = amounts;
            MarkupPermille = markupPermille;
            RefillSeconds = refillSeconds;
        }

        /// <summary>The first chapter the tier holds for.</summary>
        public int FromChapter { get; }

        /// <summary>The merchants who may ask, by id.</summary>
        public List<string> Merchants { get; }

        /// <summary>How many kinds of goods a card asks.</summary>
        public ContentRangeDto Kinds { get; }

        /// <summary>The amount of each good a card may ask, by item id.</summary>
        public Dictionary<string, ContentRangeDto> Amounts { get; }

        /// <summary>The price over the goods' value, in permille.</summary>
        public ContentRangeDto MarkupPermille { get; }

        /// <summary>The seconds an emptied slot waits before a new card.</summary>
        public long RefillSeconds { get; }
    }
}
