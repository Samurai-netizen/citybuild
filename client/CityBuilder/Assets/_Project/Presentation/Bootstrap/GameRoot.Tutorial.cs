#nullable enable

using System.Linq;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Inspector;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Town;
using CityBuilder.Client.Presentation.Trips;
using CityBuilder.Client.Presentation.Tutorial;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using UnityEngine;
using UnityEngine.UIElements;
using Terrain = CityBuilder.Simulation.Content.Terrain;


namespace CityBuilder.Client.Presentation.Bootstrap
{
    /// <summary>Connects guide actions to the real screens and map, without performing actions on the player's behalf.</summary>
    public sealed partial class GameRoot
    {
        /// <summary>The accepted city snapshot used to decide tutorial progress.</summary>
        private CitySnapshot? _tutorialSnapshot;

        /// <summary>The cached read-only city copy paired with the current tutorial model.</summary>
        private CityState? _tutorialCity;

        /// <summary>The workshop in which a tutorial delivery recently supplied production.</summary>
        private int? _tutorialDeliveryArrival;

        /// <summary>Uses the authoritative city for progress while presentation can follow the live camera and controls.</summary>
        private void UpdateTutorialSnapshot()
        {
            CitySnapshot? snapshot = _cityStore?.Snapshot;
            if (snapshot != _tutorialSnapshot)
            {
                CityState? next = snapshot?.CopyCity();
                if (_tutorialCity != null && next != null)
                {
                    ObserveTutorialDelivery(_tutorialCity, next);
                }

                _tutorialSnapshot = snapshot;
                _tutorialCity = next;
            }
        }

        /// <summary>Recognizes an arrived load even when the server has already removed a completed one-load trip.</summary>
        private void ObserveTutorialDelivery(CityState previous, CityState next)
        {
            foreach (Trip trip in previous.Trips)
            {
                if (trip.Leg == TripLeg.ToTarget && trip.ArrivesAt <= next.Clock
                    && previous.TryGetBuilding(trip.TargetId, out Building? before)
                    && next.TryGetBuilding(trip.TargetId, out Building? after)
                    && (after.GetStock(trip.Item) > before.GetStock(trip.Item)
                        || (before.Phase != BuildingPhase.Producing && after.Phase == BuildingPhase.Producing)))
                {
                    _tutorialDeliveryArrival = after.Id;
                    return;
                }
            }
        }

        /// <summary>Updates the live cue after sheets and their dock controls have settled for this frame.</summary>
        private void PresentTutorial(bool sheetOpen)
        {
            TutorialOverlay? overlay = _tutorialOverlay;
            if (overlay == null || !overlay.Model.IsActive || _tutorialCity == null || _content == null)
            {
                return;
            }

            // The first-run and system modals have their own primary actions.
            if (_isPaused || _monitor?.State != ConnectionState.Connected || _welcomePanel?.IsOpen == true
                || (_firstRunFlow != null && _firstRunFlow.Stage != FirstRunStage.Inactive)
                || _firstRunOverlay?.HasNotificationPrompt == true)
            {
                overlay.Hide();
                return;
            }

            if (_townDialog?.IsOpen == true && overlay.Model.Step != TutorialStepId.NameTown)
            {
                overlay.Hide();
                return;
            }

            switch (overlay.Model.Step)
            {
                case TutorialStepId.NameTown:
                    GuideTownName(sheetOpen);
                    break;
                case TutorialStepId.ClaimReward:
                    GuideClaim(sheetOpen);
                    break;
                case TutorialStepId.BuildCottage:
                case TutorialStepId.BuildWoodcutter:
                case TutorialStepId.BuildScriptorium:
                    BuildingTypeId? construction = TutorialActions.ConstructionType(_content, new GoalId(overlay.Model.GoalId));
                    if (construction.HasValue)
                    {
                        GuideConstruction(construction.Value.Value, sheetOpen);
                    }
                    else
                    {
                        overlay.Hide();
                    }

                    break;
                case TutorialStepId.ResearchTradeCharter:
                    GuideTradeCharter(sheetOpen);
                    break;
                case TutorialStepId.ProduceLogs:
                    GuideProduction("woodcutter", sheetOpen);
                    break;
                case TutorialStepId.ProducePlanks:
                    GuideProduction("sawmill", sheetOpen);
                    break;
                case TutorialStepId.ProduceFirstCoins:
                    GuideProduction("trading_post", sheetOpen);
                    break;
            }
        }

