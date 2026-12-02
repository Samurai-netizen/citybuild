#nullable enable

using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Simulation.Content;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Chronicle
{
    /// <summary>
    /// <see cref="ChronicleTrackerModel"/> (M1-04), the goal tracker under the HUD that opens the Chronicle: the first unfinished goal of the open
    /// chapter in content order with its progress, the count of rewards ready to claim, and the plain title when no goal is left.
    /// </summary>
    public sealed class ChronicleTrackerModelTests
    {
        /// <summary>The real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>Before each test: the content.</summary>
        [SetUp]
        public void LoadContent()
        {
            _content = Content();
        }

        /// <summary>The first goal of the open chapter that is not completed, in content order: completed goals before it are skipped.</summary>
        [Test]
        public void Create_ShowsTheFirstUnfinishedGoal()
        {
            ChronicleTrackerModel model = ChronicleTrackerModel.Create(_content, Snapshot(
                _content, 1, Goal("c1_name_town", 1, 1, 1, 5), Goal("c1_cottage", 1, 1, 1, 30, 31)));

            Assert.That((model.GoalId, model.Title, model.ProgressText), Is.EqualTo(("c1_woodcutter", "Build a Woodcutter's Hut", "0 / 1")));
            Assert.That(model.IsShown, Is.True);
        }

        /// <summary>The progress is the snapshot's: four of ten logs.</summary>
        [Test]
        public void Create_ShowsTheGoalsProgress()
        {
            ChronicleTrackerModel model = ChronicleTrackerModel.Create(_content, Snapshot(
                _content, 1, Goal("c1_name_town", 1, 1, 1, 5), Goal("c1_cottage", 1, 1, 1, 6), Goal("c1_woodcutter", 1, 1, 1, 7), Goal("c1_logs", 1, 4, 10)));

            Assert.That((model.Title, model.ProgressText), Is.EqualTo(("Produce 10 Logs", "4 / 10")));
        }

        /// <summary>Completed rewards not claimed yet are counted, so the tracker can show a badge.</summary>
        [Test]
        public void Create_CountsTheRewardsReadyToClaim()
        {
            ChronicleTrackerModel model = ChronicleTrackerModel.Create(_content, Snapshot(
                _content, 1, Goal("c1_name_town", 1, 1, 1, 5), Goal("c1_cottage", 1, 1, 1, 30), Goal("c1_woodcutter", 1, 1, 1, 40, 41)));

            Assert.That(model.ReadyCount, Is.EqualTo(2));
        }

        /// <summary>When every goal of the open chapter is completed (the last chapter has no next), no goal is tracked: the tracker reads Chronicle.</summary>
        [Test]
        public void Create_NoUnfinishedGoal_ShowsTheTitleOnly()
        {
            var goals = new System.Collections.Generic.List<CityBuilder.Client.Core.GoalProgress>();
            foreach (GoalDefinition goal in _content.Chapters[5].Goals)
            {
                goals.Add(Goal(goal.Id.Value, 6, 1, 1, 9, 9));
            }

            ChronicleTrackerModel model = ChronicleTrackerModel.Create(_content, Snapshot(_content, 6, goals.ToArray()));

            Assert.That((model.GoalId, model.Title, model.ProgressText, model.IsShown), Is.EqualTo(((string?)null, ChronicleTrackerModel.ChronicleTitle, string.Empty, true)));
        }

        /// <summary>An answer without a Chronicle still shows the button with its title; content without chapters (M0) shows no tracker.</summary>
        [Test]
        public void Create_WithoutAChronicle_ShowsTheTitle_WithoutChaptersNothing()
        {
            ChronicleTrackerModel none = ChronicleTrackerModel.Create(_content, null);
            ChronicleTrackerModel m0 = ChronicleTrackerModel.Create(CityTestData.SnapshotsContent(), null);

            Assert.That((none.Title, none.IsShown), Is.EqualTo((ChronicleTrackerModel.ChronicleTitle, true)));
            Assert.That(m0.IsShown, Is.False);
        }
    }
}
