#nullable enable

using System;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Build
{
    /// <summary>
    /// The placement flow's two M1-06 modes: moving a finished building (the ghost is its type, the allowed tiles follow its type's site, its
    /// own tile is taken, the cost line says "Free", Place sends <c>move-building</c>) and placing an owned decoration (grass or soil only,
    /// Place sends <c>place-decoration</c>). A placed decoration takes its tile in every mode.
    /// </summary>
    public sealed class MoveAndDecorationPlacementTests
    {
        /// <summary>The cottage's id.</summary>
        private static readonly BuildingTypeId House = new BuildingTypeId("house");

        /// <summary>The well's id.</summary>
        private static readonly DecorationId Well = new DecorationId("well");

        /// <summary>The flow under test, over the 8 by 8 open grass grid.</summary>
        private PlacementFlowModel _flow = null!;

        /// <summary>A finished cottage, id 1, on (2, 3).</summary>
        private static Building Cottage() => new Building(1, House, 2, 3, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);

        /// <summary>A city with the cottage on (2, 3) and a well on (5, 5), owning one more well.</summary>
        private static CityState City()
        {
            return new CityState(
                0, 1, 2, 500, new[] { Cottage() }, Array.Empty<ResearchId>(), null,
                ownedDecorations: new[] { new System.Collections.Generic.KeyValuePair<DecorationId, long>(Well, 1) },
                placedDecorations: new[] { new PlacedDecoration(Well, 5, 5) });
        }

        /// <summary>Before each test: a flow over the city.</summary>
        [SetUp]
        public void CreateFlow()
        {
            _flow = new PlacementFlowModel(BuildMenuTestData.OpenGrassContent(), new CityGrid(8, 8));
            _flow.Update(City());
        }

        /// <summary>
        /// Moving: the ghost is the cottage's type, the prompt names it, the cost line is "Free", its own tile and the decoration's are taken,
        /// another grass tile is free.
        /// </summary>
        [Test]
        public void StartMove_ShowsTheGhostTheTilesAndTheFreeCost()
        {
            _flow.StartMove(1);

            Assert.That((_flow.Phase, _flow.TypeId, _flow.MovingBuildingId), Is.EqualTo((PlacementPhase.PickingTile, (BuildingTypeId?)House, (int?)1)));
            Assert.That(_flow.PromptText, Is.EqualTo("Move Cottage: tap a tile"));
            Assert.That(_flow.CostText, Is.EqualTo("Free"));
            Assert.That(_flow.HintAt(new GridCoordinate(2, 3)), Is.EqualTo(TileHint.Occupied));
            Assert.That(_flow.HintAt(new GridCoordinate(5, 5)), Is.EqualTo(TileHint.Occupied));
            Assert.That(_flow.HintAt(new GridCoordinate(6, 1)), Is.EqualTo(TileHint.Free));
        }

        /// <summary>Confirming a move asks the server to move the building there, not to place a new one; the prompt says so.</summary>
        [Test]
        public void ConfirmMove_SendsMoveBuilding()
        {
            _flow.StartMove(1);
            _flow.SetTile(new GridCoordinate(6, 1));

            Assert.That(_flow.PromptText, Is.EqualTo("Move Cottage to (6, 1)?"));
            Assert.That(_flow.TryConfirm(out CommandIntent? intent), Is.True);
            Assert.That(intent, Is.EqualTo(CommandIntent.MoveBuilding(1, 6, 1)));
            Assert.That(_flow.PromptText, Is.EqualTo("Moving Cottage…"));
        }

        /// <summary>A building the city doesn't have, or one still under construction, can't be moved: the flow stays idle.</summary>
        [Test]
        public void StartMove_OfAMissingOrUnfinishedBuilding_DoesNothing()
        {
            _flow.StartMove(9);
            Assert.That(_flow.Phase, Is.EqualTo(PlacementPhase.Idle));

            var site = new Building(1, House, 2, 3, 1, 0, BuildingPhase.Constructing, 0, 100, 0, 0, 0, 0);
            _flow.Update(new CityState(0, 1, 2, 500, new[] { site }, Array.Empty<ResearchId>(), null));
            _flow.StartMove(1);
            Assert.That(_flow.Phase, Is.EqualTo(PlacementPhase.Idle));
        }

        /// <summary>The move's allowed tiles follow the type's site on the real map: a woodcutter can't move to a tile far from the forest.</summary>
        [Test]
        public void StartMove_TheSiteRulesBlockTiles()
        {
            GameContent content = BuildMenuTestData.Content();
            var woodcutter = new Building(1, new BuildingTypeId("woodcutter"), 0, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
            var flow = new PlacementFlowModel(content, new CityGrid(content.Rules.GridWidth, content.Rules.GridHeight));
            flow.Update(new CityState(0, 1, 2, 500, new[] { woodcutter }, Array.Empty<ResearchId>(), null));

            flow.StartMove(1);

            bool anyBlocked = false;
            foreach (TileHint hint in flow.Hints)
            {
                anyBlocked |= hint == TileHint.Blocked;
            }

            Assert.That(anyBlocked, Is.True);
        }

        /// <summary>
        /// Placing a decoration: the prompt names it, the cost line says "Free", Place sends <c>place-decoration</c>; there is no building type
        /// and no moving building.
        /// </summary>
        [Test]
        public void StartDecoration_SendsPlaceDecoration()
        {
            _flow.StartDecoration(Well);
            Assert.That((_flow.Phase, _flow.TypeId, _flow.MovingBuildingId, _flow.Decoration), Is.EqualTo((PlacementPhase.PickingTile, (BuildingTypeId?)null, (int?)null, (DecorationId?)Well)));
            Assert.That(_flow.PromptText, Is.EqualTo("Well: tap a tile to place it"));
            Assert.That(_flow.CostText, Is.EqualTo("Free"));

            _flow.SetTile(new GridCoordinate(6, 1));
            Assert.That(_flow.TryConfirm(out CommandIntent? intent), Is.True);

            Assert.That(intent, Is.EqualTo(CommandIntent.PlaceDecoration("well", 6, 1)));
        }

        /// <summary>A decoration stands only on grass or soil: on the real map a forest tile is blocked for it.</summary>
        [Test]
        public void StartDecoration_AForestTileIsBlocked()
        {
            GameContent content = BuildMenuTestData.Content();
            var flow = new PlacementFlowModel(content, new CityGrid(content.Rules.GridWidth, content.Rules.GridHeight));
            flow.Update(City());
            GridCoordinate? forest = null;
            for (int y = 0; forest == null && y < content.Rules.GridHeight; y++)
            {
                for (int x = 0; forest == null && x < content.Rules.GridWidth; x++)
                {
                    if (content.TerrainAt(x, y) == Terrain.Forest)
                    {
                        forest = new GridCoordinate(x, y);
                    }
                }
            }

            flow.StartDecoration(Well);

            Assert.That(flow.HintAt(forest!.Value), Is.EqualTo(TileHint.Blocked));
        }

        /// <summary>A placement of a new building has no cost line of its own (the card shows the cost) and treats a decoration's tile as taken.</summary>
        [Test]
        public void SetType_HasNoCostLine_AndADecorationTakesItsTile()
        {
            _flow.SetType(House);

            Assert.That(_flow.CostText, Is.Empty);
            Assert.That(_flow.HintAt(new GridCoordinate(5, 5)), Is.EqualTo(TileHint.Occupied));
        }

        /// <summary>Cancelling a move or a decoration ends the flow and drops the building, the decoration and the tile.</summary>
        [Test]
        public void Cancel_EndsAMoveAndADecoration()
        {
            _flow.StartMove(1);
            _flow.Cancel();
            Assert.That((_flow.Phase, _flow.MovingBuildingId), Is.EqualTo((PlacementPhase.Idle, (int?)null)));

            _flow.StartDecoration(Well);
            _flow.Cancel();
            Assert.That((_flow.Phase, _flow.Decoration), Is.EqualTo((PlacementPhase.Idle, (DecorationId?)null)));
        }
    }
}
