using CityBuilder.Simulation.Content;

namespace CityBuilder.MetricsReport;

/// <summary>
/// Operations summary of Era I onboarding (M1-13 part C): registered players, completion of each Chapter 1 tutorial goal, players who
/// claimed all of Chapter 1, aggregate Day 1 / Day 3 / Day 7 retention across eligible players, and stalls grouped by refusal reason.
/// </summary>
public static class TutorialSummary
{
    /// <summary>Computes the Era I onboarding, retention, and stalls summary from the loaded population and game content.</summary>
    /// <param name="context">The report population and clock.</param>
    /// <param name="content">The loaded game content defining Chapter 1 and its tutorial goals.</param>
    /// <returns>The computed onboarding, retention, and stalls numbers.</returns>
    public static TutorialSummaryReport Build(ReportContext context, GameContent content) =>
        throw new NotImplementedException();
}

/// <summary>Hand-checkable operations summary of Era I onboarding, retention, and stalls.</summary>
/// <param name="Registered">Total registered players in the loaded population.</param>
/// <param name="TutorialGoals">Per Chapter 1 goal (in content order), how many players claimed it.</param>
/// <param name="ClaimedChapter1">Players who claimed every goal of Chapter 1.</param>
/// <param name="ClaimedChapter1Rate">Share of registered players who claimed all of Chapter 1.</param>
/// <param name="Retention">Aggregate retention counts and shares for Day 1, Day 3, and Day 7 across eligible cohorts.</param>
/// <param name="StallsByReason">Refused commands aggregated by error reason code, most affected players first.</param>
public sealed record TutorialSummaryReport(
    int Registered,
    IReadOnlyList<TutorialGoalRow> TutorialGoals,
    int ClaimedChapter1,
    Rate ClaimedChapter1Rate,
    IReadOnlyList<RetentionDaySummary> Retention,
    IReadOnlyList<StallReasonRow> StallsByReason);

/// <summary>One Chapter 1 tutorial goal's completion count and share of registered players.</summary>
/// <param name="GoalId">The content goal id.</param>
/// <param name="Players">Players who claimed this goal.</param>
/// <param name="Share">Share of registered players.</param>
public sealed record TutorialGoalRow(string GoalId, int Players, Rate Share);

/// <summary>Aggregate retention for one return day (1, 3, or 7) across all players whose return window has closed.</summary>
/// <param name="Day">Days after the UTC registration day (1, 3, or 7).</param>
/// <param name="EligiblePlayers">Players whose target UTC day has ended at the report clock.</param>
/// <param name="ReturnedPlayers">Eligible players with a <c>session.start</c> on that UTC day.</param>
/// <param name="Rate">Returned share of eligible players, or none if no cohort is eligible yet.</param>
public sealed record RetentionDaySummary(int Day, int EligiblePlayers, int ReturnedPlayers, Rate Rate);

/// <summary>Refused commands grouped by their rule refusal reason code.</summary>
/// <param name="Reason">The error code recorded in <c>player_events.outcome</c>.</param>
/// <param name="Players">Distinct players who hit this refusal.</param>
/// <param name="Share">Share of registered players.</param>
/// <param name="Times">Total occurrences of this refusal across all players.</param>
public sealed record StallReasonRow(string Reason, int Players, Rate Share, long Times);