        /// <summary>Names the town through the existing build menu's Rename dialog after the premise is dismissed.</summary>
        private void GuideTownName(bool sheetOpen)
        {
            if (_townDialog?.IsOpen == true)
            {
                VisualElement? field = _townDialog.Root?.Q(TownDialog.FieldName);
                VisualElement? save = _townDialog.Root?.Q(TownDialog.ConfirmName);
                if (TutorialOverlay.ControlBounds(field) == null)
                {
                    _tutorialOverlay!.Hide();
                    return;
                }

                bool ready = TutorialOverlay.ControlBounds(save).HasValue;
                Point(ready ? "tutorial.action.name_save" : "tutorial.action.name_enter", ready ? save : field, compact: true);
                return;
            }

            if (_buildMenu?.IsOpen == true)
            {
                Point("tutorial.action.rename", _buildMenu.Root?.Q(BuildMenu.RenameName), compact: true);
                return;
            }

            Point(sheetOpen ? "tutorial.action.close_sheet" : "tutorial.action.rename_menu",
                sheetOpen ? null : _buildMenu?.Root?.Q(BuildMenu.ToggleName), compact: sheetOpen);
        }

        /// <summary>Targets the precise reward waiting in the current snapshot.</summary>
        private void GuideClaim(bool sheetOpen)
        {
            if (_chronicleScreen?.IsOpen == true)
            {
                VisualElement? claim = _chronicleScreen.ClaimButton(_tutorialOverlay!.Model.GoalId);
                string goalId = _tutorialOverlay.Model.GoalId;
                if (_content!.TryGetGoal(new GoalId(goalId), out GoalDefinition? goal))
                {
                    _tutorialOverlay.Present("tutorial.action.claim", claim, compact: true, hintArgument: GoalText.Of(_content, goal));
                }
                else
                {
                    Point("tutorial.action.claim_generic", claim, compact: true);
                }
                return;
            }

            Point(sheetOpen ? "tutorial.action.close_sheet" : "tutorial.action.chronicle",
                sheetOpen ? null : _chronicleScreen?.Root?.Q(ChronicleScreen.TrackerName), compact: sheetOpen);
        }

        /// <summary>Guides to the requested building, or shows a wait when its construction has been accepted.</summary>
        private void GuideConstruction(string type, bool sheetOpen)
        {
            if (GuideBuilding(type) != null)
            {
                Point("tutorial.action.construction", pose: "calm", compact: sheetOpen);
                return;
            }

            PlacementFlowModel? placement = _placement?.Model;
            if (placement?.TypeId?.Value == type && !placement.MovingBuildingId.HasValue)
            {
                string hint = TutorialActions.PlacementHint(placement.Phase, placement.CanConfirm);
                if (placement.Phase == PlacementPhase.Sending || placement.CanConfirm)
                {
                    Point(hint, _placementBar?.Root?.Q(PlacementBar.PlaceName), compact: true,
                        pose: placement.CanConfirm ? "directing" : "calm");
                    return;
                }

                if (!sheetOpen)
                {
                    _tutorialOverlay!.Present(hint, mapPoint: SuggestedSite(placement, type == "woodcutter"), compact: true);
                    return;
                }
            }

            if (_buildMenu?.IsOpen == true)
            {
                VisualElement? button = _buildMenu.PlaceButton(type);
                PointAtRecord(_buildMenu.Root, type, button, "tutorial.action.build_pick", "tutorial.action.build_place");
                return;
            }

            Point(sheetOpen ? "tutorial.action.close_sheet" : "tutorial.action.build_open",
                sheetOpen ? null : _buildMenu?.Root?.Q(BuildMenu.ToggleName), compact: sheetOpen);
        }

