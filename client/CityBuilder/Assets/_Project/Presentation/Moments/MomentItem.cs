#nullable enable

using CityBuilder.Simulation;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Immutable description of a single celebration moment queued in <see cref="MomentQueue"/> (M1-08 part B).
    /// </summary>
    public sealed class MomentItem
    {
        /// <summary>Creates a moment item.</summary>
        /// <param name="kind">Category of finished event.</param>
        /// <param name="title">Localized banner headline.</param>
        /// <param name="subtitle">Localized supporting line.</param>
        /// <param name="durationSeconds">Total time the banner stays on screen, in seconds.</param>
        /// <param name="inputBlockSeconds">Requested input-block duration (clamped by <see cref="MomentConfig.MaxInputBlockSeconds"/>).</param>
        /// <param name="isGrand">Whether this moment uses the grand presentation (wax seal and longer banner).</param>
        /// <param name="buildingId">Optional related building id for world effects.</param>
        /// <param name="rewardItem">Optional reward item id for fly-to-HUD tokens.</param>
        /// <param name="rewardAmount">Optional reward quantity.</param>
        /// <param name="collapsedCount">Number of finished events represented by this moment (greater than 1 for welcome-back summaries).</param>
        public MomentItem(
            MomentKind kind,
            string title,
            string subtitle,
            double durationSeconds,
            double inputBlockSeconds = 0.0,
            bool isGrand = false,
            int? buildingId = null,
            ItemId? rewardItem = null,
            long rewardAmount = 0,
            int collapsedCount = 1)
        {
            Kind = kind;
            Title = title;
            Subtitle = subtitle;
            DurationSeconds = durationSeconds;
            InputBlockSeconds = inputBlockSeconds;
            IsGrand = isGrand;
            BuildingId = buildingId;
            RewardItem = rewardItem;
            RewardAmount = rewardAmount;
            CollapsedCount = collapsedCount;
        }

        /// <summary>Category of finished event.</summary>
        public MomentKind Kind { get; }

        /// <summary>Localized banner headline.</summary>
        public string Title { get; }

        /// <summary>Localized supporting line.</summary>
        public string Subtitle { get; }

        /// <summary>Total time the banner stays on screen, in seconds.</summary>
        public double DurationSeconds { get; }

        /// <summary>Requested input-block duration, in seconds.</summary>
        public double InputBlockSeconds { get; }

        /// <summary>Whether this moment uses the grand presentation.</summary>
        public bool IsGrand { get; }

        /// <summary>Optional related building id.</summary>
        public int? BuildingId { get; }

        /// <summary>Optional reward item id.</summary>
        public ItemId? RewardItem { get; }

        /// <summary>Optional reward quantity.</summary>
        public long RewardAmount { get; }

        /// <summary>Number of finished events represented by this moment.</summary>
        public int CollapsedCount { get; }
    }
}
