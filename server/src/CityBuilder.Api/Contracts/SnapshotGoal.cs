namespace CityBuilder.Api.Contracts;

/// <summary>One goal of the snapshot's <see cref="SnapshotChronicle"/>: its progress and its times (M1-04).</summary>
/// <param name="Id">The goal's id, JSON <c>id</c>, a goal id of the content.</param>
/// <param name="Chapter">The goal's chapter number, JSON <c>chapter</c>.</param>
/// <param name="Current">The progress, JSON <c>current</c>: what counts toward the goal now, at most <paramref name="Target"/>; a completed
/// goal shows its target.</param>
/// <param name="Target">What completes it, JSON <c>target</c> (1 for a yes-or-no goal; for every type at a level, the city's era's type count).</param>
/// <param name="CompletedAt">The city second it completed, JSON <c>completedAt</c>; <see langword="null"/> until it does.</param>
/// <param name="ClaimedAt">The city second its reward was claimed, JSON <c>claimedAt</c>; <see langword="null"/> until it is.</param>
public sealed record SnapshotGoal(string Id, int Chapter, long Current, long Target, long? CompletedAt, long? ClaimedAt);
