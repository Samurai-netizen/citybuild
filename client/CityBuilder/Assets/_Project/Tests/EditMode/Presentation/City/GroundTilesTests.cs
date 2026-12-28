#nullable enable

using System.Linq;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Terrain = CityBuilder.Simulation.Content.Terrain;

namespace CityBuilder.Client.Tests.EditMode.Presentation.City
{
    /// <summary>The ground tiles and their markers (M0-43, CR-0005-T3): the tiles that are built from the art's grass tile (or cubes), where they stand, and how the markers follow the selection.</summary>
    public sealed class GroundTilesTests
    {
        /// <summary>Selection uses a shader explicitly packaged for players, even when primitive defaults are stripped.</summary>
        [Test]
        public void SelectionMarker_UsesPackagedOverlayShader()
        {
            Material marker = _ground.SelectionMarker.GetComponent<Renderer>().sharedMaterial;
            Shader shader = Resources.Load<Shader>("CityOverlay");
            Assert.That(shader, Is.Not.Null);
            Assert.That(marker.shader, Is.SameAs(shader));
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            Assert.That(marker.GetInt("_ZWrite"), Is.Zero, "the selection fill preserves depth of existing geometry");
            Renderer[] outline = _ground.SelectionMarker.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => renderer.gameObject != _ground.SelectionMarker).ToArray();
            Assert.That(outline, Has.Length.EqualTo(4));
            foreach (Renderer rail in outline)
            {
                Assert.That(rail.sharedMaterial.shader, Is.SameAs(shader));
                Assert.That(rail.sharedMaterial.GetInt("_ZWrite"), Is.EqualTo(1));
            }
        }

        /// <summary>A grid that is not square, so width and height cannot be mixed up unnoticed.</summary>
        private readonly CityGrid _grid = new CityGrid(5, 3);

        /// <summary>The selection the markers follow.</summary>
        private TileSelection _selection = null!;

        /// <summary>The object under test's parent.</summary>
        private GameObject _parent = null!;

        /// <summary>The ground under test.</summary>
        private GroundTiles _ground = null!;

        /// <summary>Before each test: builds a ground over a fresh parent.</summary>
        [SetUp]
        public void BuildGround()
        {
            _selection = new TileSelection(_grid);
            _parent = new GameObject("Test parent");
            _ground = new GroundTiles(_grid, _selection, _parent.transform);
        }

        /// <summary>After each test: destroys the ground and the parent.</summary>
        [TearDown]
        public void Cleanup()
        {
            _ground.Destroy();
            Object.DestroyImmediate(_parent);
        }

        /// <summary>The ground has one tile per cell plus the two markers, all under the Ground object, which hangs under the parent.</summary>
        [Test]
        public void Build_MakesOneBlockPerTile_AndTwoMarkers()
        {
            Assert.That(_ground.TileCount, Is.EqualTo(15));
            Assert.That(_ground.Root.transform.parent, Is.SameAs(_parent.transform));
            Assert.That(_ground.Root.transform.childCount, Is.EqualTo(15 + 2 + 1));
            Assert.That(_ground.Root.transform.Find("Grass beneath the bevels").GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.EqualTo(15 * 4));
        }

        /// <summary>Each tile is centred on its tile and its top is the ground plane.</summary>
        [Test]
        public void Tiles_StandOnTheirTiles_WithTheirTopAtTheGround()
        {
            Transform tile = _ground.Root.transform.Find("Tile (4, 2)");

            Assert.That(tile, Is.Not.Null);
            Assert.That(tile.localPosition.x, Is.EqualTo(4.5f).Within(0.0001f));
            Assert.That(tile.localPosition.z, Is.EqualTo(2.5f).Within(0.0001f));
            Assert.That(tile.GetComponentInChildren<Renderer>().bounds.max.y, Is.EqualTo(0f).Within(0.01f));
        }

        /// <summary>A tile model fits in its tile, so neighbours do not overlap.</summary>
        [Test]
        public void Tiles_FitInsideTheirTile()
        {
            Bounds bounds = _ground.Root.transform.Find("Tile (2, 1)").GetComponentInChildren<Renderer>().bounds;

            Assert.That(bounds.size.x, Is.LessThanOrEqualTo(1.001f));
            Assert.That(bounds.size.z, Is.LessThanOrEqualTo(1.001f));
            Assert.That(bounds.size.x, Is.GreaterThan(0.8f), "and fills most of it");
        }

