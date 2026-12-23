#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Map;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Trips
{
    /// <summary>
    /// The state of the delivery flow (CR-0008, amendment 1): which source building the player started from, which target building they tapped
    /// on the map, which item and amount (<c>all</c>, <c>half</c>, <c>quarter</c>, or a percentage once unlocked) to send, who carries it (the
    /// courier the engine would pick, <see cref="CourierRules.PickFreeCourier"/>, or a worker while no courier station is built), in how many
    /// loads, the shortest path across the city via <see cref="PathFinder"/>, and the words and enable rules of the Send button. The disable
    /// reasons follow <see cref="TripRules.StartTrip"/> in the server's order (<c>Target does not need or store this item</c>, <c>No free
    /// courier</c> or <c>No free workers</c>, <c>Nothing to carry</c>, <c>Courier queue full</c>) after the connection's
    /// <see cref="CommandAvailability"/>. Pure C# with no Unity objects, so EditMode tests check every transition and refusal reason.
    /// </summary>
    public sealed class TripFlowModel
    {
        /// <summary>The reason shown when the target building neither needs the item for a project nor stores it.</summary>
        public static string TargetDoesNotAcceptReason => Loc.Get("trip.reason.target_rejects");

        /// <summary>The reason shown when no courier station is built and the city has no free worker for a delivery.</summary>
        public static string NoFreeWorkersReason => Loc.Get("trip.reason.no_workers");

        /// <summary>The reason shown when a courier station is built but every courier has a route (CR-0008 D14).</summary>
        public static string NoFreeCourierReason => Loc.Get("trip.reason.no_courier");

        /// <summary>The reason shown when the delivery's loads don't fit in the chosen courier's queue (CR-0008 D17).</summary>
        public static string QueueFullReason => Loc.Get("trip.reason.queue_full");

        /// <summary>The reason shown when the resolved carry quantity at the source store is zero.</summary>
        public static string NothingToCarryReason => Loc.Get("trip.reason.nothing");

        /// <summary>The reason shown when the chosen amount mode has not been researched yet.</summary>
        public static string AmountModeLockedReason => Loc.Get("error.amount_mode_locked");

        /// <summary>The game content.</summary>
        private readonly GameContent _content;

        /// <summary>The city grid.</summary>
        private readonly CityGrid _grid;

        /// <summary>The reusable path finder for the grid.</summary>
        private readonly PathFinder _finder;

        /// <summary>The items available to pick in the source building's store.</summary>
        private readonly List<ItemId> _items = new List<ItemId>();

        /// <summary>The displayed city.</summary>
        private CityState? _city;

        /// <summary>Whether commands may be sent right now.</summary>
        private CommandAvailability _availability = CommandAvailability.Allowed;

        /// <summary>Creates a trip flow model over <paramref name="content"/> and <paramref name="grid"/>.</summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public TripFlowModel(GameContent content, CityGrid grid)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _finder = new PathFinder(content);
            Amount = Amount.Preset(new AmountPresetId("all"));
        }

        /// <summary>Raised whenever the phase, selection, path, or words change.</summary>
        public event Action? Changed;

        /// <summary>Whether the player chose an unassigned resident for this one-off job.</summary>
        public bool UseResident { get; private set; }

        /// <summary>Whether both carrier options should be shown for the current city.</summary>
        public bool ShowCarrierChoice => _city != null && CityQueries.HasBuiltCourierStation(_city, _content);

        /// <summary>Switch carriers before submitting the delivery.</summary>
        public void ToggleCarrier()
        {
            if (!ShowCarrierChoice || Phase == TripPhase.Sending)
            {
                return;
            }

            UseResident = !UseResident;
            Rebuild();
            Changed?.Invoke();
        }

        /// <summary>Where the player is in the flow.</summary>
        public TripPhase Phase { get; private set; } = TripPhase.Idle;

        /// <summary>The id of the source building whose store the worker takes the good from; null while <see cref="TripPhase.Idle"/>.</summary>
        public int? SourceId { get; private set; }

        /// <summary>The id of the target building on the map; null until the player taps another building.</summary>
        public int? TargetId { get; private set; }

        /// <summary>The item chosen to carry.</summary>
        public ItemId Item { get; private set; }

        /// <summary>The items in the source building's store that the player can cycle through.</summary>
        public IReadOnlyList<ItemId> AvailableItems => _items;

        /// <summary>The chosen amount (<c>all</c>, <c>half</c>, <c>quarter</c>, or a percentage).</summary>
        public Amount Amount { get; private set; }

        /// <summary>Whether the city has researched percentage amounts (<see cref="AmountMode.Percent"/>).</summary>
        public bool IsPercentUnlocked { get; private set; }

        /// <summary>Whether the exact entry mode is available in this town.</summary>
        public bool IsExactUnlocked { get; private set; }

        /// <summary>Explains the amount controls future research opens.</summary>
        public string AmountNote => IsPercentUnlocked
            ? (IsExactUnlocked ? string.Empty : Loc.Get("trip.future_exact"))
            : Loc.Get("trip.future_amounts");

        /// <summary>The shortest path from source to target via <see cref="PathFinder.Route"/>; empty until a target is picked.</summary>
        public IReadOnlyList<(int X, int Y)> Path { get; private set; } = Array.Empty<(int X, int Y)>();

        /// <summary>The walk duration in city seconds along <see cref="Path"/>; 0 until a target is picked.</summary>
        public long WalkSeconds { get; private set; }

        /// <summary>How many units the delivery moves in all, counted from the source's stock now (CR-0008 D16).</summary>
        public long CarryQuantity { get; private set; }

        /// <summary>The most one load carries: the chosen courier's station level, or the content's trip carry limit for a worker.</summary>
        public long LoadLimit { get; private set; }

        /// <summary>In how many loads the delivery goes: <see cref="CarryQuantity"/> over <see cref="LoadLimit"/>, rounded up; 0 with nothing to carry.</summary>
        public long LoadCount { get; private set; }

        /// <summary>Who carries it, such as <c>Courier 1 of Courier Station</c> or <c>a worker</c>; empty when no one can.</summary>
        public string CarrierText { get; private set; } = string.Empty;

        /// <summary>The courier the engine would pick, or null (a worker carries it, or no courier is free).</summary>
        private Courier? _courier;

        /// <summary>
        /// Whether the courier the engine would pick rests (no stamina): Send stays pressable, but <see cref="TryConfirm"/> sends nothing, and
        /// the flow asks the player to re-energize the couriers first (M0-C-5). The engine would queue the delivery and nobody would walk.
        /// </summary>
        public bool NeedsReenergize => _courier != null && _courier.State == CourierState.Resting;

        /// <summary>The main line of the trip bar.</summary>
        public string PromptText { get; private set; } = string.Empty;

        /// <summary>The second line of the trip bar (item, amount, and walk time).</summary>
        public string DetailText { get; private set; } = string.Empty;

        /// <summary>The label on the item button, such as <c>Logs (10)</c>.</summary>
        public string ItemButtonText { get; private set; } = string.Empty;

        /// <summary>Why the Send button is disabled, or empty when <see cref="CanConfirm"/> is true or no target is picked yet.</summary>
        public string HintText { get; private set; } = string.Empty;

        /// <summary>Whether the Send button works right now.</summary>
        public bool CanConfirm { get; private set; }

        /// <summary>Updates the displayed city and refreshes the flow's numbers and availability.</summary>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> is null.</exception>
        public void Update(CityState city)
        {
            _city = city ?? throw new ArgumentNullException(nameof(city));
            IsPercentUnlocked = CityQueries.IsAmountModeUnlocked(city, _content, AmountMode.Percent);
            IsExactUnlocked = CityQueries.IsAmountModeUnlocked(city, _content, AmountMode.Exact);
            if (Phase != TripPhase.Idle)
            {
                RefreshItems();
                Rebuild();
                Changed?.Invoke();
            }
        }

        /// <summary>Sets whether commands are allowed by the connection (<see cref="CommandAvailability.For"/>).</summary>
        public void SetCommandAvailability(CommandAvailability availability)
        {
            if (_availability.Equals(availability))
            {
                return;
            }

            _availability = availability;
            if (Phase != TripPhase.Idle)
            {
                Rebuild();
                Changed?.Invoke();
            }
        }

        /// <summary>Starts the trip flow from <paramref name="sourceBuildingId"/>.</summary>
        /// <returns>True when the building exists in the city and holds at least one good in its store.</returns>
        public bool StartFrom(int sourceBuildingId)
        {
            if (_city == null || !_city.TryGetBuilding(sourceBuildingId, out Building? source) || !source!.IsBuilt)
            {
                return false;
            }

            SourceId = sourceBuildingId;
            TargetId = null;
            Amount = Amount.Preset(new AmountPresetId("all"));
            RefreshItems();
            if (_items.Count == 0)
            {
                SourceId = null;
                return false;
            }

            UseResident = false;
            Item = _items[0];
            Phase = TripPhase.PickingTarget;
            Rebuild();
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Starts a delivery with everything chosen (an order card's "send goods", M1-05): from <paramref name="sourceBuildingId"/> to
        /// <paramref name="targetBuildingId"/> with <paramref name="item"/> and All, straight to <see cref="TripPhase.Confirming"/>.
        /// </summary>
        /// <returns>True when the source holds the good and the target is another building of the city; otherwise nothing starts.</returns>
        public bool StartDelivery(int sourceBuildingId, int targetBuildingId, ItemId item)
        {
            if (_city == null || targetBuildingId == sourceBuildingId || !_city.TryGetBuilding(targetBuildingId, out _)
                || !_city.TryGetBuilding(sourceBuildingId, out Building? source) || source!.GetStock(item) <= 0 || !StartFrom(sourceBuildingId))
            {
                return false;
            }

            if (!_items.Contains(item))
            {
                Cancel();
                return false;
            }

            Item = item;
            TargetId = targetBuildingId;
            Phase = TripPhase.Confirming;
            Rebuild();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Picks the target building at <paramref name="tile"/> on the map (or clears the target if the tile has no other building).</summary>
        public void SelectTile(GridCoordinate? tile)
        {
            if (Phase != TripPhase.PickingTarget && Phase != TripPhase.Confirming)
            {
                return;
            }

            int? targetId = null;
            if (_city != null && tile.HasValue && _grid.Contains(tile.Value))
            {
                if (_city.TryGetBuildingAt(tile.Value.X, tile.Value.Y, out Building? found) && found != null && found.Id != SourceId)
                {
                    targetId = found.Id;
                }
            }

            TargetId = targetId;
            Phase = targetId.HasValue ? TripPhase.Confirming : TripPhase.PickingTarget;
            Rebuild();
            Changed?.Invoke();
        }

        /// <summary>Selects <paramref name="item"/> to carry on the trip.</summary>
        public void SetItem(ItemId item)
        {
            if (Phase != TripPhase.PickingTarget && Phase != TripPhase.Confirming)
            {
                return;
            }

            Item = item;
            Rebuild();
            Changed?.Invoke();
        }

        /// <summary>Cycles to the next item in the source building's store.</summary>
        public void CycleItem()
        {
            if ((Phase != TripPhase.PickingTarget && Phase != TripPhase.Confirming) || _items.Count <= 1)
            {
                return;
            }

            int index = _items.IndexOf(Item);
            Item = _items[(index + 1) % _items.Count];
            Rebuild();
            Changed?.Invoke();
        }

        /// <summary>Selects <paramref name="amount"/> to carry on the trip.</summary>
        public void SetAmount(Amount amount)
        {
            if (Phase != TripPhase.PickingTarget && Phase != TripPhase.Confirming)
            {
                return;
            }

            Amount = amount;
            Rebuild();
            Changed?.Invoke();
        }

        /// <summary>Selects a preset amount (<c>all</c>, <c>half</c>, or <c>quarter</c>).</summary>
        public void SetPreset(string presetId)
        {
            SetAmount(Amount.Preset(new AmountPresetId(presetId)));
        }

        /// <summary>Selects or cycles a percentage amount (<c>25%</c>, <c>50%</c>, <c>75%</c>, <c>100%</c>).</summary>
        public void CyclePercent()
        {
            if (Phase != TripPhase.PickingTarget && Phase != TripPhase.Confirming)
            {
                return;
            }

            if (IsPercentUnlocked)
            {
                int next = Amount.Mode == AmountMode.Percent && Amount.Value > 10
                    ? (((int)Amount.Value - 1) / 10) * 10 : 100;
                SetAmount(Amount.Percent(next));
            }
        }

        /// <summary>Applies an exact quantity entered in an unlocked amount field.</summary>
        public void SetExact(string text)
        {
            if (IsExactUnlocked && CityBuilder.Simulation.State.Amount.TryParse(text, out CityBuilder.Simulation.State.Amount? amount) && amount.Mode == AmountMode.Exact)
            {
                SetAmount(amount);
            }
        }

        /// <summary>Confirms the trip and returns the <see cref="CommandIntent"/> to send when <see cref="CanConfirm"/> is true and the courier doesn't rest (<see cref="NeedsReenergize"/>).</summary>
        public bool TryConfirm(out CommandIntent? intent)
        {
            if (Phase != TripPhase.Confirming || !CanConfirm || NeedsReenergize || !SourceId.HasValue || !TargetId.HasValue)
            {
                intent = null;
                return false;
            }

            Phase = TripPhase.Sending;
            intent = CommandIntent.StartTrip(SourceId.Value, TargetId.Value, Item.Value, Amount.ToString(), UseResident);
            Rebuild();
            Changed?.Invoke();
            return true;
        }

        /// <summary>Called when the sent command finishes: closes the flow on success, or returns to <see cref="TripPhase.Confirming"/> on failure.</summary>
        public void FinishCommand(bool succeeded)
        {
            if (Phase != TripPhase.Sending)
            {
                return;
            }

            if (succeeded)
            {
                Cancel();
                return;
            }

            Phase = TargetId.HasValue ? TripPhase.Confirming : TripPhase.PickingTarget;
            Rebuild();
            Changed?.Invoke();
        }

        /// <summary>Leaves the trip flow and clears the path preview.</summary>
        public void Cancel()
        {
            if (Phase == TripPhase.Idle)
            {
                return;
            }

            Phase = TripPhase.Idle;
            SourceId = null;
            TargetId = null;
            Path = Array.Empty<(int X, int Y)>();
            WalkSeconds = 0;
            CarryQuantity = 0;
            LoadLimit = 0;
            LoadCount = 0;
            CarrierText = string.Empty;
            _courier = null;
            PromptText = string.Empty;
            DetailText = string.Empty;
            ItemButtonText = string.Empty;
            HintText = string.Empty;
            CanConfirm = false;
            Changed?.Invoke();
        }

        /// <summary>Collects the items held in the source building's store.</summary>
        private void RefreshItems()
        {
            _items.Clear();
            if (_city == null || !SourceId.HasValue || !_city.TryGetBuilding(SourceId.Value, out Building? source))
            {
                return;
            }

            for (int i = 0; i < _content.Items.Count; i++)
            {
                ItemDefinition item = _content.Items[i];
                if (item.Id == _content.Currency || !ItemText.IsRevealed(_content, _city, item.Id))
                {
                    continue;
                }

                if (source!.GetStock(item.Id) > 0 || CityQueries.TryGetEffectiveLimit(_city, _content, source, item.Id, out _))
                {
                    _items.Add(item.Id);
                }
            }

            if (_items.Count > 0 && !_items.Contains(Item))
            {
                // Prefer the first item with positive stock.
                Item = _items[0];
                for (int i = 0; i < _items.Count; i++)
                {
                    if (source!.GetStock(_items[i]) > 0)
                    {
                        Item = _items[i];
                        break;
                    }
                }
            }
        }

        /// <summary>Recomputes the path, walk duration, carry quantity, texts, and button enable state.</summary>
        private void Rebuild()
        {
            if (_city == null || !SourceId.HasValue || !_city.TryGetBuilding(SourceId.Value, out Building? source))
            {
                Path = Array.Empty<(int X, int Y)>();
                WalkSeconds = 0;
                CarryQuantity = 0;
                PromptText = string.Empty;
                DetailText = string.Empty;
                ItemButtonText = string.Empty;
                HintText = string.Empty;
                CanConfirm = false;
                return;
            }

            long stock = source!.GetStock(Item);
            CarryQuantity = Math.Min(ResolveAmount(Amount, stock), stock);
            _finder.Load(_city);
            PickCarrier(source);
            LoadCount = CarryQuantity < 1 || LoadLimit < 1 ? 0 : IntegerMath.CeilDiv(CarryQuantity, LoadLimit);
            string itemName = ItemText.ItemName(_content, Item);
            string sourceName = BuildingNameOf(source);
            string amountLabel = FormatAmountLabel(Amount);
            ItemButtonText = itemName + " (" + stock.ToString(CultureInfo.InvariantCulture) + ")";

            if (!TargetId.HasValue || !_city.TryGetBuilding(TargetId.Value, out Building? target) || target!.Id == source.Id)
            {
                Path = Array.Empty<(int X, int Y)>();
                WalkSeconds = 0;
                PromptText = Loc.Format("trip.pick_target", sourceName);
                DetailText = itemName + " · " + amountLabel + " (" + CarryQuantity.ToString(CultureInfo.InvariantCulture) + ")" + LoadsText();
                HintText = string.Empty;
                CanConfirm = false;
                return;
            }

            Path = _finder.Route(source.X, source.Y, target.X, target.Y);
            WalkSeconds = _finder.Measure(source.X, source.Y, target.X, target.Y)
                .Seconds(CityQueries.WalkBonusPermille(_city, _content));
            string targetName = BuildingNameOf(target);
            string detail = (LoadCount > 0 ? LoadsText().Substring(3) + " · " : string.Empty)
                + (CarrierText.Length > 0 ? CarrierText + " · " : string.Empty)
                + Loc.Format("trip.walk_time", DurationText.Format(WalkSeconds)) + " · " + amountLabel;

            if (Phase == TripPhase.Sending)
            {
                PromptText = Loc.Format("trip.sending", CarryQuantity.ToString(CultureInfo.InvariantCulture), itemName, targetName);
                DetailText = detail;
                HintText = string.Empty;
                CanConfirm = false;
                return;
            }

            PromptText = Loc.Format("trip.confirm", CarryQuantity.ToString(CultureInfo.InvariantCulture), itemName, targetName);
            DetailText = detail;
            HintText = DisableReasonFor(target);
            CanConfirm = HintText.Length == 0;
        }

        /// <summary>
        /// Who would carry the delivery, as <see cref="TripRules.StartTrip"/> decides: with a built courier station the courier
        /// <see cref="CourierRules.PickFreeCourier"/> picks (its station level's carry limit per load), otherwise a worker (the content's trip
        /// carry limit). Sets <see cref="LoadLimit"/>, <see cref="CarrierText"/> and the picked courier; the path finder is loaded.
        /// </summary>
        private void PickCarrier(Building source)
        {
            _courier = null;
            if (UseResident || !CityQueries.HasBuiltCourierStation(_city!, _content))
            {
                LoadLimit = _content.Rules.TripCarryLimit;
                CarrierText = Loc.Get("trip.carrier_worker");
                return;
            }

            _courier = CourierRules.PickFreeCourier(_city!, _content, _finder, source);
            if (_courier == null || !_city!.TryGetBuilding(_courier.StationId, out Building? station))
            {
                LoadLimit = 0;
                CarrierText = string.Empty;
                return;
            }

            LoadLimit = _content.TryGetBuilding(station!.TypeId, out BuildingDefinition? definition) ? definition!.GetLevel(station.Level).CarryLimit : 0;
            CarrierText = Loc.Format("trip.carrier_courier", _courier.Slot.ToString(CultureInfo.InvariantCulture), BuildingNameOf(station))
                + (_courier.State == CourierState.Resting ? Loc.Get("trip.resting_suffix") : string.Empty);
        }

        /// <summary>The loads in words after a separator, such as <c> · 4 loads of 10</c> or <c> · 1 load</c>; empty with nothing to carry.</summary>
        private string LoadsText()
        {
            if (LoadCount < 1)
            {
                return string.Empty;
            }

            return " · " + Loc.Plural("trip.loads", LoadCount, LoadLimit.ToString(CultureInfo.InvariantCulture));
        }

        /// <summary>The first reason the Send button is disabled in <see cref="TripRules.StartTrip"/> order, or empty when allowed.</summary>
        private string DisableReasonFor(Building target)
        {
            if (!_availability.IsAllowed)
            {
                return _availability.Reason;
            }

            if (Amount.Mode.HasValue && !CityQueries.IsAmountModeUnlocked(_city!, _content, Amount.Mode.Value))
            {
                return AmountModeLockedReason;
            }

            if (!CityQueries.Accepts(_city!, _content, target, Item))
            {
                return TargetDoesNotAcceptReason;
            }

            bool couriers = !UseResident && CityQueries.HasBuiltCourierStation(_city!, _content);
            if (couriers && _courier == null)
            {
                return NoFreeCourierReason;
            }

            if (!couriers && CityQueries.FreeWorkers(_city!, _content) < 1)
            {
                return NoFreeWorkersReason;
            }

            if (CarryQuantity < 1)
            {
                return NothingToCarryReason;
            }

            if (_courier != null && _city!.CountLines(_courier.StationId, _courier.Slot) + LoadCount > _content.Rules.MaxDeliveryLines)
            {
                return QueueFullReason;
            }

            return string.Empty;
        }

        /// <summary>What <paramref name="amount"/> gives of <paramref name="baseQuantity"/> before the carry limit (<c>04</c> section 19).</summary>
        private long ResolveAmount(Amount amount, long baseQuantity)
        {
            if (amount.Mode == AmountMode.Exact)
            {
                return amount.Value;
            }

            if (baseQuantity < 1)
            {
                return 0;
            }

            long percent = amount.Mode == AmountMode.Percent
                ? amount.Value
                : (_content.TryGetAmountPreset(amount.PresetId, out AmountPresetDefinition? preset) ? preset!.Percent : 0);
            long share = IntegerMath.FloorDiv(checked(baseQuantity * percent), 100);
            return share < 1 ? 1 : share;
        }

        /// <summary>The display name of <paramref name="building"/> from content.</summary>
        private string BuildingNameOf(Building building)
        {
            return Loc.BuildingName(_content, building.TypeId);
        }

        /// <summary>Human-readable label for <paramref name="amount"/>.</summary>
        private string FormatAmountLabel(Amount amount)
        {
            if (!amount.Mode.HasValue && _content.TryGetAmountPreset(amount.PresetId, out AmountPresetDefinition? preset))
            {
                string key = "amount." + amount.PresetId.Value;
                return Loc.TryGet(key, out string localized) ? localized : preset!.Name;
            }

            return amount.ToString();
        }
    }
}
