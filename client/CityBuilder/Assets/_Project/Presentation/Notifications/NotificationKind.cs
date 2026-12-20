#nullable enable

namespace CityBuilder.Client.Presentation.Notifications
{
    /// <summary>
    /// Kinds of local notifications the client schedules from predicted city timers (M1-11).
    /// Each kind maps to a player setting toggle and never announces a loss or dark-pattern urgency.
    /// </summary>
    public enum NotificationKind
    {
        /// <summary>Active research finishes.</summary>
        ResearchDone = 0,

        /// <summary>A building construction or upgrade finishes.</summary>
        ConstructionDone = 1,

        /// <summary>Active couriers exhaust their offline stamina and pause to rest.</summary>
        CouriersResting = 2,

        /// <summary>The daily merchant caravan arrives at the Trading Post.</summary>
        CaravanArrived = 3,

        /// <summary>A building's store fills to capacity for the first time since the snapshot.</summary>
        StoreFull = 4,
    }
}