        /// <summary>Takes the player to a record through its ledger row before highlighting its action button.</summary>
        private void PointAtRecord(VisualElement? root, string id, VisualElement? action, string pickHint, string useHint)
        {
            VisualElement? row = root?.Q("entry-" + id);
            bool selected = row?.ClassListContains("ledger-current") == true;
            Point(selected ? useHint : pickHint, selected ? action : row, compact: true);
        }

        /// <summary>Helps staff the Scriptorium, start the Trade Charter or recover paused research.</summary>
        private void GuideTradeCharter(bool sheetOpen)
        {
            ActiveResearch? research = _tutorialCity!.ActiveResearch;
            bool charterStarted = research?.Id.Value == "trade_charter";
            if (charterStarted && research?.IsPaused == false)
            {
                Point("tutorial.action.research_wait", pose: "calm", compact: sheetOpen);
                return;
            }

            Building? scriptorium = GuideBuilding("scriptorium");
            if (scriptorium == null || !scriptorium.IsBuilt)
            {
                GuideConstruction("scriptorium", sheetOpen);
                return;
            }

            if (scriptorium.AssignedWorkers == 0 || (charterStarted && research?.IsPaused == true))
            {
                GuideStaff(scriptorium, sheetOpen);
                return;
            }

            if (_researchScreen?.IsOpen == true)
            {
                PointAtRecord(_researchScreen.Root, "trade_charter", _researchScreen.FinanceButton("trade_charter"),
                    "tutorial.action.research_pick", "tutorial.action.research_start");
                return;
            }

            Point(sheetOpen ? "tutorial.action.close_sheet" : "tutorial.action.research_open",
                sheetOpen ? null : _hud?.Root?.Q("hud-open-research"), compact: sheetOpen);
        }

        /// <summary>Distinguishes construction, staffing, a fixable stall, supplies in transit and active production.</summary>
        private void GuideProduction(string type, bool sheetOpen)
        {
            Building? shop = GuideBuilding(type);
            if (shop == null || !shop.IsBuilt)
            {
                GuideConstruction(type, sheetOpen);
                return;
            }

            if (shop.AssignedWorkers == 0)
            {
                GuideStaff(shop, sheetOpen);
                return;
            }

            StallReason? stall = StallReason.Of(_tutorialCity!, _content!, shop);
            switch (stall?.Kind)
            {
                case StallKind.MissingInput:
                    GuideDelivery(shop, stall.Item, sheetOpen);
                    return;
                case StallKind.Stockpiling:
                    PointAtBuilding(shop, "tutorial.action.sell", _inspector?.SellImmediatelyButton, sheetOpen, AdvisorId.Merchant);
                    return;
                case StallKind.Paused:
                case StallKind.StorageFull:
                    PointAtBuilding(shop, "tutorial.action.stall", _inspector?.Root?.Q(BuildingInspector.StallFixName), sheetOpen);
                    return;
            }

            if (_tutorialDeliveryArrival == shop.Id && shop.Phase == BuildingPhase.Producing)
            {
                Point("tutorial.action.production_wait", compact: sheetOpen, speaker: AdvisorId.Courier, pose: "glad",
                    line: Loc.Get("tutorial.dialogue.delivery_arrived"));
                return;
            }

            Point("tutorial.action.production_wait", pose: "calm", compact: sheetOpen);
        }

