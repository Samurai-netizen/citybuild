#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// What the goal tracker under the HUD says (M1-04): the first goal of the open chapter, in content order, that is not completed, with its
    /// progress from the snapshot, and how many rewards wait to be claimed (a badge). The tracker is also the button that opens the Chronicle,
    /// so with no goal left it still shows, reading <see cref="ChronicleTitle"/>; it is hidden only for content without chapters (M0). Immutable;
    /// two models that say the same compare equal. No Unity objects.
    /// </summary>
    public sealed class ChronicleTrackerModel : IEquatable<ChronicleTrackerModel>
    {
        /// <summary>What the tracker reads when no goal is tracked.</summary>
        public static string ChronicleTitle => Loc.Get("chronicle.title");

        /// <summary>Creates a model from its parts; use <see cref="Create"/>.</summary>
        private ChronicleTrackerModel(bool isShown, string? goalId, string title, string progressText, int readyCount)
        {
            IsShown = isShown;
            GoalId = goalId;
            Title = title;
            ProgressText = progressText;
            ReadyCount = readyCount;
        }

        /// <summary>Whether the tracker shows at all: false for content without chapters.</summary>
        public bool IsShown { get; }

        /// <summary>The tracked goal's id, or null when none is tracked.</summary>
        public string? GoalId { get; }

        /// <summary>The tracked goal's sentence, or <see cref="ChronicleTitle"/>.</summary>
        public string Title { get; }

        /// <summary>The tracked goal's progress, such as <c>4 / 10</c>; empty when none is tracked.</summary>
        public string ProgressText { get; }

        /// <summary>How many completed goals have a reward waiting.</summary>
        public int ReadyCount { get; }

        /// <summary>Makes the tracker's words.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="chronicle">The Chronicle of the newest snapshot, or null for an answer without one.</param>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
        public static ChronicleTrackerModel Create(GameContent content, ChronicleSnapshot? chronicle)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (content.Chapters.Count == 0)
            {
                return new ChronicleTrackerModel(false, null, ChronicleTitle, string.Empty, 0);
            }

            if (chronicle == null)
            {
                return new ChronicleTrackerModel(true, null, ChronicleTitle, string.Empty, 0);
            }

            int ready = 0;
            foreach (GoalProgress goal in chronicle.Goals)
            {
                ready += goal.IsCompleted && !goal.IsClaimed ? 1 : 0;
            }

            foreach (ChapterDefinition chapter in content.Chapters)
            {
                if (chapter.Number != chronicle.OpenChapter)
                {
                    continue;
                }

                foreach (GoalDefinition goal in chapter.Goals)
                {
                    GoalProgress? progress = chronicle.Find(goal.Id);
                    if (progress != null && !progress.IsCompleted)
                    {
                        string numbers = progress.Current.ToString(CultureInfo.InvariantCulture) + " / " + progress.Target.ToString(CultureInfo.InvariantCulture);
                        return new ChronicleTrackerModel(true, goal.Id.Value, GoalText.Of(content, goal), numbers, ready);
                    }
                }
            }

            return new ChronicleTrackerModel(true, null, ChronicleTitle, string.Empty, ready);
        }

        /// <inheritdoc/>
        public bool Equals(ChronicleTrackerModel? other)
        {
            return other != null && IsShown == other.IsShown && GoalId == other.GoalId && Title == other.Title && ProgressText == other.ProgressText
                && ReadyCount == other.ReadyCount;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            return Equals(obj as ChronicleTrackerModel);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return HashCode.Combine(IsShown, GoalId, Title, ProgressText, ReadyCount);
        }
    }
}
