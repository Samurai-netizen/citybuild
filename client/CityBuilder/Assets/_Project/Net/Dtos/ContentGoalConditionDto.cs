#nullable enable

using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>
    /// A goal's condition in <c>GET /content</c> (M1-04, <c>04</c> section 20): its kind and the values that kind uses; the others are
    /// <c>null</c>. The kind stays text: the engine's content factory refuses one it does not know.
    /// </summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentGoalConditionDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentGoalConditionDto(string kind, string? building, int? minLevel, long? count, string? item, string? research, string? road)
        {
            Kind = kind;
            Building = building;
            MinLevel = minLevel;
            Count = count;
            Item = item;
            Research = research;
            Road = road;
        }

        /// <summary>The kind, such as <c>buildingCount</c> or <c>produced</c>.</summary>
        public string Kind { get; }

        /// <summary>The building type it counts, or <c>null</c>.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? Building { get; }

        /// <summary>The lowest level that counts, or <c>null</c>.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public int? MinLevel { get; }

        /// <summary>How many it takes, or <c>null</c>.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? Count { get; }

        /// <summary>The item produced, or <c>null</c>.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? Item { get; }

        /// <summary>The research to complete, or <c>null</c>.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? Research { get; }

        /// <summary>The road kind of the tiles (<c>road</c> or <c>bridge</c>), or <c>null</c>.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? Road { get; }
    }
}
