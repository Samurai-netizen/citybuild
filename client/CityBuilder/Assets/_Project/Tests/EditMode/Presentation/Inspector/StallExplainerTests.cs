#nullable enable

using CityBuilder.Client.Presentation.Inspector;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Inspector
{
    /// <summary>
    /// EditMode tests for <see cref="StallExplainerModel"/> (M1-10 part B): verifies every <see cref="StallKind"/> maps to a clear
    /// localized explanation and the right one-tap fix action, and that a running or constructing building returns null.
    /// </summary>
    public sealed class StallExplainerTests
    {
        /// <summary>Real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>Previous UI language restored after each test.</summary>
        private Language _previousLanguage;

        /// <summary>Sets up Era I content and English localization.</summary>
        [SetUp]
        public void SetUp()
        {
            _previousLanguage = Loc.CurrentLanguage;
            Loc.SetLanguage(Language.En);
            _content = Content();
        }

        /// <summary>Restores the previous UI language.</summary>
        [TearDown]
        public void TearDown()
        {
            Loc.SetLanguage(_previousLanguage);
        }

        /// <summary>NoWorkers with no free workers in town suggests opening the Build menu (for a Cottage).</summary>
        [Test]
        public void NoWorkers_WithZeroFreeWorkers_OffersOpenBuildMenu()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            Building woodcutter = PlaceBuilt(city, "woodcutter");

            StallExplainerModel? explainer = StallExplainerModel.Create(_content, city, woodcutter);

            Assert.That(explainer, Is.Not.Null);
            Assert.That(explainer!.Kind, Is.EqualTo(StallKind.NoWorkers));
            Assert.That(explainer.Action, Is.EqualTo(StallFixAction.OpenBuildMenu));
            Assert.That(explainer.ExplanationText, Is.Not.Empty);
            Assert.That(explainer.ActionText, Is.Not.Empty);
        }

        /// <summary>NoWorkers with free workers available offers AssignWorker directly.</summary>
        [Test]
        public void NoWorkers_WithFreeWorkers_OffersAssignWorker()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            PlaceBuilt(city, "house");
            Building woodcutter = PlaceBuilt(city, "woodcutter");
            CityRules.AssignWorkers(city, _content, woodcutter.Id, 0);

            StallExplainerModel? explainer = StallExplainerModel.Create(_content, city, woodcutter);

            Assert.That(explainer, Is.Not.Null);
            Assert.That(explainer!.Kind, Is.EqualTo(StallKind.NoWorkers));
            Assert.That(explainer.Action, Is.EqualTo(StallFixAction.AssignWorker));
        }

        /// <summary>Paused producer offers Resume.</summary>
        [Test]
        public void Paused_OffersResume()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            PlaceBuilt(city, "house");
            Building woodcutter = PlaceBuilt(city, "woodcutter");
            CityRules.AssignWorkers(city, _content, woodcutter.Id, 1);
            CityRules.SetPaused(city, _content, woodcutter.Id, paused: true);
            Simulator.Advance(city, _content, 120);

            StallExplainerModel? explainer = StallExplainerModel.Create(_content, city, woodcutter);

            Assert.That(explainer, Is.Not.Null);
            Assert.That(explainer!.Kind, Is.EqualTo(StallKind.Paused));
            Assert.That(explainer.Action, Is.EqualTo(StallFixAction.Resume));
        }

        /// <summary>Running producer is not stalled and returns null.</summary>
        [Test]
        public void RunningProducer_ReturnsNull()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            PlaceBuilt(city, "house");
            Building woodcutter = PlaceBuilt(city, "woodcutter");
            CityRules.AssignWorkers(city, _content, woodcutter.Id, 1);
            Simulator.Advance(city, _content, 1);

            StallExplainerModel? explainer = StallExplainerModel.Create(_content, city, woodcutter);

            Assert.That(explainer, Is.Null);
        }

        /// <summary>MissingInput offers OpenBuildMenu when no producer of the input exists, and SendDelivery when one does.</summary>
        [Test]
        public void MissingInput_AdaptsToWhetherProducerExists()
        {
            Assert.That(_content.TryGetBuilding(new BuildingTypeId("house"), out BuildingDefinition? houseDef), Is.True);
            Assert.That(_content.TryGetBuilding(new BuildingTypeId("sawmill"), out BuildingDefinition? sawmillDef), Is.True);
            var house = new Building(1, houseDef!.Id, 2, 2, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
            var sawmill = new Building(2, sawmillDef!.Id, 3, 2, 1, 1, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
            var city = new CityState(0, 1, 3, 1000, new[] { house, sawmill }, System.Array.Empty<ResearchId>(), null);

            StallExplainerModel? noProducer = StallExplainerModel.Create(_content, city, sawmill);
            Assert.That(noProducer, Is.Not.Null);
            Assert.That(noProducer!.Kind, Is.EqualTo(StallKind.MissingInput));
            Assert.That(noProducer.Action, Is.EqualTo(StallFixAction.OpenBuildMenu));

            PlaceBuilt(city, "woodcutter");
            StallExplainerModel? withProducer = StallExplainerModel.Create(_content, city, sawmill);
            Assert.That(withProducer, Is.Not.Null);
            Assert.That(withProducer!.Kind, Is.EqualTo(StallKind.MissingInput));
            Assert.That(withProducer.Action, Is.EqualTo(StallFixAction.SendDelivery));
        }

        /// <summary>Places and completes a building with no goods cost on the first valid open ground tile.</summary>
        private Building PlaceBuilt(CityState city, string typeId)
        {
            Assert.That(_content.TryGetBuilding(new BuildingTypeId(typeId), out BuildingDefinition? def), Is.True);
            for (int y = 0; y < _content.Rules.GridHeight; y++)
            {
                for (int x = 0; x < _content.Rules.GridWidth; x++)
                {
                    if (CityQueries.TileAt(city, x, y) == TileContent.Ground
                        && CityQueries.IsLandOpen(city, _content, x, y)
                        && !CityQueries.SiteError(_content, def!, x, y).HasValue)
                    {
                        CityRules.PlaceBuilding(city, _content, def!.Id, x, y);
                        Building placed = city.Buildings[city.Buildings.Count - 1];
                        Simulator.Advance(city, _content, def.BuildSeconds + 10);
                        return placed;
                    }
                }
            }

            throw new AssertionException("No valid tile found for " + typeId);
        }
    }
}
