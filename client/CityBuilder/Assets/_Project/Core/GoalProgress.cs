#nullable enable

using System;
using CityBuilder.Simulation;

namespace CityBuilder.Client.Core
{
    /// <summary>
    /// One goal of the city's Chronicle as the server counted it (<c>05</c> Snapshot → <c>city.chronicle</c>, M1-04). The client shows these
    /// values; it never counts a goal itself, because the counters behind them (produced since the chapter opened, orders fulfilled) are not
    /// in the answer. Immutable; two with the same values compare equal.
    /// </summary>
    public sealed class GoalProgress : IEquatable<GoalProgress>
    {
        /// <summary>Creates the goal's progress.</summary>
        /// <param name="id">The goal's id.</param>
        /// <param name="chapter">The number of its chapter, at least 1.</param>
        /// <param name="current">How far it is, from 0 to <paramref name="target"/>.</param>
        /// <param name="target">The value at which it completes, at least 1.</param>
        /// <param name="completedAt">The city-clock second it completed, or null while it is open.</param>
        /// <param name="claimedAt">The second its reward was claimed, or null; only a completed goal has one.</param>
        /// <exception cref="ArgumentException">The values break one of the rules above.</exception>
        public GoalProgress(GoalId id, int chapter, long current, long target, long? completedAt, long? claimedAt)
        {
            if (chapter < 1 || target < 1 || current < 0 || current > target || (claimedAt != null && completedAt == null))
            {
                throw new ArgumentException("A goal's progress is 0 to its target of 1 or more, in a chapter from 1, and only a completed goal is claimed.");
            }

            Id = id;
            Chapter = chapter;
            Current = current;
            Target = target;
            CompletedAt = completedAt;
            ClaimedAt = claimedAt;
        }

        /// <summary>The goal's id.</summary>
        public GoalId Id { get; }

        /// <summary>The number of its chapter.</summary>
        public int Chapter { get; }

        /// <summary>How far it is.</summary>
        public long Current { get; }

        /// <summary>The value at which it completes.</summary>
        public long Target { get; }

        /// <summary>The second it completed, or null while it is open.</summary>
        public long? CompletedAt { get; }

        /// <summary>The second its reward was claimed, or null.</summary>
        public long? ClaimedAt { get; }

        /// <summary>Whether the goal is completed.</summary>
        public bool IsCompleted => CompletedAt != null;

        /// <summary>Whether its reward was claimed.</summary>
        public bool IsClaimed => ClaimedAt != null;

        /// <inheritdoc/>
        public bool Equals(GoalProgress? other)
        {
            return other != null && Id == other.Id && Chapter == other.Chapter && Current == other.Current && Target == other.Target
                && CompletedAt == other.CompletedAt && ClaimedAt == other.ClaimedAt;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            return Equals(obj as GoalProgress);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return HashCode.Combine(Id, Chapter, Current, Target, CompletedAt, ClaimedAt);
        }
    }
}
