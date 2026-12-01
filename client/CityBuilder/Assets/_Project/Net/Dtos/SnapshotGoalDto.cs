#nullable enable

using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One goal of the city's Chronicle (<c>05</c> Snapshot → <c>city.chronicle</c>, M1-04): its progress as the server counted it.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotGoalDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public SnapshotGoalDto(string id, int chapter, long current, long target, long? completedAt, long? claimedAt)
        {
            Id = id;
            Chapter = chapter;
            Current = current;
            Target = target;
            CompletedAt = completedAt;
            ClaimedAt = claimedAt;
        }

        /// <summary>The goal's content id, such as <c>c1_cottage</c>.</summary>
        public string Id { get; }

        /// <summary>The number of the goal's chapter.</summary>
        public int Chapter { get; }

        /// <summary>How far the goal is, at most <see cref="Target"/>.</summary>
        public long Current { get; }

        /// <summary>The value at which the goal completes.</summary>
        public long Target { get; }

        /// <summary>The city-clock second the goal completed, or <c>null</c> while it is open.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? CompletedAt { get; }

        /// <summary>The city-clock second its reward was claimed, or <c>null</c> while it is not.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? ClaimedAt { get; }
    }
}