        /// <summary>The tiles have no colliders, so physics never answers for them.</summary>
        [Test]
        public void Tiles_HaveNoColliders()
        {
            Assert.That(_ground.Root.GetComponentsInChildren<Collider>(true), Is.Empty);
        }

        /// <summary>The ground is the art's grass tile on every cell, all drawn with the art's one shared material.</summary>
        [Test]
        public void Tiles_AreTheArtsGrassTile_WithTheSharedMaterial()
        {
            var shared = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/Materials/M_Palette_Era1.mat");
            Assert.That(shared, Is.Not.Null);

            foreach (Renderer renderer in _ground.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.StartsWith("Tile ", System.StringComparison.Ordinal) || renderer.transform.parent.name.StartsWith("Tile ", System.StringComparison.Ordinal))
                {
                    Assert.That(renderer.sharedMaterial, Is.SameAs(shared), renderer.transform.name);
                }
            }
        }

        /// <summary>Without a tile model the ground falls back to cube blocks in two greens like a chessboard, still with the top at the ground.</summary>
        [Test]
        public void WithoutATileModel_TheGroundFallsBackToChessboardCubes()
        {
            var parent = new GameObject("Fallback parent");
            var ground = new GroundTiles(_grid, new TileSelection(_grid), parent.transform, (GameObject?)null);
            try
            {
                Color a = ground.Root.transform.Find("Tile (0, 0)").GetComponent<Renderer>().sharedMaterial.color;
                Color b = ground.Root.transform.Find("Tile (1, 0)").GetComponent<Renderer>().sharedMaterial.color;
                Color c = ground.Root.transform.Find("Tile (1, 1)").GetComponent<Renderer>().sharedMaterial.color;
                Assert.That(a, Is.Not.EqualTo(b));
                Assert.That(a, Is.EqualTo(c));
                Assert.That(ground.Root.transform.Find("Tile (4, 2)").GetComponent<Renderer>().bounds.max.y, Is.EqualTo(0f).Within(0.01f));

                ground.ShowHints(new TileHint[15]);
                ground.ShowHints(null);
                Assert.That(ground.Root.transform.Find("Tile (0, 0)").GetComponent<Renderer>().sharedMaterial.color, Is.EqualTo(a), "the hint gives the chessboard colour back");
            }
            finally
            {
                ground.Destroy();
                Object.DestroyImmediate(parent);
            }
        }

        /// <summary>Both markers start hidden.</summary>
        [Test]
        public void Markers_StartHidden()
        {
            Assert.That(_ground.HoverMarker.activeSelf, Is.False);
            Assert.That(_ground.SelectionMarker.activeSelf, Is.False);
        }

        /// <summary>The hover marker sits on the hovered tile and hides when nothing is hovered.</summary>
        [Test]
        public void HoverMarker_FollowsTheHoveredTile()
        {
            _selection.SetHovered(new GridCoordinate(3, 1));

            Assert.That(_ground.HoverMarker.activeSelf, Is.True);
            Assert.That(_ground.HoverMarker.transform.localPosition.x, Is.EqualTo(3.5f).Within(0.0001f));
            Assert.That(_ground.HoverMarker.transform.localPosition.z, Is.EqualTo(1.5f).Within(0.0001f));

            _selection.SetHovered(null);

            Assert.That(_ground.HoverMarker.activeSelf, Is.False);
        }

        /// <summary>The selection marker sits on the tapped tile, above the ground, and the hover marker steps aside on that tile.</summary>
        [Test]
        public void SelectionMarker_FollowsTheTappedTile_AndTheHoverMarkerStepsAside()
        {
            _selection.SetHovered(new GridCoordinate(2, 2));
            _selection.Tap(new GridCoordinate(2, 2));

            Assert.That(_ground.SelectionMarker.activeSelf, Is.True);
            Assert.That(_ground.SelectionMarker.transform.localPosition.x, Is.EqualTo(2.5f).Within(0.0001f));
            Assert.That(_ground.SelectionMarker.transform.localPosition.y, Is.GreaterThan(0f));
            Assert.That(_ground.HoverMarker.activeSelf, Is.False, "the hover marker would sit under the selection marker");

            _selection.SetHovered(new GridCoordinate(0, 0));

            Assert.That(_ground.HoverMarker.activeSelf, Is.True);
        }

        /// <summary>Destroy removes the ground, and the markers no longer follow the selection.</summary>
        [Test]
        public void Destroy_RemovesTheGround_AndStopsListening()
        {
            GameObject root = _ground.Root;

            _ground.Destroy();
            _ground.Destroy();

            Assert.That(root == null, Is.True);
            Assert.DoesNotThrow(() => _selection.SetHovered(new GridCoordinate(1, 1)));
        }

        /// <summary>
        /// The road preview (CR-0008-T3, playtest issue 1): each picked tile inside the grid gets the level 1 road model in a see-through copy
        /// of its material (a quarter opaque) whose ground plane floats over the tallest grass of the map, so no grass hides it; the previewed
        /// roads join each other; null hides them.
        /// </summary>
        [Test]
        public void ShowRoadPreview_ShowsSeeThroughRoads_AboveTheGrass_JoinedToEachOther()
        {
            _ground.ShowRoadPreview(new[] { (1, 1), (2, 1), (9, 9) });

            Assert.That(_ground.ShownRoadPreview, Is.EqualTo(new[] { (1, 1), (2, 1) }), "a tile outside the grid is left out");
            Assert.That(_ground.RoadPreviewObjects, Has.Count.EqualTo(2));
            GameObject first = _ground.RoadPreviewObjects[0];
            Assert.That(first.activeSelf, Is.True);
            Assert.That(first.transform.localPosition.x, Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(first.transform.localPosition.z, Is.EqualTo(1.5f).Within(0.0001f));
            Assert.That(first.transform.localPosition.y, Is.GreaterThanOrEqualTo(TallestGrass()), "the grass must not hide the preview");
            Assert.That(BuildingViewFactory.FindByName(first.transform, RoadArms.XPlus), Is.Not.Null, "it is the road model, not a marker");
            Assert.That(BuildingViewFactory.FindByName(first.transform, RoadArms.XPlus)!.gameObject.activeSelf, Is.True);
            Assert.That(BuildingViewFactory.FindByName(first.transform, RoadArms.XMinus)!.gameObject.activeSelf, Is.False);
            foreach (Renderer renderer in first.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                Assert.That(materials, Has.Length.EqualTo(2), renderer.name);
                Assert.That(materials[1].color.a, Is.EqualTo(GroundTiles.RoadPreviewAlpha).Within(0.0001f), renderer.name);
                Assert.That(materials[1].mainTexture, Is.Not.Null, "the road's own texture, see-through");
            }

            Assert.That(GroundTiles.RoadPreviewAlpha, Is.EqualTo(0.25f), "75 % transparency, the owner's words");

            _ground.ShowRoadPreview(null);

            Assert.That(_ground.ShownRoadPreview, Is.Empty);
            Assert.That(first.activeSelf, Is.False);
        }

        /// <summary>The yellow markers of a path (a trip, or existing roads picked for an upgrade) lie over the tallest grass of the map (CR-0008-T3, playtest issue 1).</summary>
        [Test]
        public void ShowPath_PutsTheMarkersAboveTheGrass()
        {
            _ground.ShowPath(new[] { (0, 0), (1, 0) });

            Transform marker = _ground.Root.transform.Find("Path step 0");
            Assert.That(marker, Is.Not.Null);
            Assert.That(marker.GetComponent<Renderer>().bounds.min.y, Is.GreaterThanOrEqualTo(TallestGrass()));
        }

        /// <summary>The highest point of any grass tile of the ground (its details included), in world units.</summary>
        private float TallestGrass()
        {
            float top = float.MinValue;
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    foreach (Renderer renderer in _ground.Root.transform.Find("Tile " + new GridCoordinate(x, y)).GetComponentsInChildren<Renderer>())
                    {
                        top = Mathf.Max(top, renderer.bounds.max.y);
                    }
                }
            }

            return top;
        }

        /// <summary>ShowRoads replaces road tiles by level, connects arms to neighbouring road tiles, and restores grass when removed (CR-0008).</summary>
        [Test]
        public void ShowRoads_DrawsRoadsByLevel_ConnectsNeighbours_AndRestoresGrass()
        {
            Assert.That(_ground.ShownRoadLevelAt(new GridCoordinate(1, 1)), Is.EqualTo(0));

            _ground.ShowRoads(new[]
            {
                new CityBuilder.Simulation.State.RoadTile(1, 1, 1),
                new CityBuilder.Simulation.State.RoadTile(2, 1, 2),
            });

            Assert.That(_ground.ShownRoadLevelAt(new GridCoordinate(1, 1)), Is.EqualTo(1));
            Assert.That(_ground.ShownRoadLevelAt(new GridCoordinate(2, 1)), Is.EqualTo(2));
            Transform tile11 = _ground.Root.transform.Find("Tile (1, 1)");
            Transform tile21 = _ground.Root.transform.Find("Tile (2, 1)");
            Assert.That(BuildingViewFactory.FindByName(tile11, RoadArms.XPlus)!.gameObject.activeSelf, Is.True);
            Assert.That(BuildingViewFactory.FindByName(tile11, RoadArms.XMinus)!.gameObject.activeSelf, Is.False);
            Assert.That(BuildingViewFactory.FindByName(tile21, RoadArms.XMinus)!.gameObject.activeSelf, Is.True);
            Assert.That(BuildingViewFactory.FindByName(tile21, RoadArms.YPlus)!.gameObject.activeSelf, Is.False);

            _ground.ShowRoads(null);

            Assert.That(_ground.ShownRoadLevelAt(new GridCoordinate(1, 1)), Is.EqualTo(0));
            Assert.That(BuildingViewFactory.FindByName(_ground.Root.transform.Find("Tile (1, 1)"), RoadArms.XPlus), Is.Null);
        }

        /// <summary>Removing a road reveals the original fertile soil mesh and rotation on the same tile.</summary>
        [Test]
        public void ShowRoads_WhenAFertileTileLosesItsRoad_RestoresTheSoil()
        {
            MapDefinition map = CityTestData.Content().Map!;
            var grid = new CityGrid(map.Width, map.Height);
            var parent = new GameObject("Fertile road parent");
            var ground = new GroundTiles(grid, new TileSelection(grid), parent.transform, map);
            try
            {
                const string tileName = "Tile (13, 3)";
                Assert.That(map.TerrainAt(13, 3), Is.EqualTo(Terrain.Soil));
                Transform original = ground.Root.transform.Find(tileName);
                Mesh soil = original.GetComponentInChildren<MeshFilter>().sharedMesh;
                Quaternion rotation = original.localRotation;

                ground.ShowRoads(new[] { new RoadTile(13, 3, 1) });
                Assert.That(ground.Root.transform.Find(tileName).GetComponentInChildren<MeshFilter>().sharedMesh, Is.Not.SameAs(soil));

                ground.ShowRoads(null);
                Transform restored = ground.Root.transform.Find(tileName);
                Assert.That(restored.GetComponentInChildren<MeshFilter>().sharedMesh, Is.SameAs(soil));
                Assert.That(Quaternion.Angle(restored.localRotation, rotation), Is.LessThan(0.01f));
            }
            finally
            {
                ground.Destroy();
                Object.DestroyImmediate(parent);
            }
        }

        /// <summary>
        /// On the Era I map (M1-03) each tile shows its terrain's model as <see cref="GroundLooks"/> picks it, turned by its quarter turns: the
        /// river, a forest, a rock and a soil tile, and grass where the map has grass.
        /// </summary>
        [Test]
        public void Build_OnAMap_EachTileShowsItsTerrainsModelAndTurn()
        {
            MapDefinition map = CityTestData.Content().Map!;
            var grid = new CityGrid(map.Width, map.Height);
            var parent = new GameObject("Map parent");
            var ground = new GroundTiles(grid, new TileSelection(grid), parent.transform, map);
            try
            {
                foreach ((int x, int y) in new[] { (12, 5), (0, 0), (8, 0), (13, 3), (5, 5) })
                {
                    Terrain terrain = map.TerrainAt(x, y);
                    Transform tile = ground.Root.transform.Find("Tile " + new GridCoordinate(x, y));
                    GameObject model = Resources.Load<GameObject>(GroundLooks.ModelPathFor(terrain, x, y));
                    Mesh expected = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                    Assert.That(tile.GetComponentInChildren<MeshFilter>().sharedMesh, Is.SameAs(expected), terrain + " at " + x + "," + y);
                    Quaternion turned = Quaternion.Euler(0f, 90f * GroundLooks.QuarterTurnsFor(terrain, x, y), 0f) * model.transform.localRotation;
                    Assert.That(Quaternion.Angle(tile.localRotation, turned), Is.LessThan(0.01f), terrain + " turn");
                }
            }
            finally
            {
                ground.Destroy();
                Object.DestroyImmediate(parent);
            }
        }

        /// <summary>Without tile models a map's tiles are flat blocks in their terrain's tint (the AR-M1-03 placeholder), with the top at the ground.</summary>
        [Test]
        public void Build_OnAMapWithoutModels_ShowsEachTerrainsTint()
        {
            MapDefinition map = CityTestData.Content().Map!;
            var grid = new CityGrid(map.Width, map.Height);
            var parent = new GameObject("Tint parent");
            var ground = new GroundTiles(grid, new TileSelection(grid), parent.transform, null, map);
            try
            {
                foreach ((int x, int y) in new[] { (12, 5), (0, 0), (8, 0), (13, 3) })
                {
                    Renderer tile = ground.Root.transform.Find("Tile " + new GridCoordinate(x, y)).GetComponent<Renderer>();
                    Vector4 difference = (Vector4)tile.sharedMaterial.color - (Vector4)GroundLooks.PlaceholderColorFor(map.TerrainAt(x, y));
                    Assert.That(difference.magnitude, Is.LessThan(0.001f), x + "," + y + ": the terrain's tint");
                    Assert.That(tile.bounds.max.y, Is.EqualTo(0f).Within(0.01f));
                }
            }
            finally
            {
                ground.Destroy();
                Object.DestroyImmediate(parent);
            }
        }

        /// <summary>
        /// A bridge (M1-03) stands on its water tile: the river stays under it, the bridge model is the tile's <c>Bridge</c> child, turned so its
        /// ends cross the river even without a road on either bank, and the tile counts as a level 1 road; when the bridge goes, the bare river is back.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void ShowRoads_ABridge_StandsAcrossTheRiver(bool connected)
        {
            MapDefinition map = CityTestData.Content().Map!;
            var grid = new CityGrid(map.Width, map.Height);
            var parent = new GameObject("Bridge parent");
            var ground = new GroundTiles(grid, new TileSelection(grid), parent.transform, map);
            try
            {
                ground.ShowRoads(connected
                    ? new[] { new RoadTile(11, 5, 1), new RoadTile(12, 5, 1, true) }
                    : new[] { new RoadTile(12, 5, 1, true), new RoadTile(12, 6, 1, true) });

                Transform tile = ground.Root.transform.Find("Tile (12, 5)");
                Mesh water = Resources.Load<GameObject>(GroundLooks.ModelPathFor(Terrain.Water, 12, 5)).GetComponentInChildren<MeshFilter>().sharedMesh;
                Transform bridge = tile.Find("Bridge");
                Assert.That(bridge, Is.Not.Null);
                Assert.That(tile.GetComponentsInChildren<MeshFilter>().Select(filter => filter.sharedMesh), Does.Contain(water));
                Quaternion model = Resources.Load<GameObject>(GroundLooks.BridgePath).transform.localRotation;
                float east = Quaternion.Angle(bridge.rotation, Quaternion.Euler(0f, 90f, 0f) * model);
                float west = Quaternion.Angle(bridge.rotation, Quaternion.Euler(0f, 270f, 0f) * model);
                Assert.That(Mathf.Min(east, west), Is.LessThan(0.01f), "the ends along ±X");
                Assert.That(ground.ShownRoadLevelAt(new GridCoordinate(12, 5)), Is.EqualTo(1));

                ground.ShowRoads(null);

                Assert.That(ground.Root.transform.Find("Tile (12, 5)").Find("Bridge"), Is.Null);
                Assert.That(ground.ShownRoadLevelAt(new GridCoordinate(12, 5)), Is.EqualTo(0));
            }
            finally
            {
                ground.Destroy();
                Object.DestroyImmediate(parent);
            }
        }
    }
}
