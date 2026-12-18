#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// What the Chronicle screen (M1-04) says: every chapter of the content by number, done, open or locked, and for each opened chapter its
    /// goals in content order with their words, their progress from the snapshot, and a Claim button that shows only for a completed goal whose
    /// reward waits. Claim is off, with a note, for the goal whose claim is on its way and for every goal while the connection forbids commands
    /// (M0-55). It is made from the content, the snapshot's Chronicle and the id of a claim still on its way, and counts nothing itself: the
    /// server's numbers are shown as sent. Immutable; two models that say the same compare equal. No Unity objects.
    /// </summary>
    public sealed class ChronicleScreenModel : IEquatable<ChronicleScreenModel>
    {
        /// <summary>The screen's title.</summary>
        public static string TitleText => Loc.Get("chronicle.title");

        /// <summary>The progress words of a completed goal whose reward waits.</summary>
        public static string ReadyText => Loc.Get("chronicle.ready");

        /// <summary>The progress words of a goal whose reward was claimed.</summary>
        public static string ClaimedText => Loc.Get("chronicle.claimed");

        /// <summary>The note under the Claim button of the goal whose claim is on its way.</summary>
        public static string ClaimingText => Loc.Get("chronicle.claiming");

        /// <summary>The status of a chapter whose goals are all completed.</summary>
        public static string CompleteText => Loc.Get("chronicle.complete");

        /// <summary>The status of a chapter not opened yet.</summary>
        public static string LockedText => Loc.Get("chronicle.locked");

        /// <summary>Creates a model from its parts; use <see cref="Create"/>.</summary>
        private ChronicleScreenModel(IReadOnlyList<ChapterModel> chapters, int claimableCount)
        {
            Chapters = chapters;
            ClaimableCount = claimableCount;
        }

        /// <summary>Every chapter of the content, by number.</summary>
        public IReadOnlyList<ChapterModel> Chapters { get; }

        /// <summary>How many completed goals have a reward waiting, over every chapter.</summary>
        public int ClaimableCount { get; }

        /// <summary>Makes the screen's words.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="chronicle">The Chronicle of the newest snapshot, or null for an answer without one (every chapter is then locked).</param>
        /// <param name="pendingGoalId">The goal of a claim on its way to the server, or null when none is.</param>
        /// <param name="availability">Whether a command may be sent now.</param>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
        public static ChronicleScreenModel Create(GameContent content, ChronicleSnapshot? chronicle, string? pendingGoalId, CommandAvailability availability)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            int openChapter = chronicle?.OpenChapter ?? 0;
            var chapters = new List<ChapterModel>(content.Chapters.Count);
            int claimable = 0;
            var ordered = new List<ChapterDefinition>(content.Chapters);
            ordered.Sort((left, right) => left.Number.CompareTo(right.Number));
            foreach (ChapterDefinition chapter in ordered)
            {
                string chapterName = Loc.ChapterTitle(chapter.Number, chapter.Name);
                string title = Loc.Format("chronicle.chapter_title", chapter.Number.ToString(CultureInfo.InvariantCulture), chapterName);
                if (chronicle == null || chapter.Number > openChapter)
                {
                    chapters.Add(new ChapterModel(chapter.Number, title, ChapterStatus.Locked, LockedText, Array.Empty<GoalCardModel>()));
                    continue;
                }

                var goals = new List<GoalCardModel>(chapter.Goals.Count);
                int completed = 0;
                foreach (GoalDefinition goal in chapter.Goals)
                {
                    GoalCardModel card = Card(content, goal, chronicle.Find(goal.Id), pendingGoalId, availability);
                    completed += card.Status == GoalStatus.Open ? 0 : 1;
                    claimable += card.ShowsClaim ? 1 : 0;
                    goals.Add(card);
                }

                bool done = completed == goals.Count;
                string status = done
                    ? CompleteText
                    : Loc.Format("chronicle.chapter_done", completed.ToString(CultureInfo.InvariantCulture), goals.Count.ToString(CultureInfo.InvariantCulture));
                chapters.Add(new ChapterModel(chapter.Number, title, done ? ChapterStatus.Done : ChapterStatus.Open, status, goals));
            }

            return new ChronicleScreenModel(chapters, claimable);
        }

        /// <summary>
        /// The card of one goal of an opened chapter: its words, and its progress from <paramref name="progress"/> (a goal the snapshot does not
        /// list, which a real answer never has, shows as open with no numbers).
        /// </summary>
        private static GoalCardModel Card(GameContent content, GoalDefinition goal, GoalProgress? progress, string? pendingGoalId, CommandAvailability availability)
        {
            string text = GoalText.Of(content, goal);
            string reward = GoalText.Reward(content, goal);
            if (progress == null || !progress.IsCompleted)
            {
                string numbers = progress == null
                    ? string.Empty
                    : progress.Current.ToString(CultureInfo.InvariantCulture) + " / " + progress.Target.ToString(CultureInfo.InvariantCulture);
                return new GoalCardModel(goal.Id.Value, text, reward, numbers, GoalStatus.Open, false, string.Empty);
            }

            if (progress.IsClaimed)
            {
                return new GoalCardModel(goal.Id.Value, text, reward, ClaimedText, GoalStatus.Claimed, false, string.Empty);
            }

            string note = !availability.IsAllowed ? availability.Reason : pendingGoalId == goal.Id.Value ? ClaimingText : string.Empty;
            return new GoalCardModel(goal.Id.Value, text, reward, ReadyText, GoalStatus.Completed, note.Length == 0, note);
        }

        /// <inheritdoc/>
        public bool Equals(ChronicleScreenModel? other)
        {
            if (other == null || ClaimableCount != other.ClaimableCount || Chapters.Count != other.Chapters.Count)
            {
                return false;
            }

            for (int index = 0; index < Chapters.Count; index++)
            {
                if (!Chapters[index].Equals(other.Chapters[index]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            return Equals(obj as ChronicleScreenModel);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return HashCode.Combine(ClaimableCount, Chapters.Count);
        }
    }
}
