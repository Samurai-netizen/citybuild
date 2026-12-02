#nullable enable

using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One decoration of <c>GET /content</c> (M1-04): a reward the city owns and later places (M1-06).</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentDecorationDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentDecorationDto(string id, string name)
        {
            Id = id;
            Name = name;
        }

        /// <summary>Its content id, such as <c>well</c>.</summary>
        public string Id { get; }

        /// <summary>Its display name.</summary>
        public string Name { get; }
    }
}
