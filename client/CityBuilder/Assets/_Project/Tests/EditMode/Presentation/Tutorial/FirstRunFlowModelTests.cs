#nullable enable

using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Tutorial;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Tutorial
{
    /// <summary>
    /// EditMode tests for <see cref="FirstRunFlowModel"/> (M1-10 part C): fresh town walks 3 premise cards into NameTown;
    /// returning accounts, already-named towns, and skipped tutorials never trigger it.
    /// </summary>
    public sealed class FirstRunFlowModelTests
    {
        /// <summary>Real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>Previous UI language.</summary>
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

        /// <summary>A fresh Chapter 1 town walks all 3 premise cards, enters NameTown, and finishes on Complete.</summary>
        [Test]
        public void FreshTown_WalksThreePremiseCardsThenNameTown()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 1);
            var flow = new FirstRunFlowModel();

            Assert.That(flow.TryStart(_content, city, chronicle, tutorialSkipped: false), Is.True);
            Assert.That(flow.Stage, Is.EqualTo(FirstRunStage.Premise));
            Assert.That(flow.CurrentCard().PictureResourcePath, Is.EqualTo("UI/Pictures/premise_1"));

            flow.Next();
            Assert.That(flow.CardIndex, Is.EqualTo(1));
            Assert.That(flow.CurrentCard().PictureResourcePath, Is.EqualTo("UI/Pictures/premise_2"));

            flow.Next();
            Assert.That(flow.CardIndex, Is.EqualTo(2));
            Assert.That(flow.CurrentCard().PictureResourcePath, Is.EqualTo("UI/Pictures/premise_3"));

            flow.Next();
            Assert.That(flow.Stage, Is.EqualTo(FirstRunStage.NameTown));

            flow.Complete();
            Assert.That(flow.Stage, Is.EqualTo(FirstRunStage.Inactive));
        }

        /// <summary>Skipping premise cards jumps directly to NameTown; skipping again closes the flow.</summary>
        [Test]
        public void Skip_JumpsToNameTownThenCloses()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 1);
            var flow = new FirstRunFlowModel();
            flow.TryStart(_content, city, chronicle, tutorialSkipped: false);

            flow.Skip();
            Assert.That(flow.Stage, Is.EqualTo(FirstRunStage.NameTown));

            flow.Skip();
            Assert.That(flow.Stage, Is.EqualTo(FirstRunStage.Inactive));
        }

        /// <summary>Returning accounts (Chapter 2+, already named town, or tutorial skipped) never see the first-run flow.</summary>
        [Test]
        public void ReturningAccount_NeverStartsFirstRunFlow()
        {
            CityState named = CityFactory.CreateStarterCity(_content);
            CityRules.NameTown(named, _content, "Oakford");
            ChronicleSnapshot ch1 = Snapshot(_content, 1);
            ChronicleSnapshot ch2 = Snapshot(_content, 2);

            Assert.That(FirstRunFlowModel.ShouldStart(_content, named, ch1, tutorialSkipped: false), Is.False);
            Assert.That(FirstRunFlowModel.ShouldStart(_content, CityFactory.CreateStarterCity(_content), ch2, tutorialSkipped: false), Is.False);
            Assert.That(FirstRunFlowModel.ShouldStart(_content, CityFactory.CreateStarterCity(_content), ch1, tutorialSkipped: true), Is.False);
        }
    }
}