        /// <summary>Points at the worker control or the existing remedy if all residents are busy.</summary>
        private void GuideStaff(Building building, bool sheetOpen)
        {
            bool free = CityQueries.FreeWorkers(_tutorialCity!, _content!) > 0;
            VisualElement? control = _inspector?.Root?.Q(free ? BuildingInspector.PlusName : BuildingInspector.StallFixName);
            PointAtBuilding(building, free ? "tutorial.action.staff" : "tutorial.action.staff_unavailable", control, sheetOpen,
                line: building.TypeId.Value == "scriptorium" ? "tutorial.step.staff_scriptorium" : null);
        }

        /// <summary>Shows how to pick a supplier, choose the workshop, and finish the normal Send flow.</summary>
        private void GuideDelivery(Building workshop, ItemId item, bool sheetOpen)
        {
            Building? source = null;
            foreach (Trip trip in _tutorialCity!.Trips)
            {
                if (TutorialActions.DeliversTo(trip, workshop.Id, item))
                {
                    Point("tutorial.action.delivery_wait", pose: "calm", compact: sheetOpen, speaker: AdvisorId.Courier,
                        line: Loc.Get("tutorial.dialogue.delivery_underway"));
                    return;
                }
            }

            foreach (Building building in _tutorialCity.Buildings)
            {
                if (building.Id != workshop.Id && building.IsBuilt && building.GetStock(item) > 0)
                {
                    if (source == null || _inspector?.Model?.BuildingId == building.Id)
                    {
                        source = building;
                    }
                }
            }

            if (source == null)
            {
                Point("tutorial.action.delivery_stock", pose: "calm", speaker: AdvisorId.Courier, compact: sheetOpen);
                return;
            }

            if (_trips != null && _trips.Phase != TripPhase.Idle)
            {
                GuideDeliveryControls(workshop, item);
                return;
            }

            PointAtBuilding(source, "tutorial.action.delivery_open", _inspector?.Root?.Q(BuildingInspector.SendTripName),
                sheetOpen, AdvisorId.Courier, "tutorial.dialogue.delivery_source");
        }

        /// <summary>Points to the next valid control of the current delivery form.</summary>
        private void GuideDeliveryControls(Building workshop, ItemId item)
        {
            TripFlowModel trip = _trips!;
            if (trip.Phase == TripPhase.Sending)
            {
                Point("tutorial.action.sending", compact: true, speaker: AdvisorId.Courier, pose: "calm");
                return;
            }

            if (!trip.AvailableItems.Contains(item))
            {
                Point("tutorial.action.delivery_restart", _tripBar?.Root?.Q(TripBar.CancelButtonName),
                    compact: true, speaker: AdvisorId.Courier);
                return;
            }

            if (trip.TargetId != workshop.Id)
            {
                _tutorialOverlay!.Present("tutorial.action.delivery_target", mapPoint: PointOnMap(workshop.X, workshop.Y),
                    speaker: AdvisorId.Courier, compact: true, line: Loc.Get("tutorial.dialogue.delivery_source"),
                    hintArgument: Loc.BuildingName(_content!, workshop.TypeId));
                return;
            }

            bool wrongItem = trip.Item != item;
            Point(wrongItem ? "tutorial.action.delivery_item" : "tutorial.action.delivery_send",
                _tripBar?.Root?.Q(wrongItem ? TripBar.ItemButtonName : TripBar.ConfirmButtonName),
                compact: true, speaker: AdvisorId.Courier, line: Loc.Get("tutorial.dialogue.delivery_source"));
        }

        /// <summary>Prefers an operating workshop and then a finished one if the player built several.</summary>
        private Building? GuideBuilding(string type)
        {
            Building? best = null;
            foreach (Building candidate in _tutorialCity!.Buildings)
            {
                if (candidate.TypeId.Value != type)
                {
                    continue;
                }

                if (candidate.Phase == BuildingPhase.Producing)
                {
                    return candidate;
                }

                if (best == null || (!best.IsBuilt && candidate.IsBuilt)
                    || (best.AssignedWorkers == 0 && candidate.AssignedWorkers > 0))
                {
                    best = candidate;
                }
            }

            return best;
        }

