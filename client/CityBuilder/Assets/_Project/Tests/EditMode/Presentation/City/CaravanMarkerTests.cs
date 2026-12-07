#nullable enable

using System;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Tests.EditMode.Presentation.Hud;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.EditMode.Presentation.City
{
    /// <summary>
    /// The caravan's placeholder on the map (M1-05, spec part C: "the caravan's arrival on the map (placeholder)"): while a caravan is in
    /// town a cart stands on the first free tile beside the first finished Trading Post (right, below, left, above); without a caravan or a
    /// finished Trading Post there is none. The view puts the cart on that tile and takes it away again.
    /// </summary>
    public sealed class CaravanMarkerTests
    {
        /// <summary>The real content of the fixtures.</summary>
        private GameContent _content = null!;

        /// <summary>Before each test: the content.</summary>
        [SetUp]
        public void LoadContent()
        {
            _content = HudTestData.OpenGrassContent();
        }

        /// <summary>A caravan in town stands right of the finished Trading Post; without a caravan there is no cart.</summary>
        [Test]
        public void TileFor_CaravanInTown_IsRightOfTheTradingPost()
        {
            CityState city = City(Post(1, 4, 6));

            Assert.That(CaravanMarker.TileFor(city, _content, caravanInTown: true), Is.EqualTo(((int X, int Y)?)(5, 6)));
            Assert.That(CaravanMarker.TileFor(city, _content, caravanInTown: false), Is.Null);
        }

        /// <summary>A building on the right moves the cart below the Trading Post, and one there too moves it to the left.</summary>
        [Test]
        public void TileFor_RightTaken_TakesTheNextFreeSide()
        {
            CityState rightTaken = City(Post(1, 4, 6), House(2, 5, 6));
            CityState twoTaken = City(Post(1, 4, 6), House(2, 5, 6), House(3, 4, 5));

            Assert.That(CaravanMarker.TileFor(rightTaken, _content, caravanInTown: true), Is.EqualTo(((int X, int Y)?)(4, 5)));
            Assert.That(CaravanMarker.TileFor(twoTaken, _content, caravanInTown: true), Is.EqualTo(((int X, int Y)?)(3, 6)));
        }

        /// <summary>A Trading Post still being built has no caravan beside it.</summary>
        [Test]
        public void TileFor_NoFinishedTradingPost_HasNoCart()
        {
            var site = new Building(1, new BuildingTypeId("trading_post"), 4, 6, 1, 0, BuildingPhase.Constructing, 0, 100, 0, 0, 0, 0);

            Assert.That(CaravanMarker.TileFor(City(site), _content, caravanInTown: true), Is.Null);
        }

        /// <summary>The view puts one cart on the tile's centre and takes it away for null.</summary>
        [Test]
        public void Show_PutsTheCartOnTheTile_AndNullTakesItAway()
        {
            var grid = new CityGrid(10, 10);
            var parent = new GameObject("Test caravan parent");
            try
            {
                var marker = new CaravanMarker(grid, parent.transform);

                marker.Show((5, 6));

                Transform cart = parent.transform.Find(CaravanMarker.RootName);
                Assert.That(cart, Is.Not.Null);
                Assert.That(cart.gameObject.activeSelf, Is.True);
                Assert.That(cart.position, Is.EqualTo(grid.ToWorldCenter(new GridCoordinate(5, 6))));
                marker.Show(null);
                Assert.That(cart.gameObject.activeSelf, Is.False);
                marker.Destroy();
                Assert.That(parent.transform.Find(CaravanMarker.RootName), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        /// <summary>
        /// The cart is the two delivered wagons of AR-M1-05 side by side on the tile: the covered wagon and the barrel cart, each a model (not a
        /// primitive), without a collider and inside the tile.
        /// </summary>
        [Test]
        public void Show_WithTheDeliveredModels_PutsBothWagonsInsideTheTile()
        {
            var parent = new GameObject("Test caravan parent");
            try
            {
                var marker = new CaravanMarker(new CityGrid(10, 10), parent.transform);

                marker.Show((5, 6));

                Transform cart = parent.transform.Find(CaravanMarker.RootName);
                foreach (string name in new[] { CaravanMarker.WagonName, CaravanMarker.SecondWagonName })
                {
                    Transform wagon = cart.Find(name);
                    Assert.That(wagon, Is.Not.Null, name);
                    Assert.That(wagon.GetComponentInChildren<MeshFilter>().sharedMesh.name, Does.Contain("caravan_wagon"), name + " is the delivered model");
                    Assert.That(wagon.GetComponentInChildren<Collider>(), Is.Null, name);
                    Bounds bounds = wagon.GetComponentInChildren<Renderer>().bounds;
                    Vector3 centre = cart.position;
                    Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(centre.x - 0.5f), name);
                    Assert.That(bounds.max.x, Is.LessThanOrEqualTo(centre.x + 0.5f), name);
                    Assert.That(bounds.min.z, Is.GreaterThanOrEqualTo(centre.z - 0.5f), name);
                    Assert.That(bounds.max.z, Is.LessThanOrEqualTo(centre.z + 0.5f), name);
                }

                Assert.That(cart.childCount, Is.EqualTo(2), "no placeholder parts beside the models");
                marker.Destroy();
            }
            finally
            {
                Object.DestroyImmediate(parent);
            }
        }

        /// <summary>A finished Trading Post at (<paramref name="x"/>, <paramref name="y"/>).</summary>
        private static Building Post(int id, int x, int y)
        {
            return new Building(id, new BuildingTypeId("trading_post"), x, y, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        }

        /// <summary>A finished cottage at (<paramref name="x"/>, <paramref name="y"/>).</summary>
        private static Building House(int id, int x, int y)
        {
            return new Building(id, new BuildingTypeId("house"), x, y, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        }

        /// <summary>A city of <paramref name="buildings"/> alone.</summary>
        private static CityState City(params Building[] buildings)
        {
            return new CityState(0, 1, 10, 700, buildings, Array.Empty<ResearchId>(), null);
        }
    }
}
