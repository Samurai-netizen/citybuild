namespace CityBuilder.Api.Contracts;

/// <summary>A goal of a <see cref="ContentChapter"/>, as the content file writes it (M1-04).</summary>
/// <param name="Id">The goal's id, JSON <c>id</c>: what <c>claim-goal-reward</c> names.</param>
/// <param name="Advisor">The advisor who gives it, JSON <c>advisor</c>, a content id the client turns into a name and portrait (M1-07).</param>
/// <param name="Condition">What completes it, JSON <c>condition</c>.</param>
/// <param name="Coins">The reward's coins, JSON <c>coins</c>; 0 for none.</param>
/// <param name="Decoration">The reward's decoration id, JSON <c>decoration</c>; <see langword="null"/> for none.</param>
public sealed record ContentGoal(string Id, string Advisor, ContentGoalCondition Condition, long Coins, string? Decoration);
