#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Feedback;
using CityBuilder.Client.Presentation.Inspector;
using CityBuilder.Client.Tests.EditMode.Presentation.Build;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Inspector
{
    /// <summary>
    /// The demolish confirmation (M1-06): its title, the refund (the content's share of the coins paid for the building and its upgrades,
    /// from the engine's preview), the goods that would be lost, and a refusal sentence instead of a Demolish button when the server would
    /// refuse (the Town Hall, a busy building, a research running, workers at work). The intent confirms the loss only when goods would go.
    /// </summary>
    public sealed class DemolishConfirmationTests
    {
        /// <summary>The real content of the fixtures (<c>demolishRefundPermille</c> 500).</summary>
        private GameContent _content = null!;

        /// <summary>Before each test: the content.</summary>
        [SetUp]
        public void LoadContent()
        {
            _content = BuildMenuTestData.Content();
        }

        /// <summary>A finished building of <paramref name="type"/> on (<paramref name="x"/>, 0) at <paramref name="level"/>.</summary>
        private static Building Finished(int id, string type, int x, int level = 1, int workers = 0, IEnumerable<KeyValuePair<ItemId, long>>? store = null)
        {
            return new Building(id, new BuildingTypeId(type), x, 0, level, workers, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, store);
        }

        /// <summary>A city of the buildings, with <paramref name="active"/> running.</summary>
        private static CityState City(IEnumerable<Building> buildings, ActiveResearch? active = null)
        {
            return new CityState(0, 1, 20, 500, buildings, Array.Empty<ResearchId>(), active);
        }

        /// <summary>An empty cottage gives back half its 50 coins and loses nothing: no loss line, and the intent doesn't confirm a loss.</summary>
        [Test]
        public void Create_AnEmptyCottage_ShowsTheRefundAndNoLoss()
        {
            DemolishConfirmation confirmation = DemolishConfirmation.Create(_content, City(new[] { Finished(1, "house", 0) }), 1);

            Assert.That(confirmation.CanDemolish, Is.True);
            Assert.That(confirmation.TitleText, Is.EqualTo("Demolish Cottage?"));
            Assert.That(confirmation.RefundText, Is.EqualTo("You get 25 Coins back"));
            Assert.That(confirmation.LossText, Is.Empty);
            Assert.That(confirmation.Intent, Is.EqualTo(CommandIntent.DemolishBuilding(1, false)));
        }

        /// <summary>A level-2 cottage counts its upgrade's coins too: (50 + 120) / 2 = 85.</summary>
        [Test]
        public void Create_AnUpgradedCottage_CountsTheUpgradesCoins()
        {
            DemolishConfirmation confirmation = DemolishConfirmation.Create(_content, City(new[] { Finished(1, "house", 0, level: 2) }), 1);

            Assert.That(confirmation.RefundText, Is.EqualTo("You get 85 Coins back"));
        }

        /// <summary>A warehouse with goods names each good that would be lost, in content order, and the intent confirms the loss.</summary>
        [Test]
        public void Create_AWarehouseWithGoods_NamesTheGoodsLost()
        {
            var store = new[] { new KeyValuePair<ItemId, long>(new ItemId("logs"), 20), new KeyValuePair<ItemId, long>(new ItemId("planks"), 5) };

            DemolishConfirmation confirmation = DemolishConfirmation.Create(_content, City(new[] { Finished(1, "warehouse", 0, store: store) }), 1);

            Assert.That(confirmation.RefundText, Is.EqualTo("You get 50 Coins back"));
            Assert.That(confirmation.LossText, Is.EqualTo("Lost with it: 20 Logs, 5 Planks"));
            Assert.That(confirmation.Intent, Is.EqualTo(CommandIntent.DemolishBuilding(1, true)));
        }

        /// <summary>The Town Hall can never be demolished: a refusal sentence, no intent.</summary>
        [Test]
        public void Create_TheTownHall_IsRefused()
        {
            DemolishConfirmation confirmation = DemolishConfirmation.Create(_content, City(new[] { Finished(1, "town_hall", 0) }), 1);

            Assert.That(confirmation.CanDemolish, Is.False);
            Assert.That(confirmation.RefusalText, Is.EqualTo(Sentence(ApiErrorCodes.NotDemolishable)));
            Assert.That(confirmation.Intent, Is.Null);
        }

        /// <summary>An unfinished cottage offers demolition with the same coin refund as a finished cottage.</summary>
        [Test]
        public void Create_ABuildingUnderConstruction_OffersDemolition()
        {
            var site = new Building(1, new BuildingTypeId("house"), 0, 0, 1, 0, BuildingPhase.Constructing, 0, 100, 0, 0, 0, 0);

            DemolishConfirmation confirmation = DemolishConfirmation.Create(_content, City(new[] { site }), 1);

            Assert.That(confirmation.Intent, Is.EqualTo(CommandIntent.DemolishBuilding(1, false)));
            Assert.That(confirmation.RefundText, Is.EqualTo("You get 25 Coins back"));
        }

        /// <summary>The scriptorium can't go while a research runs in it.</summary>
        [Test]
        public void Create_TheScriptoriumWhileResearching_IsRefused()
        {
            var research = new ActiveResearch(new ResearchId("trade_charter"), 0, 600);

            DemolishConfirmation confirmation = DemolishConfirmation.Create(_content, City(new[] { Finished(1, "scriptorium", 0) }, research), 1);

            Assert.That((confirmation.CanDemolish, confirmation.RefusalText), Is.EqualTo((false, Sentence(ApiErrorCodes.ResearchInProgress))));
        }

        /// <summary>A cottage whose 4 workers are all at work can't go: the woodcutters would lose them.</summary>
        [Test]
        public void Create_ACottageWhoseWorkersAreBusy_IsRefused()
        {
            CityState city = City(new[] { Finished(1, "house", 0), Finished(2, "woodcutter", 1, workers: 2), Finished(3, "woodcutter", 2, workers: 2) });

            DemolishConfirmation confirmation = DemolishConfirmation.Create(_content, city, 1);

            Assert.That((confirmation.CanDemolish, confirmation.RefusalText), Is.EqualTo((false, Sentence(ApiErrorCodes.InsufficientWorkers))));
        }

        /// <summary>The player's sentence for a code, as a refusal from the server would show it.</summary>
        private static string Sentence(string code)
        {
            Assert.That(FeedbackMessages.TryGetErrorMessage(code, out string message), Is.True);
            return message;
        }
    }
}