        /// <summary>Uses the building's real inspector control when selected, and its map tile before selection.</summary>
        private void PointAtBuilding(Building building, string hint, VisualElement? control, bool sheetOpen,
            AdvisorId? speaker = null, string? line = null)
        {
            if (_inspector?.IsShown == true && _inspector.Model?.BuildingId == building.Id)
            {
                Point(hint, control, compact: true, speaker: speaker, line: line == null ? null : Loc.Get(line));
                return;
            }

            if (sheetOpen)
            {
                Point("tutorial.action.close_sheet", compact: true, speaker: speaker);
                return;
            }

            _tutorialOverlay!.Present("tutorial.action.building", mapPoint: PointOnMap(building.X, building.Y), speaker: speaker,
                line: line == null ? null : Loc.Get(line), hintArgument: Loc.BuildingName(_content!, building.TypeId));
        }

        /// <summary>Finds a free visible tile near the camera center and prefers forest adjacency for the Woodcutter.</summary>
        private Vector2? SuggestedSite(PlacementFlowModel placement, bool nearForest)
        {
            CityGrid? grid = _world?.Grid;
            if (grid == null || _world?.Rig == null)
            {
                return null;
            }

            Vector2 focus = _world.Rig.Model.Focus;
            GridCoordinate origin = new GridCoordinate(Mathf.FloorToInt(focus.x), Mathf.FloorToInt(focus.y));
            Vector2? best = null;
            int closest = int.MaxValue;
            for (int dy = -4; dy <= 4; dy++)
            {
                for (int dx = -4; dx <= 4; dx++)
                {
                    int distance = dx * dx + dy * dy;
                    var tile = new GridCoordinate(origin.X + dx, origin.Y + dy);
                    if (distance >= closest || !grid.Contains(tile) || placement.HintAt(tile) != TileHint.Free
                        || (nearForest && !TouchesForest(grid, tile)))
                    {
                        continue;
                    }

                    Vector2? point = PointOnMap(tile.X, tile.Y);
                    if (point.HasValue)
                    {
                        best = point;
                        closest = distance;
                    }
                }
            }

            return best;
        }

        /// <summary>Looks for a cardinal forest neighbor without reading past the map.</summary>
        private bool TouchesForest(CityGrid grid, GridCoordinate tile) =>
            (tile.X > 0 && _content!.TerrainAt(tile.X - 1, tile.Y) == Terrain.Forest)
            || (tile.Y > 0 && _content!.TerrainAt(tile.X, tile.Y - 1) == Terrain.Forest)
            || (tile.X + 1 < grid.Width && _content!.TerrainAt(tile.X + 1, tile.Y) == Terrain.Forest)
            || (tile.Y + 1 < grid.Height && _content!.TerrainAt(tile.X, tile.Y + 1) == Terrain.Forest);

        /// <summary>Projects a tile into the safe, currently visible part of the actual town.</summary>
        private Vector2? PointOnMap(int x, int y)
        {
            if (_world?.Grid == null || _world.Camera == null)
            {
                return null;
            }

            Vector3 point = _world.Camera.WorldToScreenPoint(_world.Grid.ToWorldCenter(new GridCoordinate(x, y)));
            Vector2 pixel = new Vector2(point.x, point.y);
            return point.z > 0f && Screen.safeArea.Contains(pixel) && !(_hud?.IsOverUi(pixel) == true)
                && !(_placementBar?.IsOverUi(pixel) == true) && !(_tripBar?.IsOverUi(pixel) == true) ? pixel : null;
        }

        /// <summary>Publishes the cue for an existing screen control.</summary>
        private void Point(string hint, VisualElement? control = null, bool compact = false,
            AdvisorId? speaker = null, string? pose = null, string? line = null) =>
            _tutorialOverlay!.Present(hint, control, speaker: speaker, pose: pose, compact: compact, line: line);
    }
}
