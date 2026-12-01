#nullable enable

using System.Linq;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation.Content;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Chronicle
{
    /// <summary>
    /// <see cref="ChronicleScreenModel"/> (M1-04): the chapters by number, done, open or locked; the goals of each opened chapter in content
    /// order with their words and progress from the snapshot; Claim shown and on only for a completed goal not claimed yet; a claim on its way
    /// and a connection that forbids commands switch it off with a note.
    /// </summary>
    public sealed class ChronicleScreenModelTests
    {
        /// <summary>The real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>Before each test: the content.</summary>
        [SetUp]
        public void LoadContent()
        {
            _content = Content();
        }

        /// <summary>The model of <paramref name="chronicle"/> with nothing pending and commands allowed.</summary>
        private ChronicleScreenModel Model(ChronicleSnapshot? chronicle)
        {
            return ChronicleScreenModel.Create(_content, chronicle, null, CommandAvailability.Allowed);
        }

        /// <summary>Every chapter of the content is listed by number with its title, also the ones not opened yet.</summary>
        [Test]
        public void Chapters_AreInNumberOrderWithTheirTitles()
        {
            ChronicleScreenModel model = Model(Snapshot(_content, 1));

            Assert.That(model.Chapters.Select(chapter => chapter.Title), Is.EqualTo(new[]
            {
                "Chapter 1 · The Crossing", "Chapter 2 · Roads and Carriers", "Chapter 3 · Stone and the River", "Chapter 4 · Bread for the Town",
                "Chapter 5 · The Charter", "Chapter 6 · A Free Town",
            }));
        }

        /// <summary>With chapter 2 open, chapter 1 is done, chapter 2 open with its goals, and the later ones locked with no goals shown.</summary>
        [Test]
        public void Chapters_BeforeTheOpenOneAreDone_AfterItLocked()
        {
            ChronicleScreenModel model = Model(Snapshot(_content, 2));

            Assert.That(model.Chapters.Select(chapter => chapter.Status), Is.EqualTo(new[]
            {
                ChapterStatus.Done, ChapterStatus.Open, ChapterStatus.Locked, ChapterStatus.Locked, ChapterStatus.Locked, ChapterStatus.Locked,
            }));
            Assert.That(model.Chapters.Select(chapter => chapter.StatusText).Take(3), Is.EqualTo(new[] { "Complete", "0 / 8 done", "Locked" }));
            Assert.That(model.Chapters[2].Goals, Is.Empty);
            Assert.That(model.Chapters[1].Goals.Select(goal => goal.Id).First(), Is.EqualTo("c2_courier_station"));
        }

        /// <summary>The open chapter's goals are in content order, each with its sentence, its reward and its progress from the snapshot.</summary>
        [Test]
        public void Goals_AreInContentOrderWithWordsAndProgress()
        {
            ChronicleScreenModel model = Model(Snapshot(_content, 1, Goal("c1_logs", 1, 4, 10)));

            ChapterModel chapter = model.Chapters[0];
            Assert.That(chapter.Goals.Select(goal => goal.Id), Is.EqualTo(new[]
            {
                "c1_name_town", "c1_cottage", "c1_woodcutter", "c1_logs", "c1_scriptorium", "c1_trade_charter", "c1_planks", "c1_first_coins",
            }));
            GoalCardModel logs = chapter.Goals[3];
            Assert.That((logs.Text, logs.RewardText, logs.ProgressText, logs.Status), Is.EqualTo(("Produce 10 Logs", "50 Coins", "4 / 10", GoalStatus.Open)));
        }

        /// <summary>
        /// Claim is shown and on only for a completed goal whose reward is not claimed yet: an open goal and a claimed one have none. The chapter
        /// counts its completed goals.
        /// </summary>
        [Test]
        public void Claim_IsOnlyForACompletedUnclaimedGoal()
        {
            ChronicleScreenModel model = Model(Snapshot(
                _content, 1, Goal("c1_cottage", 1, 1, 1, 30), Goal("c1_woodcutter", 1, 1, 1, 40, 50)));

            GoalCardModel open = model.Chapters[0].Goals[0];
            GoalCardModel completed = model.Chapters[0].Goals[1];
            GoalCardModel claimed = model.Chapters[0].Goals[2];
            Assert.That((open.Status, open.ShowsClaim, open.ClaimEnabled), Is.EqualTo((GoalStatus.Open, false, false)));
            Assert.That((completed.Status, completed.ShowsClaim, completed.ClaimEnabled, completed.ProgressText), Is.EqualTo((GoalStatus.Completed, true, true, "Ready to claim")));
            Assert.That((claimed.Status, claimed.ShowsClaim, claimed.ClaimEnabled, claimed.ProgressText), Is.EqualTo((GoalStatus.Claimed, false, false, "Claimed")));
            Assert.That(model.Chapters[0].StatusText, Is.EqualTo("2 / 8 done"));
            Assert.That(model.ClaimableCount, Is.EqualTo(1));
        }

        /// <summary>A goal of a done chapter whose reward was never claimed can still be claimed, and counts as claimable.</summary>
        [Test]
        public void Claim_StaysOpenForAGoalOfADoneChapter()
        {
            ChronicleScreenModel model = Model(Snapshot(_content, 2, Goal("c1_planks", 1, 5, 5, 100)));

            GoalCardModel planks = model.Chapters[0].Goals.Single(goal => goal.Id == "c1_planks");
            Assert.That((planks.ShowsClaim, planks.ClaimEnabled), Is.EqualTo((true, true)));
            Assert.That(model.ClaimableCount, Is.EqualTo(1));
        }

        /// <summary>The goal whose claim is on its way has its button off with a note; another completed goal can still be claimed.</summary>
        [Test]
        public void Claim_OnItsWay_IsOffForThatGoalOnly()
        {
            ChronicleSnapshot chronicle = Snapshot(_content, 1, Goal("c1_cottage", 1, 1, 1, 30), Goal("c1_woodcutter", 1, 1, 1, 40));

            ChronicleScreenModel model = ChronicleScreenModel.Create(_content, chronicle, "c1_cottage", CommandAvailability.Allowed);

            GoalCardModel cottage = model.Chapters[0].Goals[1];
            GoalCardModel woodcutter = model.Chapters[0].Goals[2];
            Assert.That((cottage.ShowsClaim, cottage.ClaimEnabled, cottage.ClaimNote), Is.EqualTo((true, false, "Claiming…")));
            Assert.That((woodcutter.ClaimEnabled, woodcutter.ClaimNote), Is.EqualTo((true, string.Empty)));
        }

        /// <summary>While the connection forbids commands, every Claim is off and says why (M0-55).</summary>
        [Test]
        public void Claim_WhileOffline_IsOffWithTheReason()
        {
            ChronicleSnapshot chronicle = Snapshot(_content, 1, Goal("c1_cottage", 1, 1, 1, 30));

            ChronicleScreenModel model = ChronicleScreenModel.Create(_content, chronicle, null, CommandAvailability.For(ConnectionState.Offline));

            GoalCardModel cottage = model.Chapters[0].Goals[1];
            Assert.That((cottage.ShowsClaim, cottage.ClaimEnabled, cottage.ClaimNote), Is.EqualTo((true, false, CommandAvailability.OfflineReason)));
        }

        /// <summary>An answer without a Chronicle (an older server) shows every chapter locked and nothing to claim.</summary>
        [Test]
        public void NoChronicle_EveryChapterIsLocked()
        {
            ChronicleScreenModel model = Model(null);

            Assert.That(model.Chapters.All(chapter => chapter.Status == ChapterStatus.Locked && chapter.Goals.Count == 0), Is.True);
            Assert.That(model.ClaimableCount, Is.EqualTo(0));
        }

        /// <summary>Two models of the same input are equal, so the screen skips a refresh that would change nothing.</summary>
        [Test]
        public void Create_TheSameInput_GivesEqualModels()
        {
            ChronicleSnapshot chronicle = Snapshot(_content, 1, Goal("c1_cottage", 1, 1, 1, 30));

            Assert.That(Model(chronicle), Is.EqualTo(Model(chronicle)));
            Assert.That(Model(chronicle), Is.Not.EqualTo(Model(Snapshot(_content, 1))));
        }
    }
}
