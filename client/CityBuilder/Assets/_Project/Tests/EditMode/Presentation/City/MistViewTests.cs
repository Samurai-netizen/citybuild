#nullable enable

using System.Reflection;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Client.Tests.EditMode.Presentation.Build;
using CityBuilder.Simulation.Content;
using NUnit.Framework;
using UnityEngine;

namespace CityBuilder.Client.Tests.EditMode.Presentation.City
{
    /// <summary>
    /// The mist over land research has not opened (M1-03, AR-M1-03): every closed tile has mist, the tiles beside open land the flatter edge
    /// puffs and a survey stake, open land none; when an area opens its mist lifts over <see cref="MistView.RevealSeconds"/> and is then gone.
    /// </summary>
    public sealed class MistViewTests
    {
        /// <summary>The thin fringe and opaque cloud cover share a shipped shader with different depth writes.</summary>
        [Test]
        public void CloudFloors_UsePackagedOverlayShader()
        {
            Shader shader = Resources.Load<Shader>("CityOverlay");
            Assert.That(shader, Is.Not.Null);
            Material fringe = _mist.Root.transform.Find("Mist (13, 5)/Cloud floor").GetComponent<Renderer>().sharedMaterial;
            Material deep = _mist.Root.transform.Find("Mist (17, 5)/Cloud floor").GetComponent<Renderer>().sharedMaterial;
            Assert.That(fringe.shader, Is.SameAs(shader));
            Assert.That(deep.shader, Is.SameAs(shader));
            Assert.That(fringe.GetInt("_ZWrite"), Is.Zero);
            Assert.That(deep.GetInt("_ZWrite"), Is.EqualTo(1));
        }

        /// <summary>The real content with its map.</summary>
        private GameContent _content = null!;

        /// <summary>The object the view hangs under.</summary>
        private GameObject _parent = null!;

        /// <summary>The view under test.</summary>
        private MistView _mist = null!;

        /// <summary>Before each test: the mist of the start city (only area A open).</summary>
        [SetUp]
        public void CreateMist()
        {
            _content = BuildMenuTestData.Content();
            _parent = new GameObject("Mist parent");
            _mist = new MistView(new CityGrid(_content.Rules.GridWidth, _content.Rules.GridHeight), _parent.transform);
            _mist.Show(BuildMenuTestData.StartCity(), _content);
        }

        /// <summary>After each test: destroys the view and its parent.</summary>
        [TearDown]
        public void Cleanup()
        {
            _mist.Destroy();
            Object.DestroyImmediate(_parent);
        }

        /// <summary>The full family imports with one shared town material and within its mobile triangle budget.</summary>
        [Test]
        public void CloudModelsFitBudget()
        {
            var meshes = new System.Collections.Generic.HashSet<Mesh>();
            Material? palette = null;
            foreach (string family in new[] { "edge", "bank", "wisp" })
            {
                for (int i = 1; i <= (family == "wisp" ? 4 : 6); i++)
                {
                    string path = $"Models/common/cloud_{family}_{i}";
                    GameObject model = Resources.Load<GameObject>(path);
                    Assert.That(model, Is.Not.Null, path);
                    Mesh mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                    Assert.That(mesh.GetIndexCount(0) / 3, Is.InRange(1, 300));
                    Assert.That(meshes.Add(mesh), Is.True);
                    if (family == "bank")
                    {
                        Assert.That(mesh.isReadable, Is.True, "Player builds combine the six banks into the horizon.");
                    }
                    Material material = model.GetComponentInChildren<Renderer>().sharedMaterial;
                    palette ??= material;
                    Assert.That(material, Is.SameAs(palette));
                }
            }
        }

