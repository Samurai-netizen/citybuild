namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>Where a Chronicle chapter stands (M1-04).</summary>
    public enum ChapterStatus
    {
        /// <summary>Not opened yet: its goals are not shown.</summary>
        Locked,

        /// <summary>The open chapter, with goals left to complete.</summary>
        Open,

        /// <summary>Every goal completed (rewards may still wait to be claimed).</summary>
        Done,
    }
}
