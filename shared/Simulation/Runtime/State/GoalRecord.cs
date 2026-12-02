#nullable enable
using System;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// A completed Chronicle goal of one city (<c>04</c> section 20): when it completed and, once claimed, when its reward was claimed. A goal
    /// that has no record is not completed.
    /// </summary>
    public sealed class GoalRecord
    {
        /// <summary>Creates a record, for example from the database.</summary>
        /// <param name="id">The goal's id.</param>
        /// <param name="completedAt">The city-clock second the goal completed, at least 0.</param>
        /// <param name="claimedAt">The city-clock second its reward was claimed, not before <paramref name="completedAt"/>; null while unclaimed.</param>
        /// <exception cref="ArgumentException">A time is negative, or the claim is before the completion.</exception>
        public GoalRecord(GoalId id, long completedAt, long? claimedAt = null)
        {
            if (completedAt < 0 || claimedAt < completedAt)
            {
                throw new ArgumentException(FormattableString.Invariant($"Goal {id}: the completion second must not be negative and the claim not before it."));
            }

            Id = id;
            CompletedAt = completedAt;
            ClaimedAt = claimedAt;
        }

        /// <summary>The goal's id.</summary>
        public GoalId Id { get; }

        /// <summary>The city-clock second the goal completed; it never changes.</summary>
        public long CompletedAt { get; }

        /// <summary>The city-clock second its reward was claimed, or null while it is unclaimed.</summary>
        public long? ClaimedAt { get; private set; }

        /// <summary>Records the claim at <paramref name="time"/>; the caller has checked that the goal is not claimed yet.</summary>
        internal void Claim(long time) => ClaimedAt = time;
    }
}
