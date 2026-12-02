namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>Where a Chronicle goal stands (M1-04), as the snapshot says.</summary>
    public enum GoalStatus
    {
        /// <summary>Not completed yet.</summary>
        Open,

        /// <summary>Completed; its reward waits to be claimed.</summary>
        Completed,

        /// <summary>Completed and its reward claimed.</summary>
        Claimed,
    }
}