        /// <summary>Opacity climbs over four rows with local variation and no extra height.</summary>
        [Test]
        public void FrontierOpacityBuildsAcrossFourRows()
        {
            float last = 0f;
            for (int x = 13; x <= 16; x++)
            {
                Transform tile = _mist.Root.transform.Find($"Mist ({x}, 5)");
                float opacity = tile.Find("Cloud floor").GetComponent<Renderer>().sharedMaterial.color.a;
                Assert.That(opacity, Is.GreaterThan(last));
                last = opacity;
            }

            Assert.That(last, Is.EqualTo(1f));
            var offsets = new System.Collections.Generic.HashSet<Vector3>();
            for (int y = 2; y < 12; y++)
            {
                offsets.Add(_mist.Root.transform.Find($"Mist (14, {y})/Bank").localPosition);
            }

            Assert.That(offsets.Count, Is.GreaterThanOrEqualTo(8));
        }

        /// <summary>Even the last survey leaves a bounded cloud backdrop outside every playable edge.</summary>
        [Test]
        public void FrontierBackdropSurvivesFinalSurvey()
        {
            _mist.Show(BuildMenuTestData.City(800, 0, 0, new[] { "open_fields", "land_survey" }, 0), _content);
            _mist.Tick(MistView.RevealSeconds);
            Transform horizon = _parent.transform.Find("Cloud horizon");
            Assert.That(horizon, Is.Not.Null);
            var renderers = horizon.GetComponentsInChildren<MeshRenderer>();
            Assert.That(renderers.Length, Is.InRange(2, 150));
            foreach (Vector3 spot in new[] { new Vector3(-30, 0, 7), new Vector3(50, 0, 7), new Vector3(9, 0, -30), new Vector3(9, 0, 55) })
            {
                Assert.That(System.Array.Exists(renderers, r => r.bounds.Contains(spot)), Is.True, spot.ToString());
            }

            Assert.That(horizon.GetComponentsInChildren<Collider>(), Is.Empty);
            Assert.That(_mist.MistTileCount, Is.Zero);
        }

        /// <summary>Every tile has a continuous floor. Detached pieces drift between snapshots.</summary>
        [Test]
        public void CloudCoverStaysStillWhileWispsMove()
        {
            Transform? wisp = null;
            foreach (Transform tile in _mist.Root.transform)
            {
                Transform cover = tile.Find("Cloud floor");
                Assert.That(cover, Is.Not.Null);
                Bounds bounds = cover.GetComponent<Renderer>().bounds;
                Assert.That(bounds.size.x, Is.GreaterThanOrEqualTo(1f));
                Assert.That(bounds.size.z, Is.GreaterThanOrEqualTo(1f));
                wisp ??= tile.Find("Wisp");
            }

            Assert.That(wisp, Is.Not.Null);
            Vector3 start = wisp!.localPosition;
            _mist.Tick(2f);
            Vector3 moved = wisp.localPosition;
            Assert.That(Vector3.Distance(start, moved), Is.InRange(0.001f, 0.25f));
            _mist.Show(BuildMenuTestData.StartCity(), _content);
            Assert.That(wisp.localPosition, Is.EqualTo(moved));
        }

        /// <summary>The survey starts at the old boundary. A corrected snapshot can close the area again mid-wave.</summary>
        [Test]
        public void CloudWaveFollowsSurveyAndSurvivesRollback()
        {
            _mist.Show(BuildMenuTestData.City(800, 0, 0, new[] { "open_fields" }, 0), _content);
            _mist.Tick(MistView.RevealSeconds * 0.4f);
            Transform near = _mist.Root.transform.Find("Mist (13, 5)");
            Transform far = _mist.Root.transform.Find("Mist (17, 5)");
            Assert.That(near.localScale.x, Is.LessThan(far.localScale.x));
            _mist.Show(BuildMenuTestData.StartCity(), _content);
            _mist.Tick(MistView.RevealSeconds);
            Assert.That(_mist.Root.transform.Find("Mist (13, 5)").localScale, Is.EqualTo(Vector3.one));
            _mist.Show(BuildMenuTestData.City(800, 0, 0, new[] { "open_fields", "land_survey" }, 0), _content);
            _mist.Tick(MistView.RevealSeconds);
            Assert.That(_mist.Root.transform.childCount, Is.Zero);
        }

