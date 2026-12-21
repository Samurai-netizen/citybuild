using CityBuilder.Domain.Metrics;
using CityBuilder.Simulation.Content;

namespace CityBuilder.MetricsReport;

/// <summary>
/// Operations summary of Era I onboarding (M1-13 part C): registered players, completion of each Chapter 1 tutorial goal, players who
/// claimed all of Chapter 1, aggregate Day 1 / Day 3 / Day 7 retention across eligible players, and stalls grouped by refusal reason.
/// </summary>
public static class TutorialSummary
{
    /// <summary>The wire event type recorded when a player claims a Chronicle goal reward.</summary>
    private const string _claimGoalEvent = PlayerEventTypes.CommandPrefix + "claim-goal-reward";

    /// <summary>Computes the Era I onboarding, retention, and stalls summary from the loaded population and game content.</summary>
    /// <param name="context">The report population and clock.</param>
    /// <param name="content">The loaded game content defining Chapter 1 and its tutorial goals.</param>
    /// <returns>The computed onboarding, retention, and stalls numbers.</returns>
    public static TutorialSummaryReport Build(ReportContext context, GameContent content)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(content);

        int registered = context.Population;
        ChapterDefinition? chapter1 = content.Chapters.FirstOrDefault(chapter => chapter.Number == 1);
        string[] goalIds = chapter1 is null
            ? []
            : [.. chapter1.Goals.Select(goal => goal.Id.Value)];

        Dictionary<string, int> goalCounts = goalIds.ToDictionary(id => id, _ => 0, StringComparer.Ordinal);
        int claimedChapter1 = 0;

        foreach (PlayerTimeline timeline in context.Timelines)
        {
            HashSet<string> claimedByPlayer = new(StringComparer.Ordinal);
            foreach (MetricsEvent ev in timeline.Events)
            {
                if (ev.EventType == _claimGoalEvent
                    && ev.Outcome == PlayerEventTypes.OutcomeAccepted
                    && ev.Detail is not null
                    && goalCounts.ContainsKey(ev.Detail))
                {
                    claimedByPlayer.Add(ev.Detail);
                }
            }

            foreach (string goalId in claimedByPlayer)
            {
                goalCounts[goalId]++;
            }

            if (goalIds.Length > 0 && claimedByPlayer.Count == goalIds.Length)
            {
                claimedChapter1++;
            }
        }

        TutorialGoalRow[] tutorialGoals =
        [
            .. goalIds.Select(id => new TutorialGoalRow(id, goalCounts[id], context.Percent(goalCounts[id], registered))),
        ];

        RetentionDaySummary[] retention = BuildRetention(context);
        StallReasonRow[] stalls = BuildStallsByReason(context);

        return new TutorialSummaryReport(
            registered,
            tutorialGoals,
            claimedChapter1,
            context.Percent(claimedChapter1, registered),
            retention,
            stalls);
    }

    /// <summary>Computes aggregate Day 1, Day 3, and Day 7 retention across all players whose return day has closed.</summary>
    /// <param name="context">The report population and clock.</param>
    /// <returns>One summary row per return day in <see cref="Returns.Days"/>.</returns>
    private static RetentionDaySummary[] BuildRetention(ReportContext context)
    {
        var rows = new RetentionDaySummary[Returns.Days.Count];
        for (int index = 0; index < Returns.Days.Count; index++)
        {
            int day = Returns.Days[index];
            int eligible = 0;
            int returned = 0;

            foreach (PlayerTimeline timeline in context.Timelines)
            {
                DateOnly createdDay = DateOnly.FromDateTime(timeline.Player.CreatedAt.UtcDateTime);
                DateTimeOffset start = new(createdDay.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
                DateTimeOffset from = start.AddDays(day);
                DateTimeOffset to = from.AddDays(1);
                if (to > context.Now)
                {
                    continue;
                }

                eligible++;
                if (timeline.Events.Any(ev =>
                        ev.EventType == PlayerEventTypes.SessionStart && ev.CreatedAt >= from && ev.CreatedAt < to))
                {
                    returned++;
                }
            }

            Rate rate = eligible == 0 ? new Rate(null, true) : context.Percent(returned, eligible);
            rows[index] = new RetentionDaySummary(day, eligible, returned, rate);
        }

        return rows;
    }

    /// <summary>Groups refused commands by error reason code across the population.</summary>
    /// <param name="context">The report population.</param>
    /// <returns>Stall reasons ordered by affected players descending, total times descending, then code ascending.</returns>
    private static StallReasonRow[] BuildStallsByReason(ReportContext context)
    {
        var byReason = new Dictionary<string, (int Players, long Times)>(StringComparer.Ordinal);
        foreach (PlayerTimeline timeline in context.Timelines)
        {
            var perPlayer = new Dictionary<string, long>(StringComparer.Ordinal);
            foreach (MetricsEvent ev in timeline.Events)
            {
                if (!ev.EventType.StartsWith(PlayerEventTypes.CommandPrefix, StringComparison.Ordinal)
                    || ev.Outcome is null
                    || ev.Outcome == PlayerEventTypes.OutcomeAccepted)
                {
                    continue;
                }

                perPlayer[ev.Outcome] = perPlayer.GetValueOrDefault(ev.Outcome) + 1;
            }

            foreach ((string reason, long times) in perPlayer)
            {
                (int players, long totalTimes) = byReason.GetValueOrDefault(reason);
                byReason[reason] = (players + 1, totalTimes + times);
            }
        }

        return
        [
            .. byReason
                .Select(pair => new StallReasonRow(
                    pair.Key,
                    pair.Value.Players,
                    context.Percent(pair.Value.Players, context.Population),
                    pair.Value.Times))
                .OrderByDescending(row => row.Players)
                .ThenByDescending(row => row.Times)
                .ThenBy(row => row.Reason, StringComparer.Ordinal),
        ];
    }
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
