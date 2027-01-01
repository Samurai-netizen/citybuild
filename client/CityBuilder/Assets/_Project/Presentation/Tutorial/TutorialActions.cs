#nullable enable

using CityBuilder.Client.Presentation.Build;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Tutorial
{
    /// <summary>Decisions about the next supported step within an existing city action.</summary>
    public static class TutorialActions
    {
        /// <summary>Gets the building type from the accepted goal definition for the Build menu row.</summary>
        public static BuildingTypeId? ConstructionType(GameContent content, GoalId goalId) =>
            content.TryGetGoal(goalId, out GoalDefinition? goal) ? goal.Condition.Building : null;

        /// <summary>Returns the placement instruction key for the current phase and confirmation validity.</summary>
        public static string PlacementHint(PlacementPhase phase, bool canConfirm) => phase switch
        {
            PlacementPhase.Sending => "tutorial.action.sending",
            PlacementPhase.Confirming when canConfirm => "tutorial.action.place",
            _ => "tutorial.action.tile",
        };

        /// <summary>Whether the trip is carrying the requested item to the exact workshop.</summary>
        public static bool DeliversTo(Trip trip, int targetId, ItemId item) =>
            trip.TargetId == targetId && trip.Item == item && trip.Leg == TripLeg.ToTarget;
    }
}
