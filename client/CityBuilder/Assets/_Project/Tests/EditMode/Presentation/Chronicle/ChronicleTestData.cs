#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Core;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Chronicle
{
    /// <summary>
    /// What the Chronicle tests (M1-04) arrange: the real Era I content of the fixtures (six chapters) and a Chronicle as the server would send
    /// it, built from that content so every goal of every opened chapter is listed.
    /// </summary>
    public static class ChronicleTestData
    {
        /// <summary>The real content of the fixtures (<c>content.json</c>, <c>era1-3</c>).</summary>
        public static GameContent Content()
        {
            return CityTestData.Content();
        }

        /// <summary>One goal's progress as the server sends it.</summary>
        /// <param name="id">The goal id.</param>
        /// <param name="chapter">Its chapter.</param>
        /// <param name="current">How far it is.</param>
        /// <param name="target">Where it completes.</param>
        /// <param name="completedAt">The second it completed, or null.</param>
        /// <param name="claimedAt">The second its reward was claimed, or null.</param>
        public static GoalProgress Goal(string id, int chapter, long current, long target, long? completedAt = null, long? claimedAt = null)
        {
            return new GoalProgress(new GoalId(id), chapter, current, target, completedAt, claimedAt);
        }

        /// <summary>
        /// A Chronicle with <paramref name="openChapter"/> open: every goal of the chapters up to it in content order, each one of
        /// <paramref name="goals"/> as given, every other goal of an earlier chapter completed and claimed at second 0, and every other goal of
        /// the open chapter at 0 of its count (1 when it has none).
        /// </summary>
        /// <param name="content">The content whose chapters are listed.</param>
        /// <param name="openChapter">The open chapter.</param>
        /// <param name="goals">The goals that differ from the default.</param>
        public static ChronicleSnapshot Snapshot(GameContent content, int openChapter, params GoalProgress[] goals)
        {
            var given = new Dictionary<GoalId, GoalProgress>();
            foreach (GoalProgress goal in goals)
            {
                given[goal.Id] = goal;
            }

            var listed = new List<GoalProgress>();
            foreach (ChapterDefinition chapter in content.Chapters)
            {
                if (chapter.Number > openChapter)
                {
                    continue;
                }

                foreach (GoalDefinition goal in chapter.Goals)
                {
                    long target = goal.Condition.Count > 0 ? goal.Condition.Count : 1;
                    listed.Add(given.TryGetValue(goal.Id, out GoalProgress? progress)
                        ? progress
                        : chapter.Number < openChapter
                            ? new GoalProgress(goal.Id, chapter.Number, target, target, 0, 0)
                            : new GoalProgress(goal.Id, chapter.Number, 0, target, null, null));
                }
            }

            return new ChronicleSnapshot(openChapter, listed);
        }
    }
}
