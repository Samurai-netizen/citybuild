#nullable enable

using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>A whole-number range of <c>GET /content</c>'s merchant orders (M1-05): a count of kinds, an amount or a markup, both ends included.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class ContentRangeDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public ContentRangeDto(long min, long max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>The lowest value.</summary>
        public long Min { get; }

        /// <summary>The highest value.</summary>
        public long Max { get; }
    }
}
