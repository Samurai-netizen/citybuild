using CityBuilder.Client.Presentation.Build;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Tutorial
{
    /// <summary>Decisions about the next supported step within an existing city action.</summary>
    public static class TutorialActions
    {
        /// <summary>Returns the placement instruction key for the current phase and confirmation validity.</summary>
        public static string PlacementHint(PlacementPhase phase, bool canConfirm) => string.Empty;

        /// <summary>Whether the trip is carrying the requested item to the exact workshop.</summary>
        public static bool DeliversTo(Trip trip, int targetId, ItemId item) => false;
    }
}