        /// <summary>Deep terrain meshes cannot poke through, even on a swap between saves with equal research counts.</summary>
        [Test]
        public void CloudWorldHidesOnlyUndiscoveredGround()
        {
            CityWorld world = _parent.AddComponent<CityWorld>();
            typeof(CityWorld).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(world, null);
            world.ShowGrid(new CityGrid(18, 14), _content.Map);
            world.ShowCity(BuildMenuTestData.StartCity(), _content);
            world.ShowCity(BuildMenuTestData.StartCity(), _content);
            world.ShowCity(BuildMenuTestData.City(800, 0, 0, new[] { "open_fields" }, 0), _content);
            Transform tiles = world.Ground!.Root.transform;
            Assert.That(tiles.Find("Tile (1, 5)").gameObject.activeSelf, Is.True, "A glimpse through the fringe");
            Assert.That(tiles.Find("Tile (0, 5)").gameObject.activeSelf, Is.True, "Second row remains partly translucent");
            Assert.That(tiles.Find("Tile (0, 0)").gameObject.activeSelf, Is.False);
            Assert.That(tiles.Find("Tile (16, 5)").gameObject.activeSelf, Is.True);
            world.ShowCity(BuildMenuTestData.City(800, 0, 0, new[] { "land_survey" }, 0), _content);
            Assert.That(tiles.Find("Tile (0, 0)").gameObject.activeSelf, Is.True);
            Assert.That(tiles.Find("Tile (16, 5)").gameObject.activeSelf, Is.False);
            typeof(CityWorld).GetMethod("OnDestroy", BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(world, null);
        }

        /// <summary>The frontier has gaps on a translucent veil. Depth changes coverage, keeping the same low skyline.</summary>
        [Test]
        public void CloudDensityIncreasesWithoutGrowingTaller()
        {
            Transform fringe = _mist.Root.transform.Find("Mist (13, 5)");
            Transform deep = _mist.Root.transform.Find("Mist (17, 5)");
            Assert.That(fringe.Find("Cloud floor").GetComponent<Renderer>().sharedMaterial.color.a, Is.InRange(0.1f, 0.5f));
            Assert.That(deep.Find("Cloud floor").GetComponent<Renderer>().sharedMaterial.color.a, Is.EqualTo(1f));
            foreach (Transform tile in _mist.Root.transform)
            {
                Bounds bank = tile.Find("Bank").GetComponentInChildren<Renderer>().bounds;
                Assert.That(bank.size.y, Is.InRange(0.24f, 0.42f), tile.name);
            }

            Assert.That(fringe.Find("Bank").GetComponentInChildren<Renderer>().bounds.size.x, Is.LessThan(1f));
            Assert.That(deep.Find("Bank").GetComponentInChildren<Renderer>().bounds.size.x, Is.GreaterThan(1f));
        }

        /// <summary>Placement markers cannot disclose site validity under the patchy veil.</summary>
        [Test]
        public void PlacementHintsHideUnderTheCloudFringe()
        {
            var grid = new CityGrid(18, 14);
            var ground = new GroundTiles(grid, new TileSelection(grid), _parent.transform, _content.Map);
            try
            {
                ground.ShowOpenLand(_mist);
                Renderer fringe = ground.Root.transform.Find("Tile (13, 5)").GetComponentInChildren<Renderer>();
                Material original = fringe.sharedMaterial;
                var hints = new TileHint[18 * 14];
                System.Array.Fill(hints, TileHint.Closed);
                hints[5 * 18 + 13] = TileHint.Blocked;
                ground.ShowHints(hints);
                Assert.That(fringe.sharedMaterial, Is.SameAs(original));
                Assert.That(ground.Root.transform.Find("Placement hints"), Is.Null);
                _mist.Show(BuildMenuTestData.City(800, 0, 0, new[] { "open_fields" }, 0), _content);
                ground.ShowOpenLand(_mist);
                Assert.That(fringe.sharedMaterial, Is.SameAs(original));
                Mesh markers = ground.Root.transform.Find("Placement hints").GetComponent<MeshFilter>().sharedMesh;
                Assert.That(markers.GetIndexCount(1), Is.EqualTo(12));
            }
            finally
            {
                ground.Destroy();
            }
        }

        /// <summary>Every tile of areas B and C has mist, no tile of area A has: 18 × 14 tiles, 110 of them open.</summary>
        [Test]
        public void Show_TheStartCity_PutsMistOnEveryClosedTile()
        {
            Assert.That(_mist.MistTileCount, Is.EqualTo(18 * 14 - 110));
            Assert.That(_mist.HasMistAt(new GridCoordinate(0, 0)), Is.True, "area B");
            Assert.That(_mist.HasMistAt(new GridCoordinate(15, 5)), Is.True, "area C");
            Assert.That(_mist.HasMistAt(new GridCoordinate(5, 5)), Is.False, "area A");
        }

        /// <summary>A closed tile beside open land is an edge tile (flatter puffs and a survey stake); a closed tile with closed land all round is not.</summary>
        [Test]
        public void Show_TheTilesBesideOpenLand_AreTheEdge()
        {
            Assert.That(_mist.IsEdgeAt(new GridCoordinate(1, 5)), Is.True, "beside (2, 5)");
            Assert.That(_mist.IsEdgeAt(new GridCoordinate(13, 5)), Is.True, "beside (12, 5)");
            Assert.That(_mist.IsEdgeAt(new GridCoordinate(0, 5)), Is.False);
            Assert.That(_mist.IsEdgeAt(new GridCoordinate(5, 5)), Is.False, "open land has no mist");
            Assert.That(_mist.Root.transform.Find("Mist (1, 5)").Find(MistView.StakeName), Is.Not.Null);
            Assert.That(_mist.Root.transform.Find("Mist (0, 5)").Find(MistView.StakeName), Is.Null);
        }

        /// <summary>
        /// When area C opens its mist lifts: the tiles are revealing until <see cref="MistView.RevealSeconds"/> have passed, then their mist is
        /// gone; area B keeps its mist, and the tiles beside the new open land become the edge.
        /// </summary>
        [Test]
        public void Show_AfterAnAreaOpens_ItsMistLiftsAndIsGone()
        {
            int before = _mist.MistTileCount;

            _mist.Show(BuildMenuTestData.City(800, 0, 0, new[] { "open_fields" }, 0), _content);

            Assert.That(_mist.RevealingTileCount, Is.EqualTo(5 * 14));
            Assert.That(_mist.HasMistAt(new GridCoordinate(15, 5)), Is.False, "no longer counted as mist");
            _mist.Tick(MistView.RevealSeconds * 0.5f);
            Assert.That(_mist.RevealingTileCount, Is.EqualTo(5 * 14), "still lifting");
            _mist.Tick(MistView.RevealSeconds);
            Assert.That(_mist.RevealingTileCount, Is.Zero);
            Assert.That(_mist.Root.transform.Find("Mist (15, 5)"), Is.Null);
            Assert.That(_mist.MistTileCount, Is.EqualTo(before - 5 * 14));
            Assert.That(_mist.HasMistAt(new GridCoordinate(0, 0)), Is.True);
        }

        /// <summary>A city shown again with the same open land changes nothing and makes no new objects.</summary>
        [Test]
        public void Show_TheSameLandAgain_ChangesNothing()
        {
            int children = _mist.Root.transform.childCount;

            _mist.Show(BuildMenuTestData.StartCity(), _content);

            Assert.That(_mist.Root.transform.childCount, Is.EqualTo(children));
            Assert.That(_mist.RevealingTileCount, Is.Zero);
        }

        /// <summary>Content without a map has no mist at all.</summary>
        [Test]
        public void Show_ContentWithoutAMap_HasNoMist()
        {
            GameContent content = CityTestData.SnapshotsContent();
            var parent = new GameObject("No map parent");
            var mist = new MistView(new CityGrid(content.Rules.GridWidth, content.Rules.GridHeight), parent.transform);
            try
            {
                mist.Show(BuildMenuTestData.StartCity(), content);

                Assert.That((mist.MistTileCount, mist.Root.transform.childCount), Is.EqualTo((0, 0)));
            }
            finally
            {
                mist.Destroy();
                Object.DestroyImmediate(parent);
            }
        }
    }
}
