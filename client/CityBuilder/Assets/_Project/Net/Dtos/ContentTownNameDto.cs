#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>The town-name rules of <c>GET /content</c> (M1-06, <c>05</c> Content): the lengths, the words no name may hold and the default name.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentTownNameDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentTownNameDto(int minLength, int maxLength, List<string> deny, string defaultName)
        {
            MinLength = minLength;
            MaxLength = maxLength;
            Deny = deny;
            DefaultName = defaultName;
        }

        /// <summary>The fewest characters of a name.</summary>
        public int MinLength { get; }

        /// <summary>The most characters of a name.</summary>
        public int MaxLength { get; }

        /// <summary>Words no name may contain, in any case; lower case.</summary>
        public List<string> Deny { get; }

        /// <summary>The name a town has until its player names it.</summary>
        public string DefaultName { get; }
    }
}
