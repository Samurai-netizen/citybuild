#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>The daily caravan of <c>GET /content</c>'s orders (M1-05): its merchant, size, price and the decorations it brings.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentCaravanDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentCaravanDto(string merchant, ContentRangeDto kinds, long amountFactor, int markupPermille, int decorationEvery, List<string> decorations)
        {
            Merchant = merchant;
            Kinds = kinds;
            AmountFactor = amountFactor;
            MarkupPermille = markupPermille;
            DecorationEvery = decorationEvery;
            Decorations = decorations;
        }

        /// <summary>The caravan's merchant id.</summary>
        public string Merchant { get; }

        /// <summary>How many kinds of goods a caravan asks.</summary>
        public ContentRangeDto Kinds { get; }

        /// <summary>How many times a board card's amount a caravan asks.</summary>
        public long AmountFactor { get; }

        /// <summary>The price over the goods' value, in permille.</summary>
        public int MarkupPermille { get; }

        /// <summary>Every how many caravans one brings a decoration.</summary>
        public int DecorationEvery { get; }

        /// <summary>The decorations those caravans bring, in turn, by id.</summary>
        public List<string> Decorations { get; }
    }
}
