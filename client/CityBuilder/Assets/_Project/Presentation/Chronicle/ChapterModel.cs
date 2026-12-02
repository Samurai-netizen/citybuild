#nullable enable

using System;
using System.Collections.Generic;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// One chapter of the Chronicle screen (M1-04): its title, where it stands, a short status (<c>3 / 8 done</c>, <c>Complete</c>,
    /// <c>Locked</c>) and its goal cards, none for a locked chapter. Immutable; two chapters that say the same compare equal.
    /// </summary>
    public sealed class ChapterModel : IEquatable<ChapterModel>
    {
        /// <summary>Creates the chapter's words; the goals are copied.</summary>
        /// <param name="number">The chapter's number.</param>
        /// <param name="title">The title, such as <c>Chapter 1 · The Crossing</c>.</param>
        /// <param name="status">Where it stands.</param>
        /// <param name="statusText">The short status.</param>
        /// <param name="goals">The goal cards in content order; none for a locked chapter.</param>
        public ChapterModel(int number, string title, ChapterStatus status, string statusText, IReadOnlyList<GoalCardModel> goals)
        {
            Number = number;
            Title = title;
            Status = status;
            StatusText = statusText;
            Goals = new List<GoalCardModel>(goals ?? throw new ArgumentNullException(nameof(goals)));
        }

        /// <summary>The chapter's number.</summary>
        public int Number { get; }

        /// <summary>The title, such as <c>Chapter 1 · The Crossing</c>.</summary>
        public string Title { get; }

        /// <summary>Where it stands.</summary>
        public ChapterStatus Status { get; }

        /// <summary><c>3 / 8 done</c> for the open chapter, <c>Complete</c> for a done one, <c>Locked</c> for one not opened.</summary>
        public string StatusText { get; }

        /// <summary>The goal cards in content order; empty for a locked chapter.</summary>
        public IReadOnlyList<GoalCardModel> Goals { get; }

        /// <inheritdoc/>
        public bool Equals(ChapterModel? other)
        {
            if (other == null || Number != other.Number || Title != other.Title || Status != other.Status || StatusText != other.StatusText
                || Goals.Count != other.Goals.Count)
            {
                return false;
            }

            for (int index = 0; index < Goals.Count; index++)
            {
                if (!Goals[index].Equals(other.Goals[index]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            return Equals(obj as ChapterModel);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return HashCode.Combine(Number, Status, StatusText, Goals.Count);
        }
    }
}
