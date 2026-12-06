#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One merchant of <c>GET /content</c>'s orders (M1-05): who asks on a card, and the goods of a group merchant.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentMerchantDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentMerchantDto(string id, string name, List<string> items)
        {
            Id = id;
            Name = name;
            Items = items;
        }

        /// <summary>Its content id, such as <c>woodmonger</c>.</summary>
        public string Id { get; }

        /// <summary>Its display name.</summary>
        public string Name { get; }

        /// <summary>The goods it asks for, in content order; empty for the mixer and the caravan's merchant.</summary>
        public List<string> Items { get; }
    }
}
