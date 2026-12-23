#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Trips;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Client.Tests.EditMode.Presentation.Hud;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Trips
{
    /// <summary>
    /// <see cref="TripFlowModel"/> and the <c>UI/TripBar</c> layout (CR-0008): target selection, item cycling, preset and percentage amounts,
    /// <c>PathFinder</c> path and duration, and the Send button's disable reasons in the server's order.
    /// </summary>
    public sealed class TripFlowModelTests
    {
        /// <summary>The real content of the fixtures.</summary>
        private GameContent _content = null!;

        /// <summary>An 8x8 grid matching the content.</summary>
        private CityGrid _grid = null!;

        /// <summary>Before each test: load content and grid.</summary>
        [SetUp]
        public void SetUp()
        {
            _content = HudTestData.OpenGrassContent();
            _grid = new CityGrid(_content.Rules.GridWidth, _content.Rules.GridHeight);
        }

        /// <summary>Builds a city with a stocked sawmill at (0, 0), a warehouse at (3, 0), a cottage at (0, 2), and optional research.</summary>
        private static CityState TestCity(
            long sawmillLogs = 12,
            long sawmillPlanks = 6,
            int freeWorkers = 2,
            string[]? research = null)
        {
            var store = new List<KeyValuePair<ItemId, long>>();
            if (sawmillLogs > 0)
            {
                store.Add(new KeyValuePair<ItemId, long>(new ItemId("logs"), sawmillLogs));
            }

            if (sawmillPlanks > 0)
            {
                store.Add(new KeyValuePair<ItemId, long>(new ItemId("planks"), sawmillPlanks));
            }

            int assignedInSawmill = Math.Max(0, 4 - freeWorkers);
            var sawmill = new Building(1, new BuildingTypeId("sawmill"), 0, 0, 1, assignedInSawmill, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, store);
            var warehouse = new Building(2, new BuildingTypeId("warehouse"), 3, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
            var cottage = new Building(3, new BuildingTypeId("house"), 0, 2, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);

            var completed = new List<ResearchId>();
            if (research != null)
            {
                foreach (string id in research)
                {
                    completed.Add(new ResearchId(id));
                }
            }

            return new CityState(100, 1, 10, 500, new[] { sawmill, warehouse, cottage }, completed, null);
        }

        /// <summary>
        /// Starting from a stocked building enters PickingTarget and selects its first stocked good and All: all 12 logs, as 2 loads of a worker's
        /// 10 (no courier station yet; CR-0008 D16, D21: the delivery is no longer capped at one load).
        /// </summary>
        [Test]
        public void StartFrom_StockedBuilding_EntersPickingTarget()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(TestCity(sawmillLogs: 12, sawmillPlanks: 6));

            Assert.That(model.StartFrom(1), Is.True);
            Assert.That(model.Phase, Is.EqualTo(TripPhase.PickingTarget));
            Assert.That(model.SourceId, Is.EqualTo(1));
            Assert.That(model.Item, Is.EqualTo(new ItemId("logs")));
            Assert.That(model.Amount, Is.EqualTo(Amount.Preset(new AmountPresetId("all"))));
            Assert.That(model.CarryQuantity, Is.EqualTo(12), "all of the stock, counted at the send");
            Assert.That((model.LoadLimit, model.LoadCount, model.CarrierText), Is.EqualTo((10L, 2L, "a worker")), "a worker carries tripCarryLimit (10) a load");
            Assert.That(model.PromptText, Is.EqualTo("Send from Sawmill — tap a target building"));
            Assert.That(model.CanConfirm, Is.False);
        }

        /// <summary>
        /// "Send goods" from an order card (M1-05) starts a delivery with the source, the target and the good already chosen: it goes straight to
        /// Confirming with the path, and the good is the asked one, not the source's first.
        /// </summary>
        [Test]
        public void StartDelivery_SourceTargetAndGood_GoesStraightToConfirming()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(TestCity(sawmillLogs: 3, sawmillPlanks: 6));

            Assert.That(model.StartDelivery(1, 2, new ItemId("planks")), Is.True);

            Assert.That((model.Phase, model.SourceId, model.TargetId, model.Item), Is.EqualTo((TripPhase.Confirming, (int?)1, (int?)2, new ItemId("planks"))));
            Assert.That(model.PromptText, Is.EqualTo("Send 6 Planks to Warehouse"));
            Assert.That(model.CanConfirm, Is.True);
        }

        /// <summary>A delivery the source can't make (it holds none of the good, or the target is the source or missing) doesn't start.</summary>
        [Test]
        public void StartDelivery_SourceWithoutTheGoodOrNoTarget_DoesNotStart()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(TestCity(sawmillLogs: 3, sawmillPlanks: 0));

            Assert.That(model.StartDelivery(1, 2, new ItemId("planks")), Is.False);
            Assert.That(model.StartDelivery(1, 1, new ItemId("logs")), Is.False);
            Assert.That(model.StartDelivery(1, 9, new ItemId("logs")), Is.False);
            Assert.That((model.Phase, model.SourceId), Is.EqualTo((TripPhase.Idle, (int?)null)));
        }

        /// <summary>Selecting a valid target building computes the PathFinder route and walk duration and enables Confirm.</summary>
        [Test]
        public void SelectTile_ValidTarget_ComputesPathAndEnablesConfirm()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(TestCity(sawmillLogs: 3, sawmillPlanks: 6));
            model.StartFrom(1);

            model.SelectTile(new GridCoordinate(3, 0));

            Assert.That(model.Phase, Is.EqualTo(TripPhase.Confirming));
            Assert.That(model.TargetId, Is.EqualTo(2));
            Assert.That(model.Path.Count, Is.EqualTo(4), "tiles (0,0), (1,0), (2,0), (3,0)");
            Assert.That(model.WalkSeconds, Is.GreaterThan(0));
            Assert.That(model.PromptText, Is.EqualTo("Send 3 Logs to Warehouse"));
            Assert.That(model.DetailText, Does.StartWith("1 load · a worker · walk "));
            Assert.That(model.CanConfirm, Is.True);
            Assert.That(model.HintText, Is.Empty);
        }

        /// <summary>Presets (all, half, quarter), item cycling, and percentage amounts (once researched) update the carry quantity.</summary>
        [Test]
        public void ItemCycling_Presets_AndPercentages_UpdateCarryQuantity()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(TestCity(sawmillLogs: 3, sawmillPlanks: 4, research: new[] { "sturdy_boots", "tally_sticks" }));
            model.StartFrom(1);
            model.SelectTile(new GridCoordinate(3, 0));

            Assert.That(model.IsPercentUnlocked, Is.True);
            model.SetPreset("half");
            Assert.That(model.CarryQuantity, Is.EqualTo(1), "half of 3 rounded down is 1");

            model.CycleItem();
            Assert.That(model.Item, Is.EqualTo(new ItemId("planks")));
            Assert.That(model.CarryQuantity, Is.EqualTo(2), "half of 4 is 2");

            for (int percent = 100; percent >= 10; percent -= 10)
            {
                model.CyclePercent();
                Assert.That(model.Amount, Is.EqualTo(Amount.Percent(percent)));
                Assert.That(model.CarryQuantity, Is.EqualTo(Math.Max(1, 4 * percent / 100)));
            }

            model.CyclePercent();
            Assert.That(model.Amount, Is.EqualTo(Amount.Percent(100)));
        }

        /// <summary>Disable reasons follow the server's order: connection availability, target acceptance, free workers, nothing to carry.</summary>
        [Test]
        public void DisableReasons_FollowServerOrder()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(TestCity(sawmillLogs: 0, sawmillPlanks: 4, freeWorkers: 0));
            model.StartFrom(1);

            // Target is the cottage at (0, 2), which neither needs nor stores planks.
            model.SelectTile(new GridCoordinate(0, 2));
            Assert.That(model.CanConfirm, Is.False);
            Assert.That(model.HintText, Is.EqualTo(TripFlowModel.TargetDoesNotAcceptReason));

            // Offline overrides city reasons.
            model.SetCommandAvailability(CommandAvailability.For(ConnectionState.Offline));
            Assert.That(model.HintText, Is.EqualTo(CommandAvailability.OfflineReason));
            model.SetCommandAvailability(CommandAvailability.Allowed);

            // Target is the warehouse at (3, 0), which stores planks, but freeWorkers is 0.
            model.SelectTile(new GridCoordinate(3, 0));
            Assert.That(model.CanConfirm, Is.False);
            Assert.That(model.HintText, Is.EqualTo(TripFlowModel.NoFreeWorkersReason));

            // With a free worker, switch to logs (0 stock -> Nothing to carry).
            model.Update(TestCity(sawmillLogs: 0, sawmillPlanks: 4, freeWorkers: 2));
            model.SetItem(new ItemId("logs"));
            Assert.That(model.CanConfirm, Is.False);
            Assert.That(model.HintText, Is.EqualTo(TripFlowModel.NothingToCarryReason));
        }

        /// <summary>
        /// With a built courier station the free courier carries the delivery (CR-0008 D14): its station level's carry limit (10) a load, so 12 logs
        /// are 2 loads of 10, and the bar names the courier.
        /// </summary>
        [Test]
        public void CourierStation_TheFreeCourierCarriesItInLoads()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(StationCity(withRoute: false));
            model.StartFrom(1);

            model.SelectTile(new GridCoordinate(3, 0));

            Assert.That((model.CarryQuantity, model.LoadLimit, model.LoadCount), Is.EqualTo((12L, 10L, 2L)));
            Assert.That(model.CarrierText, Is.EqualTo("Courier 1 of Courier Station"));
            Assert.That(model.DetailText, Does.StartWith("2 loads of 10 · Courier 1 of Courier Station · walk "));
            Assert.That(model.CanConfirm, Is.True);
            Assert.That(model.NeedsReenergize, Is.False);
        }

        /// <summary>
        /// The courier the engine picks rests (no stamina): the bar says so, Send stays pressable, and pressing it sends nothing but asks for
        /// re-energize (M0-C-5, the owner's playtest: a send to a resting courier said "Sent" and nothing moved).
        /// </summary>
        [Test]
        public void CourierStation_ThePickedCourierRests_AsksToReenergizeInsteadOfSending()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(StationCity(withRoute: false, resting: true));
            model.StartFrom(1);
            model.SelectTile(new GridCoordinate(3, 0));

            Assert.That(model.CarrierText, Is.EqualTo("Courier 1 of Courier Station (resting)"));
            Assert.That(model.NeedsReenergize, Is.True);
            Assert.That(model.CanConfirm, Is.True, model.HintText);
            Assert.That(model.TryConfirm(out CommandIntent? intent), Is.False);
            Assert.That(intent, Is.Null);
            Assert.That(model.Phase, Is.EqualTo(TripPhase.Confirming));
        }

        /// <summary>With a built courier station whose only courier has a route, no courier is free, and workers don't take over (CR-0008 D14).</summary>
        [Test]
        public void CourierStation_EveryCourierOnARoute_SaysNoFreeCourier()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(StationCity(withRoute: true));
            model.StartFrom(1);

            model.SelectTile(new GridCoordinate(3, 0));

            Assert.That(model.CanConfirm, Is.False);
            Assert.That(model.HintText, Is.EqualTo(TripFlowModel.NoFreeCourierReason));
        }

        /// <summary>
        /// The test city with a built courier station at (5, 5) that has one courier at the station (slot 1), with a route warehouse → cottage
        /// when <paramref name="withRoute"/> is set; the courier rests with no stamina when <paramref name="resting"/> is set.
        /// </summary>
        private static CityState StationCity(bool withRoute, bool resting = false)
        {
            CityState plain = TestCity(sawmillLogs: 12, sawmillPlanks: 0);
            var buildings = new List<Building>(plain.Buildings)
            {
                new Building(4, new BuildingTypeId("courier_station"), 5, 5, 1, 1, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            };
            var all = Amount.Preset(new AmountPresetId("all"));
            Route[] routes = withRoute
                ? new[]
                {
                    new Route(4, 1, new[]
                    {
                        new RouteStop(2, new[] { new RouteAction(RouteActionKind.Take, new ItemId("logs"), all) }),
                        new RouteStop(3, new[] { new RouteAction(RouteActionKind.Put, new ItemId("logs"), all) }),
                    }),
                }
                : Array.Empty<Route>();
            return new CityState(
                plain.Clock, 1, 10, 500, buildings, new List<ResearchId>(), null,
                couriers: new[] { resting ? new Courier(4, 1, CourierState.Resting, 0, null, null, 0) : new Courier(4, 1, CourierState.AtStation, 0, null, null, 14400) },
                routes: routes);
        }

        /// <summary>TryConfirm produces a StartTrip intent and enters Sending; FinishCommand closes on success and returns to Confirming on failure.</summary>
        [Test]
        public void TryConfirm_AndFinishCommand_FollowTheLifecycle()
        {
            var model = new TripFlowModel(_content, _grid);
            model.Update(TestCity(sawmillLogs: 4, sawmillPlanks: 0));
            model.StartFrom(1);
            model.SelectTile(new GridCoordinate(3, 0));

            Assert.That(model.TryConfirm(out CommandIntent? intent), Is.True);
            Assert.That(model.Phase, Is.EqualTo(TripPhase.Sending));
            Assert.That(intent, Is.EqualTo(CommandIntent.StartTrip(1, 2, "logs", "all")));

            model.FinishCommand(false);
            Assert.That(model.Phase, Is.EqualTo(TripPhase.Confirming));

            Assert.That(model.TryConfirm(out _), Is.True);
            model.FinishCommand(true);
            Assert.That(model.Phase, Is.EqualTo(TripPhase.Idle));
            Assert.That(model.Path, Is.Empty);
        }

        /// <summary>The TripBar layout has every element the component looks up and its root ignores pointers.</summary>
        [Test]
        public void Layout_HasEveryElementAndRootIgnoresPointer()
        {
            var asset = Resources.Load<VisualTreeAsset>("UI/TripBar");
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/UI/TripBar.uxml is missing");
            VisualElement root = asset.Instantiate();

            Assert.That(root.Q<VisualElement>(TripBar.RootName).pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(root.Q<VisualElement>(TripBar.BarName).ClassListContains(UiKit.Hidden), Is.True);
            foreach (string label in new[] { TripBar.PromptName, TripBar.DetailName, TripBar.HintName })
            {
                Assert.That(root.Q<Label>(label), Is.Not.Null, label);
            }

            foreach (string button in new[]
            {
                TripBar.ItemButtonName, TripBar.AllButtonName, TripBar.HalfButtonName, TripBar.QuarterButtonName,
                TripBar.PercentButtonName, TripBar.ConfirmButtonName, TripBar.CancelButtonName,
            })
            {
                Assert.That(root.Q<Button>(button), Is.Not.Null, button);
            }
        }
    }
}
