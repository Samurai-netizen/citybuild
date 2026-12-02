#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// What one goal card of the Chronicle says (M1-04): the sentence, the reward, the progress or state, and whether its Claim button shows
    /// and works, with the reason when it does not. Made by <see cref="ChronicleScreenModel"/>. Immutable; two cards that say the same compare
    /// equal.
    /// </summary>
    public sealed class GoalCardModel : IEquatable<GoalCardModel>
    {
        /// <summary>Creates the card's words.</summary>
        /// <param name="id">The goal id.</param>
        /// <param name="text">What to do.</param>
        /// <param name="rewardText">What it pays.</param>
        /// <param name="progressText">The progress, or the state of a completed goal.</param>
        /// <param name="status">Where the goal stands.</param>
        /// <param name="claimEnabled">Whether a press on Claim sends the claim.</param>
        /// <param name="claimNote">Why Claim is off, or empty.</param>
        public GoalCardModel(string id, string text, string rewardText, string progressText, GoalStatus status, bool claimEnabled, string claimNote)
        {
            Id = id;
            Text = text;
            RewardText = rewardText;
            ProgressText = progressText;
            Status = status;
            ClaimEnabled = claimEnabled;
            ClaimNote = claimNote;
        }

        /// <summary>The goal id, such as <c>c1_cottage</c>.</summary>
        public string Id { get; }

        /// <summary>What to do, such as <c>Build a Cottage</c>.</summary>
        public string Text { get; }

        /// <summary>What it pays, such as <c>50 Coins</c>.</summary>
        public string RewardText { get; }

        /// <summary><c>4 / 10</c> while open, <c>Ready to claim</c> when completed, <c>Claimed</c> after the claim.</summary>
        public string ProgressText { get; }

        /// <summary>Where the goal stands.</summary>
        public GoalStatus Status { get; }

        /// <summary>Whether the card shows a Claim button: only a completed goal whose reward waits.</summary>
        public bool ShowsClaim => Status == GoalStatus.Completed;

        /// <summary>Whether a press on Claim sends the claim.</summary>
        public bool ClaimEnabled { get; }

        /// <summary>Why Claim is off (the claim is on its way, the connection forbids commands), or empty.</summary>
        public string ClaimNote { get; }

        /// <inheritdoc/>
        public bool Equals(GoalCardModel? other)
        {
            return other != null && Id == other.Id && Text == other.Text && RewardText == other.RewardText && ProgressText == other.ProgressText
                && Status == other.Status && ClaimEnabled == other.ClaimEnabled && ClaimNote == other.ClaimNote;
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            return Equals(obj as GoalCardModel);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return HashCode.Combine(Id, ProgressText, Status, ClaimEnabled, ClaimNote);
        }
    }
}
