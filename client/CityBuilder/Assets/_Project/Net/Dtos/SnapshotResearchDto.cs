#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>The city's research (<c>05</c> Snapshot): the running node, if any, and the completed ones.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotResearchDto
    {
        /// <summary>Creates the DTO. Newtonsoft calls this constructor with the JSON members of the same names, so the object is never half filled.</summary>
        [JsonConstructor]
        public SnapshotResearchDto(string? activeId, long? startedAt, long? endsAt, Dictionary<string, long> needs, List<string> completed,
            SnapshotResearchWorkDto? work = null)
        {
            ActiveId = activeId;
            StartedAt = startedAt;
            EndsAt = endsAt;
            Needs = needs;
            Completed = completed;
            Work = work;
        }

        /// <summary>The id of the research running now, or <c>null</c> when the one slot is free.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? ActiveId { get; }

        /// <summary>City-clock second the running research's timer started, or <c>null</c> when none runs or it waits for goods.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? StartedAt { get; }

        /// <summary>City-clock second the running research completes, or <c>null</c> when none runs or it waits for goods or workers.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? EndsAt { get; }

        /// <summary>Item id to what the running research still needs at the science building; empty when its timer runs (CR-0008).</summary>
        public Dictionary<string, long> Needs { get; }

        /// <summary>Ids of the completed research, sorted by id (ordinal).</summary>
        public List<string> Completed { get; }

        /// <summary>The current labor segment, omitted for fixed timers and research awaiting delivery.</summary>
        [JsonProperty(Required = Required.Default)]
        public SnapshotResearchWorkDto? Work { get; }
    }

    /// <summary>The labor and staffing used to predict research progress.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotResearchWorkDto
    {
        /// <summary>Reads the current segment from the server's snapshot.</summary>
        [JsonConstructor]
        public SnapshotResearchWorkDto(long segmentStartedAt, long total, long remaining, int workers)
        {
            SegmentStartedAt = segmentStartedAt;
            Total = total;
            Remaining = remaining;
            Workers = workers;
        }

        /// <summary>The city clock at the last staffing change.</summary>
        public long SegmentStartedAt { get; }

        /// <summary>The full research requirement in worker-seconds.</summary>
        public long Total { get; }

        /// <summary>The research remaining at the start of this segment, in worker-seconds.</summary>
        public long Remaining { get; }

        /// <summary>The workers contributing during this segment.</summary>
        public int Workers { get; }
    }
}
