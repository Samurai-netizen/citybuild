#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Display;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Inspector
{
    /// <summary>
    /// What the building inspector (M0-51) says about one building, as plain text and flags: name and level, the status in words and the time to
    /// the next event, the recipe with its rates at the current staffing, the worker stepper with the rate at the pending value, and the upgrade
    /// section with its cost, time, gain and the reason it is disabled. Everything comes from the content, the displayed city and the commands
    /// still on their way (<see cref="InspectorPending"/>, read from the sender's pending list): the pending worker target is the stepper's value, so the model keeps no state of
    /// its own. The rates are the engine's <see cref="ProductionDisplay.PerHour"/> and the status the engine's <see cref="StallReason"/>, so
    /// the screen equals the build card and the simulator. The disabled states are hints only (<c>09</c> UX rules): they follow the server's own
    /// checks in the server's order, but the server decides every command again. It is immutable and two models that say the same compare
    /// equal, so the screen redraws only when something differs. No Unity objects: EditMode tests check every sentence.
    /// </summary>
    public sealed class BuildingInspectorModel : IEquatable<BuildingInspectorModel>
    {
        /// <summary>Creates an empty model; <see cref="Create"/> fills it.</summary>
        private BuildingInspectorModel()
        {
        }

        /// <summary>The building's id in the city: what a stepper or upgrade command names.</summary>
        public int BuildingId { get; private set; }

        /// <summary>The building's type: the screen finds the picture of the type by it.</summary>
        public BuildingTypeId TypeId { get; private set; }

        /// <summary>The type's name from the content, such as <c>Sawmill</c>.</summary>
        public string Name { get; private set; } = string.Empty;

        /// <summary>The level, such as <c>Level 1 of 2</c>.</summary>
        public string LevelText { get; private set; } = string.Empty;

        /// <summary>What the building is doing or waiting for, such as <c>Producing</c> or <c>Waiting for Logs</c>.</summary>
        public string StatusText { get; private set; } = string.Empty;

        /// <summary>Why the building is stalled and a one-tap fix button, or null when not stalled (M1-10 part B).</summary>
        public StallExplainerModel? StallExplainer { get; private set; }

        /// <summary>The time to the next event, such as <c>Next batch in 12s</c>; empty when nothing is scheduled (idle, or a frozen cycle).</summary>
        public string TimeText { get; private set; } = string.Empty;

        /// <summary>How far the job <see cref="TimeText"/> counts down to has come, 0 to 1000 (permille); null when there is no time to show.</summary>
        public int? ProgressPermille { get; private set; }

        /// <summary>What the building makes, such as <c>2 Logs → 1 Planks</c>, or what a house provides; empty for a type with neither.</summary>
        public string RecipeText { get; private set; } = string.Empty;

        /// <summary>The per-hour rates at the current staffing, such as <c>Uses 120 Logs/h · Makes 60 Planks/h</c>; empty for a house or while it is built.</summary>
        public string RatesText { get; private set; } = string.Empty;

        /// <summary>Each item the building's store holds as <c>amount / limit</c> (such as <c>Logs: 10 / 40, Planks: 10 / 20</c>); empty when it has no store (CR-0008).</summary>
        public string StoreText { get; private set; } = string.Empty;

        /// <summary>What a construction site, a waiting upgrade or the science building with a waiting research still needs (such as <c>Still needs: 10 Logs</c>); empty otherwise (CR-0008).</summary>
        public string NeedsText { get; private set; } = string.Empty;

        /// <summary>Whether the building can contribute its stock to a waiting upgrade.</summary>
        public bool HasLocalUpgradeStock { get; private set; }

        /// <summary>Whether the local stock action is available to send.</summary>
        public bool CanSupplyUpgradeFromLocalStock { get; private set; }

        /// <summary>Running manual trips leaving from or arriving at this building with their countdowns; empty when none is running (CR-0008).</summary>
        public string TripsText { get; private set; } = string.Empty;

        /// <summary>Whether the Send trip button is shown: the building is built and its store holds at least one good (CR-0008).</summary>
        public bool HasSendTrip { get; private set; }

        /// <summary>Whether the Order board button is shown: a finished building of the content's order building type (M1-05). It sends nothing, so it works offline.</summary>
        public bool HasOrderBoard { get; private set; }

        /// <summary>One line per courier of a courier station: slot, state, stamina and route summary (CR-0008); empty for other buildings.</summary>
        public string CouriersText { get; private set; } = string.Empty;

        /// <summary>Whether the Edit routes button shows: a built courier station with at least one courier (CR-0008).</summary>
        public bool HasRouteEditor { get; private set; }

        /// <summary>Whether the Edit routes button works: it shows and the city has built the route building (CR-0008 D15).</summary>
        public bool CanEditRoutes { get; private set; }

        /// <summary>Why Edit routes is off, such as <c>Repeating routes need a Scriptorium</c>; empty when it works or doesn't show.</summary>
        public string RoutesNote { get; private set; } = string.Empty;

        /// <summary>Formats the summed load of each item, even if it came from multiple buildings.</summary>
        private static string CargoText(GameContent content, Courier courier)
        {
            var goods = new List<string>();
            foreach (ItemDefinition item in content.Items)
            {
                long quantity = courier.CarriedOf(item.Id);
                if (quantity > 0)
                {
                    goods.Add(Number(quantity) + " " + ItemText.ItemName(content, item.Id));
                }
            }

            return goods.Count == 0 ? Loc.Get("inspector.cargo_empty")
                : Loc.Format("inspector.cargo", string.Join(", ", goods));
        }

        /// <summary>
        /// The work of each courier of a courier station that has some, by slot: its delivery lines with their Cancel buttons, or its route, and
        /// Cancel all (CR-0008 amendment 1); empty for other buildings and for couriers without work.
        /// </summary>
        public IReadOnlyList<CourierQueueModel> Queues { get; private set; } = Array.Empty<CourierQueueModel>();

        /// <summary>Whether the Re-energize couriers button shows: a built courier station with a courier that rests or has less stamina than its level gives (CR-0008-T2 part E).</summary>
        public bool HasReenergize { get; private set; }

        /// <summary>Whether the Send trip button works: <see cref="HasSendTrip"/> and commands are allowed (CR-0008).</summary>
        public bool CanSendTrip { get; private set; }

        /// <summary>
        /// Whether the worker stepper is shown: a producer or a courier station (its workers are its couriers) that is built. A house, a
        /// scriptorium or a warehouse has no workers to set and a site cannot take any yet: their menus show no worker box (CR-0008-T3).
        /// </summary>
        public bool HasStepper { get; private set; }

        /// <summary>The stepper's value, such as <c>3 / 3</c>: the pending target (or the assigned workers) over the level's most workers.</summary>
        public string WorkersText { get; private set; } = string.Empty;

        /// <summary>The worker count the stepper shows: the target of the command on its way, or the assigned workers.</summary>
        public int WorkersTarget { get; private set; }

        /// <summary>Whether the − button works: the target is above 0.</summary>
        public bool MinusEnabled { get; private set; }

        /// <summary>Whether the + button works: the target is below the level's most workers and the city has a free worker for one more.</summary>
        public bool PlusEnabled { get; private set; }

        /// <summary>The rates at the pending value, such as <c>With 2 workers: Uses 80 Logs/h · Makes 40 Planks/h</c>; empty when no change is pending.</summary>
        public string PreviewText { get; private set; } = string.Empty;

        /// <summary>The note under the stepper: <c>Updating workers…</c> while a target is on its way, else why + is off; empty otherwise.</summary>
        public string StepperNote { get; private set; } = string.Empty;

        /// <summary>Whether a worker target is on its way to the server.</summary>
        public bool IsWorkersPending { get; private set; }

        /// <summary>Whether the confirmed sale mode is Stockpile.</summary>
        public bool IsStockpiling { get; private set; }

        /// <summary>Whether the player can change the sale mode now.</summary>
        public bool CanSetSaleMode { get; private set; }

        /// <summary>The input stock and effective limit in Stockpile mode.</summary>
        public string SaleStockText { get; private set; } = string.Empty;

        /// <summary>Explains the sale mode or pending change.</summary>
        public string SaleHelp { get; private set; } = string.Empty;

        /// <summary>Whether the building has the Pause / Resume button: a built producer or courier station (CR-0008 D23).</summary>
        public bool HasPause { get; private set; }

        /// <summary>Whether the building is paused, or will be once the pause on its way arrives: the button then reads Resume.</summary>
        public bool IsPaused { get; private set; }

        /// <summary>The button's text: <c>Pause</c> or <c>Resume</c>.</summary>
        public string PauseText { get; private set; } = string.Empty;

        /// <summary>Whether the Pause / Resume button can be pressed: commands are allowed and none of its own is on its way.</summary>
        public bool CanPause { get; private set; }

        /// <summary>Whether Move is on (M1-06): the building is finished, not upgrading, and a command may be sent.</summary>
        public bool CanMove { get; private set; }

        /// <summary>Whether Demolish is on (M1-06): a command may be sent; the confirmation says when the server would refuse.</summary>
        public bool CanDemolish { get; private set; }

        /// <summary>
        /// What the pause does now (D23, D24): a paused station's wait, <c>Couriers home in 0:42</c> or <c>All couriers are home</c>; a paused
        /// producer still running its cycle, <c>Stops after this batch</c>; <c>Pausing…</c> or <c>Resuming…</c> while the command is on its way;
        /// otherwise empty.
        /// </summary>
        public string PauseNote { get; private set; } = string.Empty;

        /// <summary>The upgrade section's title, such as <c>Upgrade to level 2</c>, or <c>Highest level reached</c>.</summary>
        public string UpgradeTitle { get; private set; } = string.Empty;

        /// <summary>The upgrade's price, such as <c>Cost: 250 Coins, 30 Planks</c>; empty at the highest level.</summary>
        public string UpgradeCostText { get; private set; } = string.Empty;

        /// <summary>The upgrade's duration, such as <c>Takes 3m</c>; empty at the highest level.</summary>
        public string UpgradeTimeText { get; private set; } = string.Empty;

        /// <summary>What the upgrade gives, such as <c>Max workers 3 → 6</c>; empty at the highest level.</summary>
        public string UpgradeGainText { get; private set; } = string.Empty;

        /// <summary>Whether the upgrade button works.</summary>
        public bool CanUpgrade { get; private set; }

        /// <summary>Why the upgrade button is off, such as <c>Not enough Planks</c>; empty while <see cref="CanUpgrade"/> is true.</summary>
        public string UpgradeNote { get; private set; } = string.Empty;

        /// <summary>Whether an upgrade of this building is on its way to the server.</summary>
        public bool IsUpgradePending { get; private set; }

        /// <summary>
        /// Makes the inspector's words for <paramref name="building"/>. The displayed city's clock is the clock to show, as in
        /// <c>BuildingStatusModel</c>, and a command of the building in <paramref name="pending"/> is its pending state.
        /// </summary>
        /// <param name="content">The game content the names and numbers come from.</param>
        /// <param name="city">The displayed city.</param>
        /// <param name="building">A building of <paramref name="city"/>.</param>
        /// <param name="pending">What is on its way for this building (<see cref="InspectorPending.From"/>).</param>
        /// <param name="availability">Whether a command may be sent now (<see cref="CommandAvailability.For"/>): when it may not, − + and Upgrade are off and their notes give the reason (M0-55).</param>
        /// <returns>The model, or null when the content does not know the building's type or level (the screen then shows nothing, never an exception).</returns>
        /// <exception cref="ArgumentNullException">The content, the city or the building is null.</exception>
        public static BuildingInspectorModel? Create(
            GameContent content, CityState city, Building building, InspectorPending pending, CommandAvailability availability)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            if (!content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition) || building.Level > definition.MaxLevel)
            {
                return null;
            }

            BuildingLevelDefinition level = definition.GetLevel(building.Level);
            int? pendingTarget = pending.Workers;
            bool upgradePending = pending.Upgrade;
            bool hasGoods = HasStoredGoods(building);
            bool hasLocalUpgradeStock = CityQueries.CanSupplyUpgradeFromLocalStock(building);
            var model = new BuildingInspectorModel
            {
                BuildingId = building.Id,
                TypeId = building.TypeId,
                Name = Loc.BuildingName(content, building.TypeId),
                LevelText = Loc.Format("inspector.level_of", Number(building.Level), Number(CityQueries.MaxLevel(city, content, building.TypeId))),
                StatusText = StatusTextFor(content, city, building),
                StallExplainer = StallExplainerModel.Create(content, city, building),
                TimeText = TimeTextFor(city, building),
                RecipeText = RecipeTextFor(content, level),
                StoreText = StoreTextFor(content, city, building),
                NeedsText = NeedsTextFor(content, city, building, definition),
                HasLocalUpgradeStock = hasLocalUpgradeStock,
                CanSupplyUpgradeFromLocalStock = hasLocalUpgradeStock && availability.IsAllowed && !pending.LocalUpgradeStockPending,
                TripsText = TripsTextFor(content, city, building.Id),
                CouriersText = CouriersTextFor(content, city, building, level),
                HasRouteEditor = definition.Kind == BuildingKind.CourierStation && building.IsBuilt
                    && building.AssignedWorkers > 0,
                Queues = QueuesFor(content, city, building),
                HasReenergize = NeedsReenergize(content, city, building, level),
                HasSendTrip = hasGoods,
                HasOrderBoard = content.Orders != null && building.TypeId == content.Orders.Building && building.IsBuilt,
                CanSendTrip = hasGoods && availability.IsAllowed,
                IsWorkersPending = pendingTarget.HasValue,
                IsUpgradePending = upgradePending,
                CanMove = building.IsBuilt && building.Phase != BuildingPhase.Upgrading && availability.IsAllowed,
                CanDemolish = availability.IsAllowed,
            };
            bool routesUnlocked = CityQueries.AreRoutesUnlocked(city, content);
            model.CanEditRoutes = model.HasRouteEditor && routesUnlocked;
            model.RoutesNote = model.HasRouteEditor && !routesUnlocked ? RoutesLockedNote(content) : string.Empty;
            model.ProgressPermille = model.TimeText.Length > 0 ? ProgressDisplay.ProgressPermille(building, city.Clock) : (int?)null;
            model.FillSaleMode(content, city, building, level.Recipe, pending.SaleModePending, availability);
            model.FillPause(content, city, building, definition, pending.Pause, availability);
            model.FillStepper(content, city, building, level, pendingTarget, availability);
            model.FillUpgrade(content, city, building, definition, upgradePending, availability);
            return model;
        }

        /// <summary>True when every text and flag is the same: the screen has nothing to redraw.</summary>
        public bool Equals(BuildingInspectorModel? other)
        {
            return other != null
                && BuildingId == other.BuildingId
                && TypeId.Equals(other.TypeId)
                && Name == other.Name
                && LevelText == other.LevelText
                && StatusText == other.StatusText
                && TimeText == other.TimeText
                && ProgressPermille == other.ProgressPermille
                && RecipeText == other.RecipeText
                && RatesText == other.RatesText
                && StoreText == other.StoreText
                && NeedsText == other.NeedsText
                && HasLocalUpgradeStock == other.HasLocalUpgradeStock
                && CanSupplyUpgradeFromLocalStock == other.CanSupplyUpgradeFromLocalStock
                && TripsText == other.TripsText
                && CouriersText == other.CouriersText
                && HasRouteEditor == other.HasRouteEditor
                && CanEditRoutes == other.CanEditRoutes
                && RoutesNote == other.RoutesNote
                && SameQueues(Queues, other.Queues)
                && HasReenergize == other.HasReenergize
                && HasSendTrip == other.HasSendTrip
                && HasOrderBoard == other.HasOrderBoard
                && IsStockpiling == other.IsStockpiling
                && CanSetSaleMode == other.CanSetSaleMode
                && SaleStockText == other.SaleStockText
                && SaleHelp == other.SaleHelp
                && CanSendTrip == other.CanSendTrip
                && HasStepper == other.HasStepper
                && WorkersText == other.WorkersText
                && WorkersTarget == other.WorkersTarget
                && MinusEnabled == other.MinusEnabled
                && PlusEnabled == other.PlusEnabled
                && PreviewText == other.PreviewText
                && StepperNote == other.StepperNote
                && IsWorkersPending == other.IsWorkersPending
                && UpgradeTitle == other.UpgradeTitle
                && UpgradeCostText == other.UpgradeCostText
                && UpgradeTimeText == other.UpgradeTimeText
                && UpgradeGainText == other.UpgradeGainText
                && CanUpgrade == other.CanUpgrade
                && UpgradeNote == other.UpgradeNote
                && IsUpgradePending == other.IsUpgradePending
                && HasPause == other.HasPause
                && IsPaused == other.IsPaused
                && PauseText == other.PauseText
                && CanPause == other.CanPause
                && PauseNote == other.PauseNote
                && CanMove == other.CanMove
                && CanDemolish == other.CanDemolish;
        }

        /// <summary>See <see cref="Equals(BuildingInspectorModel?)"/>.</summary>
        public override bool Equals(object? obj) => Equals(obj as BuildingInspectorModel);

        /// <summary>A hash of the building and the texts that change most, which goes with <see cref="Equals(BuildingInspectorModel?)"/>.</summary>
        public override int GetHashCode() => HashCode.Combine(BuildingId, StatusText, TimeText, WorkersText, UpgradeNote);

        /// <summary>Shows the saved sale mode and its effective input capacity while an update waits for the server.</summary>
        private void FillSaleMode(
            GameContent content, CityState city, Building building, RecipeDefinition? recipe, bool pending, CommandAvailability availability)
        {
            if (!HasOrderBoard)
            {
                return;
            }

            IsStockpiling = building.Stockpile;
            CanSetSaleMode = availability.IsAllowed && !pending;
            SaleHelp = Loc.Get(pending ? "inspector.sale_mode.updating" : "inspector.sale_mode.help");
            if (!IsStockpiling || recipe == null)
            {
                return;
            }

            var parts = new List<string>();
            foreach (ItemQuantity input in recipe.Inputs)
            {
                if (CityQueries.TryGetEffectiveLimit(city, content, building, input.Item, out long limit))
                {
                    parts.Add(Loc.Format("inspector.sale_mode.stock", ItemText.ItemName(content, input.Item),
                        Number(building.GetStock(input.Item)), Number(limit)));
                }
            }

            SaleStockText = string.Join(", ", parts);
        }

        /// <summary>
        /// Sets the Pause / Resume members (CR-0008 D23, D24): a built producer or courier station has the button; it shows the state a pause
        /// on its way will give, and its note says what the pause does now, a paused station's wait counted by
        /// <see cref="PauseDisplay.LastCourierHomeAt"/> at the displayed clock.
        /// </summary>
        private void FillPause(
            GameContent content, CityState city, Building building, BuildingDefinition definition, bool? pendingPause, CommandAvailability availability)
        {
            bool station = definition.Kind == BuildingKind.CourierStation;
            HasPause = (station || definition.Kind == BuildingKind.Producer || definition.Kind == BuildingKind.SurveyStation) && building.IsBuilt;
            if (!HasPause)
            {
                return;
            }

            IsPaused = pendingPause ?? building.Paused;
            PauseText = IsPaused ? Loc.Get("inspector.resume") : Loc.Get("inspector.pause");
            CanPause = availability.IsAllowed && !pendingPause.HasValue;
            if (pendingPause.HasValue)
            {
                PauseNote = pendingPause.Value ? Loc.Get("inspector.pausing") : Loc.Get("inspector.resuming");
            }
            else if (building.Paused && station)
            {
                long? home = PauseDisplay.LastCourierHomeAt(city, content, building.Id);
                PauseNote = home.HasValue && home.Value > city.Clock
                    ? Loc.Format("inspector.couriers_home_in", DurationText.Format(home.Value - city.Clock))
                    : Loc.Get("inspector.couriers_all_home");
            }
            else if (building.Paused && building.Phase == BuildingPhase.Producing)
            {
                PauseNote = Loc.Get("inspector.stops_after_batch");
            }
        }

        /// <summary>
        /// Sets the stepper's members. A producer or a courier station that is built has a stepper; a producer's rates are shown at the assigned workers, and, when a
        /// target is on its way, at that target too. While commands are not allowed both buttons are off and the note is the reason; the shown
        /// value, the pending target included, stays, because the sender is still on its way with it.
        /// </summary>
        private void FillStepper(
            GameContent content,
            CityState city,
            Building building,
            BuildingLevelDefinition level,
            int? pendingTarget,
            CommandAvailability availability)
        {
            bool station = content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition) && definition!.Kind == BuildingKind.CourierStation;
            HasStepper = (level.Recipe != null || ((station || definition?.Kind == BuildingKind.SurveyStation) && level.MaxWorkers > 0)) && building.IsBuilt;
            if (!HasStepper)
            {
                return;
            }

            int assigned = Math.Min(building.AssignedWorkers, level.MaxWorkers);
            int target = Math.Max(0, Math.Min(pendingTarget ?? assigned, level.MaxWorkers));
            long free = CityQueries.FreeWorkers(city, content);
            WorkersTarget = target;
            WorkersText = Number(target) + " / " + Number(level.MaxWorkers);
            if (station)
            {
                // A courier station's workers are its couriers (CR-0008 D3): the preview names them, it has no rates.
                if (target != assigned)
                {
                    PreviewText = Loc.Plural("inspector.preview_couriers", target);
                }
            }
            else
            {
                RatesText = RatesTextAt(content, city, building, assigned);
            }
            MinusEnabled = availability.IsAllowed && target > 0;
            // One more worker than now must fit the free ones: a target already above the assigned count has used some of them.
            bool plusFits = target < level.MaxWorkers && (long)target + 1 - assigned <= free;
            PlusEnabled = availability.IsAllowed && plusFits;
            if (!station && target != assigned)
            {
                PreviewText = Loc.Plural("inspector.preview_workers", target, RatesTextAt(content, city, building, target));
            }

            if (!availability.IsAllowed)
            {
                StepperNote = availability.Reason;
            }
            else if (pendingTarget.HasValue)
            {
                StepperNote = Loc.Get("inspector.updating_workers");
            }
            else if (target >= level.MaxWorkers)
            {
                StepperNote = Loc.Format("inspector.max_workers_at_level", Number(level.MaxWorkers));
            }
            else if (!plusFits)
            {
                StepperNote = Loc.Get("trip.reason.no_workers");
            }
        }

        /// <summary>
        /// Sets the upgrade section's members. The disabled reason follows the server's checks in the server's order (busy, highest level, no
        /// free builder, not enough items), with the upgrade on its way first. While commands are not allowed the reason comes before all of them.
        /// </summary>
        private void FillUpgrade(
            GameContent content,
            CityState city,
            Building building,
            BuildingDefinition definition,
            bool upgradePending,
            CommandAvailability availability)
        {
            // The highest level is the city's, after its research (M1-02: maxLevelBonus), the same check as the server's MAX_LEVEL.
            if (building.Level >= CityQueries.MaxLevel(city, content, building.TypeId))
            {
                UpgradeTitle = Loc.Get("inspector.highest_level");
                UpgradeNote = upgradePending ? Loc.Get("inspector.upgrade_requested") : string.Empty;
                return;
            }

            BuildingLevelDefinition current = definition.GetLevel(building.Level);
            BuildingLevelDefinition next = definition.GetLevel(building.Level + 1);
            UpgradeTitle = Loc.Format("inspector.upgrade_to", Number(next.Level));
            UpgradeCostText = Loc.Format("build.cost", ItemText.Quantities(content, next.UpgradeCost, ", "));
            UpgradeTimeText = Loc.Format("research.takes", DurationText.Format(next.UpgradeSeconds));
            UpgradeGainText = UpgradeGainTextFor(content, definition, current, next);
            UpgradeNote = availability.IsAllowed ? UpgradeNoteFor(content, city, building, next, upgradePending) : availability.Reason;
            CanUpgrade = UpgradeNote.Length == 0;
        }

        /// <summary>What upgrading from <paramref name="current"/> to <paramref name="next"/> gives, by building kind.</summary>
        private static string UpgradeGainTextFor(
            GameContent content, BuildingDefinition definition, BuildingLevelDefinition current, BuildingLevelDefinition next)
        {
            if (current.Recipe != null || definition.Kind == BuildingKind.SurveyStation)
            {
                return Loc.Format("inspector.gain_workers", Number(current.MaxWorkers), Number(next.MaxWorkers));
            }

            if (definition.Kind == BuildingKind.CourierStation)
            {
                return Loc.Format(
                    "inspector.gain_couriers",
                    Number(current.MaxWorkers),
                    Number(next.MaxWorkers),
                    Number(current.CarryLimit),
                    Number(next.CarryLimit));
            }

            if (next.Storage != null && next.Storage.Count > 0)
            {
                return Loc.Format("inspector.gain_storage", ItemText.Quantities(content, next.Storage, ", "));
            }

            return Loc.Format("inspector.gain_housing", Number(current.WorkersProvided), Number(next.WorkersProvided));
        }

        /// <summary>The first reason the upgrade cannot start, or empty when nothing the client knows stands in the way.</summary>
        private static string UpgradeNoteFor(
            GameContent content, CityState city, Building building, BuildingLevelDefinition next, bool upgradePending)
        {
            if (upgradePending)
            {
                return Loc.Get("inspector.upgrade_requested");
            }

            if (building.HasUpgradeQueued)
            {
                return Loc.Format("inspector.upgrade_queued", Number(CityQueries.QueuePlace(city, building)));
            }

            if (!building.IsBuilt || building.Phase == BuildingPhase.Upgrading || building.HasUpgradeWaiting)
            {
                return Loc.Get("inspector.busy_job");
            }

            // With every builder busy the server queues the upgrade while the queue has room (CR-0013).
            if (CityQueries.BuildersBusy(city) >= CityQueries.BuilderSlots(city, content)
                && CityQueries.QueuedOrders(city) >= content.Rules.BuilderQueueLength)
            {
                return Loc.Get("error.no_free_builder");
            }

            string missing = string.Empty;
            for (int index = 0; index < next.UpgradeCost.Count; index++)
            {
                ItemQuantity line = next.UpgradeCost[index];
                // Only the coins are paid at once; the goods are delivered to the waiting upgrade later (CR-0008).
                if (line.Item == content.Currency && city.Purse < line.Quantity)
                {
                    missing += (missing.Length == 0 ? string.Empty : ", ") + ItemText.ItemName(content, line.Item);
                }
            }

            return missing.Length == 0 ? string.Empty : Loc.Format("build.hint.not_enough", missing);
        }

        /// <summary>The status in words: the job in progress, or the engine's stall reason when nothing is.</summary>
        private static string StatusTextFor(GameContent content, CityState city, Building building)
        {
            switch (building.Phase)
            {
                case BuildingPhase.Constructing:
                    return Loc.Get("inspector.status.constructing");
                case BuildingPhase.Upgrading:
                    return Loc.Format("inspector.status.upgrading", Number(building.TargetLevel));
                case BuildingPhase.Queued:
                    return Loc.Format("inspector.status.queued", Number(CityQueries.QueuePlace(city, building)));
            }

            StallReason? reason = StallReason.Of(city, content, building);
            if (reason == null)
            {
                return building.Phase == BuildingPhase.Producing ? Loc.Get("inspector.status.producing") : Loc.Get("inspector.status.ready");
            }

            switch (reason.Kind)
            {
                case StallKind.NoWorkers:
                    return Loc.Get("inspector.status.no_workers");
                case StallKind.Stockpiling:
                    return Loc.Get("inspector.sale_mode.waiting");
                case StallKind.MissingInput:
                    return Loc.Format("inspector.status.waiting_input", ItemText.ItemName(content, reason.Item));
                case StallKind.StorageFull:
                    return Loc.Format("inspector.status.storage_full", ItemText.ItemName(content, reason.Item));
                case StallKind.Paused:
                    return Loc.Get("inspector.status.paused");
                default:
                    return Loc.Get("inspector.status.ready");
            }
        }

        /// <summary>The time to the end of the job at the displayed clock, worded for the phase; empty when no end is scheduled.</summary>
        private static string TimeTextFor(CityState city, Building building)
        {
            long? seconds = ProgressDisplay.SecondsUntilNextEvent(building, city.Clock);
            if (!seconds.HasValue)
            {
                return string.Empty;
            }

            string time = DurationText.Format(seconds.Value);
            switch (building.Phase)
            {
                case BuildingPhase.Constructing:
                    return Loc.Format("inspector.time.ready_in", time);
                case BuildingPhase.Upgrading:
                    return Loc.Format("inspector.time.upgrade_in", time);
                default:
                    return Loc.Format("inspector.time.next_batch_in", time);
            }
        }

        /// <summary>The recipe of a level, <c>2 Logs → 1 Planks</c>, or what a house provides; empty when it has neither.</summary>
        private static string RecipeTextFor(GameContent content, BuildingLevelDefinition level)
        {
            RecipeDefinition? recipe = level.Recipe;
            if (recipe == null)
            {
                return level.WorkersProvided > 0 ? Loc.Plural("build.provides_workers", level.WorkersProvided) : string.Empty;
            }

            string inputs = recipe.Inputs.Count == 0 ? Loc.Get("build.recipe_nothing") : ItemText.Quantities(content, recipe.Inputs, " + ");
            return inputs + " → " + ItemText.Quantities(content, recipe.Outputs, " + ");
        }

        /// <summary>The rates of the building's level at <paramref name="workers"/> workers.</summary>
        private static string RatesTextAt(GameContent content, CityState city, Building building, int workers)
        {
            ProductionRates rates = ProductionDisplay.PerHour(city, content, building, workers);
            string makes = Loc.Format("inspector.rates.makes", ItemText.Rates(content, rates.Outputs));
            return rates.Inputs.Count == 0 ? makes : Loc.Format("inspector.rates.uses_and_makes", ItemText.Rates(content, rates.Inputs), makes);
        }

        /// <summary>Each item the building's store holds as <c>amount / limit</c> in content item order; empty when it has no store.</summary>
        private static string StoreTextFor(GameContent content, CityState city, Building building)
        {
            if (building.Phase == BuildingPhase.Constructing && building.Store.Count == 0)
            {
                return string.Empty;
            }

            var parts = new List<string>();
            for (int i = 0; i < content.Items.Count; i++)
            {
                ItemDefinition item = content.Items[i];
                if (!ItemText.IsRevealed(content, city, item.Id))
                {
                    continue;
                }

                string itemName = Loc.ItemName(content, item.Id);
                long stock = building.GetStock(item.Id);
                if (CityQueries.TryGetEffectiveLimit(city, content, building, item.Id, out long limit))
                {
                    parts.Add(itemName + ": " + Number(stock) + " / " + Number(limit));
                }
                else if (stock > 0)
                {
                    parts.Add(itemName + ": " + Number(stock));
                }
            }

            return parts.Count == 0 ? string.Empty : string.Join(", ", parts);
        }

        /// <summary>What the building's waiting project or the waiting research at the science building still needs.</summary>
        private static string NeedsTextFor(GameContent content, CityState city, Building building, BuildingDefinition definition)
        {
            if (building.Needs.Count > 0)
            {
                return Loc.Format("inspector.still_needs", ItemText.Needs(content, building.Needs, ", "));
            }

            if (definition.Kind == BuildingKind.Science
                && building.IsBuilt
                && city.ActiveResearch != null
                && city.ActiveResearch.IsWaiting
                && city.ActiveResearch.Needs.Count > 0)
            {
                return Loc.Format("inspector.still_needs", ItemText.Needs(content, city.ActiveResearch.Needs, ", "));
            }

            return string.Empty;
        }

        /// <summary>Outstanding incoming deliveries by origin and good, then the current outgoing and return legs.</summary>
        private static string TripsTextFor(GameContent content, CityState city, int buildingId)
        {
            var lines = new List<string>();
            var incoming = new List<KeyValuePair<(int SourceId, ItemId Item), long>>(DeliveryDisplay.Incoming(city, content, buildingId));
            incoming.Sort((left, right) => left.Key.SourceId != right.Key.SourceId
                ? left.Key.SourceId.CompareTo(right.Key.SourceId)
                : string.CompareOrdinal(left.Key.Item.Value, right.Key.Item.Value));
            foreach (KeyValuePair<(int SourceId, ItemId Item), long> delivery in incoming)
            {
                string goods = Number(delivery.Value) + " " + ItemText.ItemName(content, delivery.Key.Item);
                lines.Add(Loc.Format("inspector.trip.incoming", goods, BuildingNameOf(content, city, delivery.Key.SourceId)));
            }

            for (int i = 0; i < city.Trips.Count; i++)
            {
                Trip trip = city.Trips[i];
                if (trip.SourceId != buildingId && trip.TargetId != buildingId)
                {
                    continue;
                }

                string item = Number(trip.Quantity) + " " + ItemText.ItemName(content, trip.Item);
                string countdown = DurationText.Format(Math.Max(0, trip.ArrivesAt - city.Clock));
                bool goingBack = trip.Leg == TripLeg.Waiting || (trip.Leg == TripLeg.ToSource && trip.Quantity > 0);
                if (trip.Leg == TripLeg.BlockedAtSource || trip.Leg == TripLeg.BlockedAtTarget)
                {
                    string other = BuildingNameOf(content, city, trip.SourceId == buildingId ? trip.TargetId : trip.SourceId);
                    lines.Add(Loc.Format(trip.SourceId == buildingId ? "inspector.trip.stuck_to" : "inspector.trip.stuck_from", other));
                }
                else if (goingBack)
                {
                    if (trip.SourceId == buildingId)
                    {
                        lines.Add(trip.Leg == TripLeg.Waiting
                            ? Loc.Format("inspector.trip.waiting_put_back", item)
                            : Loc.Format("inspector.trip.bringing_back", item, BuildingNameOf(content, city, trip.TargetId), countdown));
                    }
                }
                else if (trip.SourceId == buildingId)
                {
                    lines.Add(Loc.Format("inspector.trip.sending", item, BuildingNameOf(content, city, trip.TargetId), countdown));
                }
            }

            return lines.Count == 0 ? string.Empty : string.Join("\n", lines);
        }

        /// <summary>
        /// One line per courier of the station, by slot: <c>Courier 1 · At station · Stamina 30m · Route: Lumberjack → Sawmill</c>
        /// (CR-0008). A slot without a route says <c>No route</c>. Empty for a building that is not a built courier station.
        /// </summary>
        private static string CouriersTextFor(GameContent content, CityState city, Building station, BuildingLevelDefinition level)
        {
            if (!station.IsBuilt || !content.TryGetBuilding(station.TypeId, out BuildingDefinition? definition)
                || definition!.Kind != BuildingKind.CourierStation)
            {
                return string.Empty;
            }

            var mine = new List<Courier>();
            for (int i = 0; i < city.Couriers.Count; i++)
            {
                if (city.Couriers[i].StationId == station.Id)
                {
                    mine.Add(city.Couriers[i]);
                }
            }

            if (mine.Count == 0)
            {
                return Loc.Get("inspector.no_couriers");
            }

            mine.Sort((left, right) => left.Slot.CompareTo(right.Slot));
            var lines = new List<string>(mine.Count);
            for (int i = 0; i < mine.Count; i++)
            {
                Courier courier = mine[i];
                int queued = city.CountLines(station.Id, courier.Slot);
                string route = city.TryGetRoute(station.Id, courier.Slot, out Route? found)
                    ? Loc.Format("inspector.route_prefix", RouteSummary(content, city, found!))
                    : queued > 0 ? Deliveries(queued) : Loc.Get("inspector.no_route");
                lines.Add(Loc.Format(
                    "inspector.courier_line",
                    Number(courier.Slot),
                    CourierStateText(courier.State),
                    DurationText.Format(courier.Stamina),
                    DurationText.Format(level.StaminaSeconds),
                    route,
                    CargoText(content, courier)));
            }

            return string.Join("\n", lines);
        }

        /// <summary>
        /// The work of each courier of a built courier station that has some (CR-0008 amendment 1): its delivery lines in the order it runs them
        /// (the first marked <c>now</c> while it walks), or its route; empty for other buildings.
        /// </summary>
        private static IReadOnlyList<CourierQueueModel> QueuesFor(GameContent content, CityState city, Building station)
        {
            if (!station.IsBuilt || !content.TryGetBuilding(station.TypeId, out BuildingDefinition? definition)
                || definition!.Kind != BuildingKind.CourierStation)
            {
                return Array.Empty<CourierQueueModel>();
            }

            var queues = new List<CourierQueueModel>();
            for (int i = 0; i < city.Couriers.Count; i++)
            {
                Courier courier = city.Couriers[i];
                if (courier.StationId != station.Id)
                {
                    continue;
                }

                if (city.TryGetRoute(station.Id, courier.Slot, out Route? route))
                {
                    queues.Add(new CourierQueueModel(
                        courier.Slot,
                        Loc.Format("inspector.queue_route_title", Number(courier.Slot), RouteSummary(content, city, route!)),
                        Array.Empty<CourierQueueLine>()));
                    continue;
                }

                var lines = new List<CourierQueueLine>();
                for (int j = 0; j < city.DeliveryLines.Count; j++)
                {
                    DeliveryLine line = city.DeliveryLines[j];
                    if (line.StationId != station.Id || line.Slot != courier.Slot)
                    {
                        continue;
                    }

                    bool now = lines.Count == 0 && courier.State == CourierState.Walking;
                    lines.Add(new CourierQueueLine(
                        line.Id,
                        Number(line.Quantity) + " " + ItemText.ItemName(content, line.Item) + " · " + BuildingNameOf(content, city, line.SourceId) + " → "
                        + BuildingNameOf(content, city, line.TargetId) + (now ? Loc.Get("inspector.queue_now_suffix") : string.Empty)));
                }

                if (lines.Count > 0)
                {
                    queues.Add(new CourierQueueModel(
                        courier.Slot,
                        Loc.Format("inspector.queue_deliveries_title", Number(courier.Slot), Deliveries(lines.Count)),
                        lines));
                }
            }

            return queues;
        }

        /// <summary>The number of deliveries in words: <c>1 delivery</c> / <c>1 доставка</c>.</summary>
        private static string Deliveries(int count) => Loc.Plural("inspector.deliveries", count);

        /// <summary>The note under Edit routes while routes are locked: the route building's name.</summary>
        private static string RoutesLockedNote(GameContent content)
        {
            BuildingTypeId? needed = content.Rules.RouteBuilding;
            string name = needed.HasValue ? Loc.BuildingName(content, needed.Value) : Loc.Get("inspector.routes_locked_fallback");
            return Loc.Format("inspector.routes_locked_note", name);
        }

        /// <summary>Whether two lists of queues say the same, in the same order.</summary>
        private static bool SameQueues(IReadOnlyList<CourierQueueModel> left, IReadOnlyList<CourierQueueModel> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            for (int i = 0; i < left.Count; i++)
            {
                if (!left[i].Equals(right[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Whether a built courier station has a courier that rests or whose stamina is below the level's full stamina.</summary>
        private static bool NeedsReenergize(GameContent content, CityState city, Building station, BuildingLevelDefinition level)
        {
            if (!station.IsBuilt || !content.TryGetBuilding(station.TypeId, out BuildingDefinition? definition)
                || definition!.Kind != BuildingKind.CourierStation)
            {
                return false;
            }

            for (int i = 0; i < city.Couriers.Count; i++)
            {
                Courier courier = city.Couriers[i];
                if (courier.StationId == station.Id && (courier.State == CourierState.Resting || courier.Stamina < level.StaminaSeconds))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The words for a courier's state.</summary>
        private static string CourierStateText(CourierState state)
        {
            switch (state)
            {
                case CourierState.Walking:
                    return Loc.Get("inspector.courier_state.walking");
                case CourierState.Returning:
                    return Loc.Get("inspector.courier_state.returning");
                case CourierState.Resting:
                    return Loc.Get("inspector.courier_state.resting");
                case CourierState.Blocked:
                    return Loc.Get("inspector.courier_state.blocked");
                default:
                    return Loc.Get("inspector.courier_state.idle");
            }
        }

        /// <summary>The stops of a route as building names joined by arrows.</summary>
        private static string RouteSummary(GameContent content, CityState city, Route route)
        {
            var names = new string[route.Stops.Count];
            for (int i = 0; i < names.Length; i++)
            {
                names[i] = BuildingNameOf(content, city, route.Stops[i].BuildingId);
            }

            return string.Join(" → ", names);
        }

        /// <summary>The localized display name of building <paramref name="id"/> in <paramref name="city"/>.</summary>
        private static string BuildingNameOf(GameContent content, CityState city, int id)
        {
            if (city.TryGetBuilding(id, out Building? target))
            {
                return Loc.BuildingName(content, target!.TypeId);
            }

            return Loc.Format("inspector.building_fallback", Number(id));
        }

        /// <summary>True when <paramref name="building"/> is built and holds at least one good in its store.</summary>
        private static bool HasStoredGoods(Building building)
        {
            if (!building.IsBuilt || building.Store.Count == 0)
            {
                return false;
            }

            foreach (KeyValuePair<ItemId, long> pair in building.Store)
            {
                if (pair.Value > 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A whole number in text, never in the machine's culture.</summary>
        private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);
    }
}
