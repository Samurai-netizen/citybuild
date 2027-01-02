using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Tutorial;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Tutorial
{
    /// <summary>Protects choices that keep placement and delivery instructions synchronized with their live state.</summary>
    public sealed class TutorialActionsTests
    {
        /// <summary>The Build menu uses the type ID from the goal, including the Cottage's internal house ID.</summary>
        [TestCase("c1_cottage", "house")]
        [TestCase("c1_woodcutter", "woodcutter")]
        [TestCase("c1_scriptorium", "scriptorium")]
        public void ConstructionActionUsesTheContentBuildingId(string goal, string type) =>
            Assert.That(TutorialActions.ConstructionType(Content(), new GoalId(goal)), Is.EqualTo(new BuildingTypeId(type)));

        /// <summary>The guide points to Place only with a valid tile, and waits while the request is pending.</summary>
        [TestCase(PlacementPhase.PickingTile, false, "tutorial.action.tile")]
        [TestCase(PlacementPhase.Confirming, false, "tutorial.action.tile")]
        [TestCase(PlacementPhase.Confirming, true, "tutorial.action.place")]
        [TestCase(PlacementPhase.Sending, false, "tutorial.action.sending")]
        public void PlacementTracksTheExistingFlow(PlacementPhase phase, bool canConfirm, string hint) =>
            Assert.That(TutorialActions.PlacementHint(phase, canConfirm), Is.EqualTo(hint));

        /// <summary>Unrelated deliveries and empty return walks do not suppress a cue to supply the workshop.</summary>
        [TestCase(TripLeg.ToTarget, 2, "logs", true)]
        [TestCase(TripLeg.ToTarget, 3, "logs", false)]
        [TestCase(TripLeg.ToTarget, 2, "planks", false)]
        [TestCase(TripLeg.ToSource, 2, "logs", false)]
        public void DeliveryMatchesTheGoodAndDestination(TripLeg leg, int target, string item, bool expected)
        {
            Trip trip = new Trip(1, 1, target, new ItemId(item), 5, 0, 30, leg == TripLeg.ToSource ? 0 : 5, leg);

            Assert.That(TutorialActions.DeliversTo(trip, 2, new ItemId("logs")), Is.EqualTo(expected));
        }
    }
}
