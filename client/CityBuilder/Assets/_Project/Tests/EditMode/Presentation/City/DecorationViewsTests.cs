#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.EditMode.Presentation.City
{
    /// <summary>
    /// The town's placed decorations on the map (M1-06, spec part C): one object per placed decoration on its tile, the delivered model of
    /// AR-M1-06; a decoration put away loses its object, one placed again gets one, and a city that changes nothing changes no object.
    /// </summary>
    public sealed class DecorationViewsTests
    {
        /// <summary>The well's id.</summary>
        private static readonly DecorationId Well = new DecorationId("well");

        /// <summary>The bench's id.</summary>
        private static readonly DecorationId Bench = new DecorationId("bench");

        /// <summary>The grid the decorations stand on.</summary>
        private readonly CityGrid _grid = new CityGrid(8, 8);

        /// <summary>The parent object of the view under test.</summary>
        private GameObject _parent = null!;

        /// <summary>The view under test.</summary>
        private DecorationViews _views = null!;

        /// <summary>Before each test: an empty view under a new parent.</summary>
        [SetUp]
        public void CreateViews()
        {
            _parent = new GameObject("Test parent");
            _views = new DecorationViews(_grid, _parent.transform);
        }

        /// <summary>After each test: the objects go.</summary>
        [TearDown]
        public void DestroyViews()
        {
            _views.Destroy();
            Object.DestroyImmediate(_parent);
        }

        /// <summary>A city with these placed decorations and nothing else.</summary>
        private static CityState City(params PlacedDecoration[] placed)
        {
            return new CityState(
                0, 1, 2, 500, Array.Empty<Building>(), Array.Empty<ResearchId>(), null,
                ownedDecorations: Array.Empty<KeyValuePair<DecorationId, long>>(),
                placedDecorations: placed);
        }

        /// <summary>Each placed decoration gets one object on its tile's centre, the delivered model's mesh.</summary>
        [Test]
        public void Show_PlacedDecorations_StandOnTheirTiles_AsTheDeliveredModels()
        {
            _views.Show(City(new PlacedDecoration(Well, 2, 3), new PlacedDecoration(Bench, 5, 5)));

            Assert.That(_views.Count, Is.EqualTo(2));
            Transform well = _views.Root.transform.Find("deco_well");
            Assert.That(well, Is.Not.Null);
            Assert.That(well.localPosition, Is.EqualTo(_grid.ToWorldCenter(new GridCoordinate(2, 3))));
            Assert.That(well.GetComponentInChildren<MeshFilter>().sharedMesh.name, Does.Contain("deco_well"), "the delivered model");
        }

        /// <summary>A decoration put away loses its object; the same city again changes no object.</summary>
        [Test]
        public void Show_PutAway_RemovesItsObject_AndTheSameCityKeepsTheOthers()
        {
            _views.Show(City(new PlacedDecoration(Well, 2, 3), new PlacedDecoration(Bench, 5, 5)));
            Transform bench = _views.Root.transform.Find("deco_bench");

            _views.Show(City(new PlacedDecoration(Bench, 5, 5)));
            _views.Show(City(new PlacedDecoration(Bench, 5, 5)));

            Assert.That(_views.Count, Is.EqualTo(1));
            Assert.That(_views.Root.transform.childCount, Is.EqualTo(1));
            Assert.That(_views.Root.transform.Find("deco_bench"), Is.SameAs(bench));
        }

        /// <summary>The model path follows the art's naming rule.</summary>
        [Test]
        public void ModelPath_IsDecoPrefixInEraOne()
        {
            Assert.That(DecorationViews.ModelPath(Well), Is.EqualTo("Models/era1/deco_well"));
        }
    }
}
