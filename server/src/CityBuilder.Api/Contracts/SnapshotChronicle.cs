namespace CityBuilder.Api.Contracts;

/// <summary>
/// The <c>chronicle</c> object of a <see cref="SnapshotCity"/> (core-instructions/05-api-contract.md, M1-04; <c>04</c> section 20): the open
/// chapter and the progress of every goal of every opened chapter. The chapters, names and rewards are the content's (<c>GET /content</c>).
/// </summary>
/// <param name="OpenChapter">The highest chapter opened, JSON <c>openChapter</c>; 0 until the first settle of content with chapters.</param>
/// <param name="Goals">Every goal of every opened chapter, JSON <c>goals</c>: by chapter, then in the content's order.</param>
public sealed record SnapshotChronicle(int OpenChapter, IReadOnlyList<SnapshotGoal> Goals);
