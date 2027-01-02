#nullable enable
using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// Completes Chronicle goals and opens chapters inside <see cref="Simulator.Advance"/> (<c>04</c> section 20, M1-04). It runs after every
    /// pass (the completions and starts of one second) in which something a goal reads changed, so a goal completes at the exact second the
    /// city meets it, and splitting the time changes nothing. Regular chapters advance in order. The Charter chapter
    /// opens independently when the Charter is earned, so it can progress alongside an unfinished regular chapter.
    /// </summary>
    internal static class ChronicleProgress
    {
        /// <summary>Checks the open chapter's goals at <paramref name="time"/> (opening chapter 1 first when none is open).</summary>
        /// <param name="city">The city; its Chronicle changes in place.</param>
        /// <param name="content">The content, with its chapters.</param>
        /// <param name="time">The city-clock second of the pass.</param>
        /// <param name="report">Where completed goals are noted.</param>
        /// <param name="triggers">What changed in the pass: goals no change can meet are not checked.</param>
        public static void Update(CityState city, GameContent content, long time, SettlementReportBuilder report, ChronicleTriggers triggers)
        {
            if (content.Chapters.Count == 0)
            {
                return;
            }

            ChronicleState chronicle = city.Chronicle;
            if (chronicle.OpenChapter == 0)
            {
                chronicle.OpenChapterNumber(1);
                triggers = ChronicleTriggers.All;
            }

            while (true)
            {
                ChapterDefinition chapter = content.Chapters[chronicle.OpenChapter - 1];
                if (!CompleteGoals(city, content, chapter, time, report, triggers)
                    || chronicle.OpenChapter >= content.Chapters.Count
                    || content.Chapters[chronicle.OpenChapter].OpensWithCharter)
                {
                    break;
                }

                chronicle.OpenChapterNumber(chronicle.OpenChapter + 1);
                triggers = ChronicleTriggers.All;
            }

            if (content.CharterChapter is ChapterDefinition epilogue && city.CharteredAt is long charteredAt)
            {
                CompleteGoals(city, content, epilogue, time, report, charteredAt == time ? ChronicleTriggers.All : triggers);
            }
        }

        /// <summary>Records newly met goals in chapter order and reports whether all its goals are complete.</summary>
        private static bool CompleteGoals(CityState city, GameContent content, ChapterDefinition chapter, long time,
            SettlementReportBuilder report, ChronicleTriggers triggers)
        {
            bool done = true;
            for (int index = 0; index < chapter.Goals.Count; index++)
            {
                GoalDefinition goal = chapter.Goals[index];
                if (city.Chronicle.TryGetGoal(goal.Id, out _))
                {
                    continue;
                }

                if (ReadsChange(goal, triggers) && ChronicleQueries.IsMet(city, content, goal))
                {
                    city.Chronicle.Complete(goal.Id, time);
                    report.AddCompletedGoal(goal.Id);
                }
                else
                {
                    done = false;
                }
            }

            return done;
        }

        /// <summary>Finds the next positive consumption threshold among accessible, incomplete goals for this supply.</summary>
        public static long? NextUpkeepThreshold(CityState city, GameContent content, ItemId item)
        {
            int chapter = city.Chronicle.OpenChapter;
            long? next = chapter > 0 && chapter <= content.Chapters.Count
                ? UpkeepThresholdIn(city.Chronicle, content.Chapters[chapter - 1], item) : null;
            if (city.CharteredAt.HasValue && content.CharterChapter is ChapterDefinition epilogue)
            {
                long? afterCharter = UpkeepThresholdIn(city.Chronicle, epilogue, item);
                if (afterCharter.HasValue)
                {
                    next = Math.Min(next ?? afterCharter.Value, afterCharter.Value);
                }
            }

            return next;
        }

        /// <summary>Finds the smallest number of additional units that can satisfy a condition in this chapter.</summary>
        private static long? UpkeepThresholdIn(ChronicleState chronicle, ChapterDefinition chapter, ItemId item)
        {
            long? next = null;
            for (int index = 0; index < chapter.Goals.Count; index++)
            {
                GoalDefinition goal = chapter.Goals[index];
                if (chronicle.TryGetGoal(goal.Id, out _))
                {
                    continue;
                }

                for (int conditionIndex = 0; conditionIndex < goal.Conditions.Count; conditionIndex++)
                {
                    GoalCondition condition = goal.Conditions[conditionIndex];
                    if (condition.Kind == GoalConditionKind.UpkeepConsumed && condition.Item == item)
                    {
                        long remaining = condition.Count - chronicle.UpkeepConsumedOf(item, condition.Scope);
                        if (remaining > 0 && (!next.HasValue || remaining < next))
                        {
                            next = remaining;
                        }
                    }
                }
            }

            return next;
        }

        /// <summary>Whether a change in this pass can meet any condition of the goal.</summary>
        private static bool ReadsChange(GoalDefinition goal, ChronicleTriggers triggers)
        {
            for (int index = 0; index < goal.Conditions.Count; index++)
            {
                if ((triggers & TriggersOf(goal.Conditions[index].Kind)) != 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The changes that can meet a condition kind.</summary>
        private static ChronicleTriggers TriggersOf(GoalConditionKind kind)
        {
            switch (kind)
            {
                case GoalConditionKind.Produced:
                    return ChronicleTriggers.Produced;
                case GoalConditionKind.ResearchDone:
                    return ChronicleTriggers.Research;
                case GoalConditionKind.BuildingCount:
                case GoalConditionKind.EveryTypeAtLevel:
                    return ChronicleTriggers.Buildings | ChronicleTriggers.Research;
                case GoalConditionKind.SuppliesDelivered:
                case GoalConditionKind.UpkeepConsumed:
                    return ChronicleTriggers.Pantry;
                case GoalConditionKind.TilesDiscovered:
                    return ChronicleTriggers.Survey;
                default:
                    return ChronicleTriggers.Mutation;
            }
        }
    }
}
