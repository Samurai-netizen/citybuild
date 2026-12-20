#nullable enable

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Screen or town target to open when the player taps a delivered notification (M1-11 part B).
    /// </summary>
    public enum NotificationTarget
    {
        /// <summary>Open the town view without opening a modal screen.</summary>
        None = 0,

        /// <summary>Open the Research screen.</summary>
        Research = 1,

        /// <summary>Focus and open the inspector for a specific building.</summary>
        Building = 2,

        /// <summary>Open the Couriers / Routes screen.</summary>
        Couriers = 3,

        /// <summary>Open the Merchant Orders / Caravan screen.</summary>
        Orders = 4,
    }
}
