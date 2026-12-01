namespace CityBuilder.Api.Contracts;

/// <summary>A chapter of the Chronicle in <see cref="ContentResponse"/>, as the content file writes it (M1-04, <c>04</c> section 20).</summary>
/// <param name="Number">The chapter's number, JSON <c>number</c>, from 1.</param>
/// <param name="Name">Its name for players, JSON <c>name</c>.</param>
/// <param name="Goals">Its goals, JSON <c>goals</c>, in the content file's order (the story's).</param>
public sealed record ContentChapter(int Number, string Name, IReadOnlyList<ContentGoal> Goals);
