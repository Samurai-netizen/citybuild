#nullable enable

using System;
using CityBuilder.Client.Presentation.Inspector;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Client.Tests.EditMode.Presentation.Hud;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Inspector
{
    /// <summary>
    /// The Order board button of the building inspector (M1-05, spec part C: "the order board in the Trading Post's inspector"): only a finished
    /// building of the content's order building type has it; it opens the board even offline (it sends nothing).
    /// </summary>
    public sealed class OrdersInspectorTests
    {
        /// <summary>The real content of the fixtures.</summary>
        private GameContent _content = null!;

        /// <summary>Before each test: the content.</summary>
        [SetUp]
        public void LoadContent()
        {
            _content = HudTestData.OpenGrassContent();
        }

        /// <summary>A finished Trading Post has the button; a Trading Post being built, a woodcutter and a house don't.</summary>
        [Test]
        public void OrderBoardButton_OnAFinishedTradingPostOnly()
        {
            var post = new Building(1, new BuildingTypeId("trading_post"), 2, 2, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
            var site = new Building(2, new BuildingTypeId("trading_post"), 4, 2, 1, 0, BuildingPhase.Constructing, 0, 100, 0, 0, 0, 0);
            var woodcutter = new Building(3, new BuildingTypeId("woodcutter"), 6, 2, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);

            Assert.That(Model(post, CommandAvailability.Allowed).HasOrderBoard, Is.True);
            Assert.That(Model(post, CommandAvailability.For(Client.Core.ConnectionState.Offline)).HasOrderBoard, Is.True);
            Assert.That(Model(site, CommandAvailability.Allowed).HasOrderBoard, Is.False);
            Assert.That(Model(woodcutter, CommandAvailability.Allowed).HasOrderBoard, Is.False);
            Assert.That(Model(HudTestData.House(4, 2), CommandAvailability.Allowed).HasOrderBoard, Is.False);
        }

        /// <summary>The inspector model of <paramref name="building"/> alone in a city.</summary>
        private BuildingInspectorModel Model(Building building, CommandAvailability availability)
        {
            var city = new CityState(0, 1, 10, 700, new[] { building }, Array.Empty<ResearchId>(), null);
            BuildingInspectorModel? model = BuildingInspectorModel.Create(_content, city, building, new InspectorPending(null, false), availability);
            Assert.That(model, Is.Not.Null);
            return model!;
        }
    }
}
