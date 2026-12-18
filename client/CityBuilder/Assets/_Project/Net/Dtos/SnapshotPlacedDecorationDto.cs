#nullable enable

using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One decoration standing on the map, in the snapshot's <c>placedDecorations</c> (M1-06, <c>05</c> Snapshot).</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotPlacedDecorationDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public SnapshotPlacedDecorationDto(string id, int x, int y)
        {
            Id = id;
            X = x;
            Y = y;
        }

        /// <summary>The decoration's content id.</summary>
        public string Id { get; }

        /// <summary>The tile's column.</summary>
        public int X { get; }

        /// <summary>The tile's row.</summary>
        public int Y { get; }
    }
}
