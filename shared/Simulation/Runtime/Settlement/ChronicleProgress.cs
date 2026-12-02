#nullable enable
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// Completes Chronicle goals and opens chapters inside <see cref="Simulator.Advance"/> (<c>04</c> section 20, M1-04). It runs after every
    /// pass (the completions and starts of one second) in which something a goal reads changed, so a goal completes at the exact second the
    /// city meets it, and splitting the time changes nothing. Only the open chapter's goals complete, in the chapter's order; when its last
    /// goal completes, the next chapter opens in the same second and its goals are checked at once.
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
                bool done = true;
                for (int index = 0; index < chapter.Goals.Count; index++)
                {
                    GoalDefinition goal = chapter.Goals[index];
                    if (chronicle.TryGetGoal(goal.Id, out _))
                    {
                        continue;
                    }

                    if ((triggers & TriggersOf(goal.Condition.Kind)) != 0 && ChronicleQueries.IsMet(city, content, goal))
                    {
                        chronicle.Complete(goal.Id, time);
                        report.AddCompletedGoal(goal.Id);
                    }
                    else
                    {
                        done = false;
                    }
                }

                if (!done || chronicle.OpenChapter >= content.Chapters.Count)
                {
                    return;
                }

                chronicle.OpenChapterNumber(chronicle.OpenChapter + 1);
                triggers = ChronicleTriggers.All;
            }
        }

        /// <summary>The changes that can meet a condition kind; the rest (roads, routes, a name, the counters) change only by mutations.</summary>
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
                default:
                    return ChronicleTriggers.All & ~(ChronicleTriggers.Produced | ChronicleTriggers.Buildings | ChronicleTriggers.Research);
            }
        }
    }
}
