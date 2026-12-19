#nullable enable

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Categories of celebration and milestone moments shown through <see cref="MomentQueue"/> (M1-08 part B).
    /// </summary>
    public enum MomentKind
    {
        /// <summary>A newly placed building finished construction.</summary>
        BuildingCompleted,

        /// <summary>An existing building finished upgrading to a higher level.</summary>
        UpgradeCompleted,

        /// <summary>A regular research node finished.</summary>
        ResearchCompleted,

        /// <summary>A Chronicle goal became completed.</summary>
        GoalCompleted,

        /// <summary>A Chronicle chapter completed and the next chapter opened.</summary>
        ChapterCompleted,

        /// <summary>A merchant board order was fulfilled.</summary>
        OrderFulfilled,

        /// <summary>A merchant caravan order was fulfilled.</summary>
        CaravanFulfilled,

        /// <summary>A research node opened a new land area.</summary>
        LandOpened,

        /// <summary>The Town Charter research completed.</summary>
        CharterEarned,

        /// <summary>Multiple offline completions collapsed into one welcome-back summary.</summary>
        WelcomeBackSummary,
    }
}
