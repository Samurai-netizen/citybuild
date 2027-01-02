using System.Text.Json.Serialization;

namespace CityBuilder.Api.Contracts;

/// <summary>The <c>research</c> object of a <see cref="SnapshotCity"/>: the research slot and what is completed (<c>core-instructions/25-eras-and-research.md</c>).</summary>
/// <param name="ActiveId">The research node running, JSON <c>activeId</c>; <see langword="null"/> when the slot is free.</param>
/// <param name="StartedAt">The city-clock second the running research's timer started, JSON <c>startedAt</c>; <see langword="null"/> when none runs
/// or it waits for goods.</param>
/// <param name="EndsAt">The city-clock second the running research completes, JSON <c>endsAt</c>; <see langword="null"/> when none runs or it waits
/// for goods or workers.</param>
/// <param name="Needs">What the running research still needs at the science building, JSON <c>needs</c>: item id to quantity, by item id;
/// empty when its timer runs or none runs (CR-0008).</param>
/// <param name="Completed">The ids of the completed research, JSON <c>completed</c>, in ordinal id order.</param>
/// <param name="Work">The current labor segment, or null for a fixed timer or a research awaiting delivery.</param>
/// <param name="Prepared">The funded node waiting for the active slot, when there is one.</param>
public sealed record SnapshotResearch(
    string? ActiveId, long? StartedAt, long? EndsAt, IReadOnlyDictionary<string, long> Needs, IReadOnlyList<string> Completed,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SnapshotResearchWork? Work = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SnapshotPreparedResearch? Prepared = null);

/// <summary>Research progress since the most recent change of staffing.</summary>
/// <param name="SegmentStartedAt">City-clock second from which the current research rate applies.</param>
/// <param name="Total">The full research cost in worker-seconds.</param>
/// <param name="Remaining">The work outstanding as of the segment start.</param>
/// <param name="Workers">The assigned workers, zero while work is paused.</param>
/// <param name="SpeedPermille">Founding research speed in thousandths of normal, or null for a legacy catalog.</param>
/// <param name="RemainingFraction">Founding research fraction of a worker-second, in thousandths.</param>
public sealed record SnapshotResearchWork(
    long SegmentStartedAt, long Total, long Remaining, int Workers,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? SpeedPermille = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? RemainingFraction = null);
