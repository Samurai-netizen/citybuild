#nullable enable

using System.Collections.Generic;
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
    /// EditMode tests for <see cref="TutorialGuideModel"/> (M1-10 part B): proves the guide is driven solely by the current snapshot
    /// (one test per Chapter 1 step so killing the app at any step restores the exact right step), never blocks taps after dismissing a line,
    /// ends permanently once Chapter 1 is claimed, respects Settings "Skip tutorial", and provides portrait paths and placeholder initials.
    /// </summary>
    public sealed class TutorialGuideModelTests
    {
        /// <summary>Real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>Previous UI language restored after each test.</summary>
        private Language _previousLanguage;

        /// <summary>Loads Era I content and sets English for deterministic string assertions.</summary>
        [SetUp]
        public void SetUp()
        {
            _previousLanguage = Loc.CurrentLanguage;
            Loc.SetLanguage(Language.En);
            _content = Content();
        }

        /// <summary>Restores the previous language.</summary>
        [TearDown]
        public void TearDown()
        {
            Loc.SetLanguage(_previousLanguage);
        }

        /// <summary>Step 1: fresh Chapter 1 snapshot with unnamed town prompts NameTown with Brother Ambrose (calm).</summary>
        [Test]
        public void Step1_NameTown_DerivedFromSnapshotAlone()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 1);

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.IsActive, Is.True);
            Assert.That(model.Step, Is.EqualTo(TutorialStepId.NameTown));
            Assert.That(model.Advisor, Is.EqualTo(AdvisorId.Scribe));
            Assert.That(model.Mood, Is.EqualTo(AdvisorMood.Calm));
            Assert.That(model.PortraitResourcePath, Is.EqualTo("UI/Portraits/adv_scribe_calm"));
            Assert.That(model.PlaceholderInitials, Is.Not.Empty);
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.TownName));
        }

        /// <summary>Step 2: after c1_name_town is completed and claimed, prompts BuildCottage with Master Gordon.</summary>
        [Test]
        public void Step2_BuildCottage_AfterTownNamed()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 1, Claimed("c1_name_town"));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.BuildCottage));
            Assert.That(model.Advisor, Is.EqualTo(AdvisorId.Builder));
            Assert.That(model.PortraitResourcePath, Is.EqualTo("UI/Portraits/adv_builder_calm"));
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.BuildButton));
        }

        /// <summary>Step 3: after Cottage is claimed, prompts BuildWoodcutter.</summary>
        [Test]
        public void Step3_BuildWoodcutter_AfterCottage()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 1, Claimed("c1_name_town"), Claimed("c1_cottage"));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.BuildWoodcutter));
            Assert.That(model.Advisor, Is.EqualTo(AdvisorId.Builder));
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.BuildButton));
        }

        /// <summary>Step 4: after Woodcutter is built with 0 workers, spotlights BuildingInspector to assign workers.</summary>
        [Test]
        public void Step4_ProduceLogs_UnstaffedWoodcutterSpotlightsInspector()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            PlaceBuilt(city, "woodcutter");
            ChronicleSnapshot chronicle = Snapshot(_content, 1, Claimed("c1_name_town"), Claimed("c1_cottage"), Claimed("c1_woodcutter"));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.ProduceLogs));
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.BuildingInspector));
        }

        /// <summary>Step 5: after c1_logs is claimed, prompts BuildScriptorium.</summary>
        [Test]
        public void Step5_BuildScriptorium_AfterLogs()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(
                _content,
                1,
                Claimed("c1_name_town"),
                Claimed("c1_cottage"),
                Claimed("c1_woodcutter"),
                Claimed("c1_logs"));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.BuildScriptorium));
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.BuildButton));
        }

        /// <summary>Step 6: after Scriptorium is claimed, prompts ResearchTradeCharter and spotlights ResearchButton.</summary>
        [Test]
        public void Step6_ResearchTradeCharter_AfterScriptorium()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(
                _content,
                1,
                Claimed("c1_name_town"),
                Claimed("c1_cottage"),
                Claimed("c1_woodcutter"),
                Claimed("c1_logs"),
                Claimed("c1_scriptorium"));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.ResearchTradeCharter));
            Assert.That(model.Advisor, Is.EqualTo(AdvisorId.Scribe));
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.ResearchButton));
        }

        /// <summary>Step 7: after Trade Charter is claimed and no Sawmill stands yet, spotlights BuildButton to build a Sawmill.</summary>
        [Test]
        public void Step7_ProducePlanks_WithoutSawmillSpotlightsBuild()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(
                _content,
                1,
                Claimed("c1_name_town"),
                Claimed("c1_cottage"),
                Claimed("c1_woodcutter"),
                Claimed("c1_logs"),
                Claimed("c1_scriptorium"),
                Claimed("c1_trade_charter"));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.ProducePlanks));
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.BuildButton));
        }

        /// <summary>Step 8: after Planks are claimed, prompts ProduceFirstCoins with Agatha (merchant).</summary>
        [Test]
        public void Step8_ProduceFirstCoins_AfterPlanks()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(
                _content,
                1,
                Claimed("c1_name_town"),
                Claimed("c1_cottage"),
                Claimed("c1_woodcutter"),
                Claimed("c1_logs"),
                Claimed("c1_scriptorium"),
                Claimed("c1_trade_charter"),
                Claimed("c1_planks"));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.ProduceFirstCoins));
            Assert.That(model.Advisor, Is.EqualTo(AdvisorId.Merchant));
            Assert.That(model.PortraitResourcePath, Is.EqualTo("UI/Portraits/adv_merchant_calm"));
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.BuildButton));
        }

        /// <summary>Any completed, unclaimed Chapter 1 goal switches to ClaimReward with glad expression and spotlights ChronicleButton.</summary>
        [Test]
        public void UnclaimedGoal_PromptsClaimRewardWithGladMood()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 1, Goal("c1_name_town", 1, 1, 1, completedAt: 10));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.ClaimReward));
            Assert.That(model.Mood, Is.EqualTo(AdvisorMood.Glad));
            Assert.That(model.PortraitResourcePath, Is.EqualTo("UI/Portraits/adv_scribe_glad"));
            Assert.That(model.Spotlight, Is.EqualTo(TutorialSpotlightTarget.ChronicleButton));
        }

        /// <summary>Once Chapter 1 is claimed (OpenChapter &gt; 1), the guide ends permanently for returning accounts.</summary>
        [Test]
        public void Chapter2Open_EndsTutorialPermanently()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, openChapter: 2);

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.IsActive, Is.False);
            Assert.That(model.Step, Is.EqualTo(TutorialStepId.None));
        }

        /// <summary>The last Chapter 1 reward can wait after the engine has opened Chapter 2.</summary>
        [Test]
        public void Chapter2OpenWithOutstandingFirstSale_StillGuidesTheClaim()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 2, Goal("c1_first_coins", 1, 10, 10, completedAt: 10));

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false);

            Assert.That(model.Step, Is.EqualTo(TutorialStepId.ClaimReward));
            Assert.That(model.Advisor, Is.EqualTo(AdvisorId.Merchant));
        }

        /// <summary>Courier advice uses the adviser id written by Era I content.</summary>
        [Test]
        public void ParseAdvisor_RecognizesCourierMaster()
        {
            Assert.That(TutorialGuideModel.ParseAdvisor("courier_master"), Is.EqualTo(AdvisorId.Courier));
        }

        /// <summary>Skipping the tutorial in Settings disables the guide immediately.</summary>
        [Test]
        public void TutorialSkipped_DisablesGuide()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 1);

            TutorialGuideModel model = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: true);

            Assert.That(model.IsActive, Is.False);
        }

        /// <summary>Dismissing the current step's advisor line hides the banner without deactivating the guide.</summary>
        [Test]
        public void DismissingLine_HidesBannerWithoutBlockingNextStep()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            ChronicleSnapshot chronicle = Snapshot(_content, 1);

            TutorialGuideModel dismissed = TutorialGuideModel.Create(_content, city, chronicle, tutorialSkipped: false, dismissedStep: TutorialStepId.NameTown);
            Assert.That(dismissed.IsActive, Is.True);
            Assert.That(dismissed.ShowsBanner, Is.False);

            // Advancing to the next step shows the banner again.
            ChronicleSnapshot next = Snapshot(_content, 1, Claimed("c1_name_town"));
            TutorialGuideModel nextStep = TutorialGuideModel.Create(_content, city, next, tutorialSkipped: false, dismissedStep: TutorialStepId.NameTown);
            Assert.That(nextStep.Step, Is.EqualTo(TutorialStepId.BuildCottage));
            Assert.That(nextStep.ShowsBanner, Is.True);
        }

        /// <summary>Helper creating a completed and claimed Chapter 1 goal progress record.</summary>
        private static GoalProgress Claimed(string id) => Goal(id, 1, 1, 1, completedAt: 10, claimedAt: 11);

        /// <summary>Places and finishes a building of <paramref name="typeId"/> on the first valid open ground tile.</summary>
        private void PlaceBuilt(CityState city, string typeId)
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
                        CityBuilder.Simulation.Settlement.Simulator.Advance(city, _content, def.BuildSeconds + 10);
                        return;
                    }
                }
            }
        }
    }
}
