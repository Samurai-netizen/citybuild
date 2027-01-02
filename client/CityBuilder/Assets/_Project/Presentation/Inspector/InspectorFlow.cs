#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Roads;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Routes;
using CityBuilder.Client.Presentation.Trips;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Inspector
{
    /// <summary>
    /// The building inspector's wiring (M0-51): it joins the ground's tile selection, the displayed city, the command sender and the
    /// <see cref="BuildingInspector"/> screen, and holds no rule of its own. A tile the player taps that holds a building opens the inspector
    /// for it (while the placement flow has nothing in progress: then the tile is the placement's); the screen is rebuilt from
    /// <see cref="BuildingInspectorModel"/> whenever the city, the selection, the placement or the sender's pending list changes. The − and +
    /// buttons give the sender an absolute worker target one below or above the shown value (the sender coalesces rapid taps and waits out the
    /// debounce) and Upgrade gives it an upgrade intent; both are shown as pending, and the model switches the button off while its intent is
    /// on its way, so a double tap cannot submit twice. While the connection does not allow a command (<see cref="CommandAvailability"/>, set by
    /// <see cref="SetCommandAvailability"/>) all three are off with the reason, and a press that still arrives sends nothing. It subtracts nothing and changes no worker count: the new state comes with the snapshot
    /// the sender hands to the city store, and a refusal is shown as a toast by the feedback (M0-47). <c>GameRoot</c> creates it once connected
    /// and calls <see cref="Dispose"/> when it is destroyed.
    /// </summary>
    public sealed class InspectorFlow : IDisposable
    {
        /// <summary>The game content the screen's words come from.</summary>
        private readonly GameContent _content;

        /// <summary>The ground whose tile selection opens the inspector.</summary>
        private readonly CityWorld _world;

        /// <summary>The way a command reaches the server and the source of the pending state.</summary>
        private readonly CommandSender _sender;

        /// <summary>The screen.</summary>
        private readonly BuildingInspector _inspector;

        /// <summary>The placement flow's state, or null when there is no placement; the inspector stays closed while it has something in progress.</summary>
        private readonly PlacementFlowModel? _placement;

        /// <summary>The manual trip flow's state, or null when there is none; the inspector stays closed while the player picks a trip target (CR-0008).</summary>
        private readonly TripFlowModel? _trips;

        /// <summary>The road mode flow's state, or null when there is none; the inspector stays closed while the player builds or edits roads (CR-0008).</summary>
        private readonly RoadFlowModel? _roads;

        /// <summary>The route editor's state, or null when there is none; the inspector stays closed while the player edits a courier route (CR-0008).</summary>
        private readonly RouteEditorModel? _routes;

        /// <summary>Ends a command that is still open when the game object goes away.</summary>
        private readonly CancellationToken _cancellationToken;

        /// <summary>The latest displayed city, or null before the first <see cref="Update"/>.</summary>
        private CityState? _city;

        /// <summary>Whether a command may be sent now; allowed until <see cref="SetCommandAvailability"/> says otherwise.</summary>
        private CommandAvailability _availability = CommandAvailability.Allowed;

        /// <summary>Whether <see cref="Dispose"/> has run.</summary>
        private bool _disposed;

        /// <summary>The survey controls, created the first time a survey office is opened.</summary>
        private SurveyQueueView? _survey;

        /// <summary>The local plan while the player is choosing tiles.</summary>
        private List<SurveyTile>? _surveyDraft;

        /// <summary>The building that stays selected while the player taps the map.</summary>
        private int _surveyOffice;

        /// <summary>An explanation of the last rejected edit.</summary>
        private string _surveyHint = string.Empty;

        /// <summary>Raised when the player presses Demolish, with the building's id: the town dialog asks (M1-06).</summary>
        public event Action<int>? DemolishAsked;

        /// <summary>Raised when the player taps a tile with a decoration and nothing else is in progress: the town dialog offers to put it away (M1-06).</summary>
        public event Action<GridCoordinate>? DecorationTapped;

        /// <summary>Starts listening to the ground, the sender, the placement and the screen.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="world">The city's ground and tile selection; its grid must be shown already.</param>
        /// <param name="sender">The command sender.</param>
        /// <param name="inspector">The screen.</param>
        /// <param name="placement">The placement flow's state, or null when there is none.</param>
        /// <param name="cancellationToken">Cancels a command still open when the game goes away (<c>destroyCancellationToken</c>).</param>
        /// <param name="trips">The manual trip flow's state, or null when there is none (CR-0008).</param>
        /// <param name="roads">The road mode flow's state, or null when there is none (CR-0008).</param>
        /// <param name="routes">The route editor's state, or null when there is none (CR-0008).</param>
        /// <exception cref="ArgumentNullException">An argument other than <paramref name="placement"/>, <paramref name="trips"/> or <paramref name="roads"/> is null.</exception>
        /// <exception cref="ArgumentException">The world has no grid shown yet.</exception>
        public InspectorFlow(
            GameContent content,
            CityWorld world,
            CommandSender sender,
            BuildingInspector inspector,
            PlacementFlowModel? placement,
            CancellationToken cancellationToken,
            TripFlowModel? trips = null,
            RoadFlowModel? roads = null,
            RouteEditorModel? routes = null)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _world = world != null ? world : throw new ArgumentNullException(nameof(world));
            _sender = sender ?? throw new ArgumentNullException(nameof(sender));
            _inspector = inspector != null ? inspector : throw new ArgumentNullException(nameof(inspector));
            _placement = placement;
            _trips = trips;
            _roads = roads;
            _routes = routes;
            _cancellationToken = cancellationToken;
            if (_world.Selection == null)
            {
                throw new ArgumentException("The world must show its grid before the flow starts.", nameof(world));
            }

            _world.Selection.Changed += OnSelectionChanged;
            _world.Selection.Tapped += OnSurveyTileTapped;
            _sender.PendingChanged += Refresh;
            if (_placement != null)
            {
                _placement.Changed += Refresh;
            }

            if (_trips != null)
            {
                _trips.Changed += Refresh;
            }

            if (_roads != null)
            {
                _roads.Changed += Refresh;
            }

            if (_routes != null)
            {
                _routes.Changed += Refresh;
            }

            _inspector.MinusRequested += OnMinus;
            _inspector.PlusRequested += OnPlus;
            _inspector.UpgradeRequested += OnUpgrade;
            _inspector.LocalUpgradeStockRequested += OnLocalUpgradeStock;
            _inspector.ReenergizeRequested += OnReenergize;
            _inspector.PauseRequested += OnPause;
            _inspector.SaleModeRequested += OnSaleMode;
            _inspector.CancelLineRequested += OnCancelLine;
            _inspector.CancelAllRequested += OnCancelAll;
            _inspector.CloseRequested += OnClose;
            _inspector.MoveRequested += OnMove;
            _inspector.DemolishRequested += OnDemolish;
        }

        /// <summary>The displayed city changed (a new snapshot, or a whole second of prediction): the screen follows it. Call it from the same place that updates the other screens.</summary>
        /// <param name="city">The displayed city.</param>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> is null.</exception>
        public void Update(CityState city)
        {
            _city = city ?? throw new ArgumentNullException(nameof(city));
            Refresh();
        }

        /// <summary>The connection changed (M0-55): the buttons follow whether a command may be sent. Pending commands are not touched.</summary>
        /// <param name="availability">Whether a command may be sent now.</param>
        public void SetCommandAvailability(CommandAvailability availability)
        {
            if (_availability.Equals(availability))
            {
                return;
            }

            _availability = availability;
            Refresh();
        }

        /// <summary>
        /// Closes the inspector because another menu opened (<see cref="Ui.MenuGroup"/>): the tile is dropped, which hides the screen. Does nothing
        /// while the inspector is hidden: the tile may then be the placement flow's, and dropping it would lose the player's pick.
        /// </summary>
        public void Close()
        {
            if (!_disposed && _inspector.IsShown)
            {
                OnClose();
            }
        }

        /// <summary>Stops listening to everything it listened to. Safe to call twice.</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_world != null && _world.Selection != null)
            {
                _world.Selection.Changed -= OnSelectionChanged;
                _world.Selection.Tapped -= OnSurveyTileTapped;
            }

            _sender.PendingChanged -= Refresh;
            if (_placement != null)
            {
                _placement.Changed -= Refresh;
            }

            if (_trips != null)
            {
                _trips.Changed -= Refresh;
            }

            if (_roads != null)
            {
                _roads.Changed -= Refresh;
            }

            if (_routes != null)
            {
                _routes.Changed -= Refresh;
            }

            if (_inspector != null)
            {
                _inspector.MinusRequested -= OnMinus;
                _inspector.PlusRequested -= OnPlus;
                _inspector.UpgradeRequested -= OnUpgrade;
                _inspector.LocalUpgradeStockRequested -= OnLocalUpgradeStock;
                _inspector.ReenergizeRequested -= OnReenergize;
                _inspector.PauseRequested -= OnPause;
                _inspector.SaleModeRequested -= OnSaleMode;
                _inspector.CancelLineRequested -= OnCancelLine;
                _inspector.CancelAllRequested -= OnCancelAll;
                _inspector.CloseRequested -= OnClose;
                _inspector.MoveRequested -= OnMove;
                _inspector.DemolishRequested -= OnDemolish;
            }
        }

        /// <summary>
        /// The selected tile changed: the inspector follows it, and a tile that holds a decoration (and no building) while nothing is in progress
        /// is offered to the town dialog, then dropped (M1-06).
        /// </summary>
        private void OnSelectionChanged()
        {
            Refresh();
            if (_surveyDraft != null)
            {
                return;
            }

            GridCoordinate? tile = _world.Selection!.Selected;
            if (_disposed || !tile.HasValue || _city == null || !IsIdle() || !_city.TryGetDecorationAt(tile.Value.X, tile.Value.Y, out _))
            {
                return;
            }

            DecorationTapped?.Invoke(tile.Value);
            _world.Selection.ClearSelection();
        }

        /// <summary>Whether no other flow owns the tiles now: no placement, trip, route or road building in progress.</summary>
        private bool IsIdle()
        {
            return (_placement == null || _placement.Phase == PlacementPhase.Idle)
                && (_trips == null || _trips.Phase == TripPhase.Idle)
                && (_routes == null || _routes.Phase == RouteEditorPhase.Idle)
                && (_roads == null || _roads.Phase == RoadPhase.Idle || !_roads.IsBuildMode);
        }

        /// <summary>Move was pressed (M1-06): the inspector closes and the placement flow moves the building.</summary>
        private void OnMove(int buildingId)
        {
            if (_placement != null && _availability.IsAllowed)
            {
                _world.Selection!.ClearSelection();
                _placement.StartMove(buildingId);
            }
        }

        /// <summary>Demolish was pressed (M1-06): the town dialog asks, with the refund and the goods lost.</summary>
        private void OnDemolish(int buildingId)
        {
            if (_availability.IsAllowed)
            {
                DemolishAsked?.Invoke(buildingId);
            }
        }

        /// <summary>
        /// Shows the inspector for the building on the selected tile, or hides it: no city yet, a placement in progress, no tile, or a tile
        /// with no building (the content may also not know the building: the model is then null).
        /// </summary>
        private void Refresh()
        {
            if (_disposed || _inspector == null)
            {
                return;
            }

            BuildingInspectorModel? model = ModelForSelection();
            _inspector.Show(model);
            RefreshSurvey(model);
        }

        /// <summary>The model of the building on the selected tile, or null when nothing is to be shown.</summary>
        private BuildingInspectorModel? ModelForSelection()
        {
            GridCoordinate? tile = _world.Selection!.Selected;
            CityState? city = _city;
            if (city != null && IsIdle() && _surveyDraft != null && city.TryGetBuilding(_surveyOffice, out Building? office))
            {
                return BuildingInspectorModel.Create(_content, city, office, InspectorPending.From(office.Id, _sender.Pending), _availability);
            }

            _surveyDraft = null;
            if (city == null || !tile.HasValue || !IsIdle())
            {
                return null;
            }

            for (int index = 0; index < city.Buildings.Count; index++)
            {
                Building building = city.Buildings[index];
                if (building.X == tile.Value.X && building.Y == tile.Value.Y)
                {
                    return BuildingInspectorModel.Create(_content, city, building, InspectorPending.From(building.Id, _sender.Pending), _availability);
                }
            }

            return null;
        }

        /// <summary>Shows survey controls only at a completed office.</summary>
        private void RefreshSurvey(BuildingInspectorModel? model)
        {
            CityState? city = _city;
            SurveyDefinition? rules = _content.Map?.Survey;
            if (model == null || city == null || rules == null || !city.TryGetBuilding(model.BuildingId, out Building? office)
                || !office.IsBuilt || !_content.TryGetBuilding(office.TypeId, out BuildingDefinition? definition)
                || definition.Kind != BuildingKind.SurveyStation)
            {
                _survey?.Hide();
                return;
            }

            if (_survey == null && _inspector.Root?.Q<ScrollView>(BuildingInspector.ScrollName) is ScrollView scroll)
            {
                _survey = new SurveyQueueView(scroll.contentContainer, StartSurveyEdit, SaveSurvey, DiscardSurvey, MoveSurveyTile, RemoveSurveyTile);
            }

            int limit = rules.QueueLimits[office.Level - 1];
            string message = _surveyDraft != null ? (_surveyHint.Length == 0 ? Loc.Get("survey.pick") : _surveyHint)
                : office.Paused ? Loc.Get("survey.paused")
                : office.AssignedWorkers < rules.MinimumWorkers ? Loc.Format("survey.minimum", rules.MinimumWorkers)
                : city.Survey.Queue.Count > 0 && !SurveyRules.CanWorkTile(city, _content, city.Survey.Queue[0]) ? Loc.Get("survey.access")
                : string.Empty;
            bool pending = _sender.Pending.Any(entry => entry.Intent.Kind == CommandKind.SetSurvey);
            _survey?.Show(_surveyDraft ?? city.Survey.Queue, limit, (int)((long)city.Survey.WorkDone * 100 / rules.TileWork),
                _surveyDraft != null, _availability.IsAllowed && !pending, message);
        }

        /// <summary>Pins the office while the player edits its ordered tile selection.</summary>
        private void StartSurveyEdit()
        {
            if (_city == null || _inspector.Model == null)
            {
                return;
            }

            _surveyOffice = _inspector.Model.BuildingId;
            _surveyDraft = new List<SurveyTile>(_city.Survey.Queue);
            _surveyHint = string.Empty;
            Refresh();
        }

        /// <summary>Adds a tapped tile to the draft if it extends the planned frontier.</summary>
        private void OnSurveyTileTapped(GridCoordinate coordinate)
        {
            if (_surveyDraft == null || !IsIdle() || _city == null || !_city.TryGetBuilding(_surveyOffice, out Building? office))
            {
                return;
            }

            var tile = new SurveyTile(coordinate.X, coordinate.Y);
            if (_surveyDraft.Contains(tile))
            {
                return;
            }

            if (_surveyDraft.Count >= _content.Map!.Survey!.QueueLimits[office.Level - 1])
            {
                _surveyHint = Loc.Get("survey.full");
                Refresh();
                return;
            }

            var plan = new List<SurveyTile>(_surveyDraft) { tile };
            ApplySurveyDraft(plan, office, _city);
        }

        /// <summary>Moves a queued tile earlier while preserving a reachable frontier.</summary>
        private void MoveSurveyTile(int index)
        {
            if (_surveyDraft == null || index <= 0 || index >= _surveyDraft.Count || _city == null
                || !_city.TryGetBuilding(_surveyOffice, out Building? office))
            {
                return;
            }

            var plan = new List<SurveyTile>(_surveyDraft);
            (plan[index - 1], plan[index]) = (plan[index], plan[index - 1]);
            ApplySurveyDraft(plan, office, _city);
        }

        /// <summary>Removes the chosen tile and any later tiles that relied on it.</summary>
        private void RemoveSurveyTile(int index)
        {
            if (_surveyDraft == null || index < 0 || index >= _surveyDraft.Count || _city == null
                || !_city.TryGetBuilding(_surveyOffice, out Building? office))
            {
                return;
            }

            var plan = new List<SurveyTile>(_surveyDraft.Count - 1);
            for (int slot = 0; slot < _surveyDraft.Count; slot++)
            {
                if (slot != index)
                {
                    plan.Add(_surveyDraft[slot]);
                    if (!SurveyRules.ValidateQueue(_city, _content, office.Level, plan).IsOk)
                    {
                        plan.RemoveAt(plan.Count - 1);
                    }
                }
            }

            ApplySurveyDraft(plan, office, _city);
        }

        /// <summary>Keeps only a valid draft and shows a reason for a rejected change.</summary>
        private void ApplySurveyDraft(List<SurveyTile> plan, Building office, CityState city)
        {
            if (SurveyRules.ValidateQueue(city, _content, office.Level, plan).IsOk)
            {
                _surveyDraft = plan;
                _surveyHint = string.Empty;
            }
            else
            {
                _surveyHint = Loc.Get("survey.unavailable");
            }

            Refresh();
        }

        /// <summary>Sends the chosen order and returns to the office.</summary>
        private void SaveSurvey()
        {
            if (_surveyDraft == null || !_availability.IsAllowed || _city == null)
            {
                return;
            }

            RoadTileRequestDto[] tiles = _surveyDraft.Where(tile => !_city.Survey.Contains(tile.X, tile.Y))
                .Select(tile => new RoadTileRequestDto(tile.X, tile.Y)).ToArray();
            int buildingId = _surveyOffice;
            DiscardSurvey();
            Send(CommandIntent.SetSurvey(buildingId, tiles));
        }

        /// <summary>Leaves tile-picking mode and restores selection to the office.</summary>
        private void DiscardSurvey()
        {
            _surveyDraft = null;
            if (_city != null && _city.TryGetBuilding(_surveyOffice, out Building? office))
            {
                var officeTile = new GridCoordinate(office.X, office.Y);
                if (_world.Selection!.Selected != officeTile)
                {
                    _world.Selection.Tap(officeTile);
                }
            }

            Refresh();
        }

        /// <summary>− was pressed: the target one below the value on the screen.</summary>
        private void OnMinus()
        {
            SendWorkers(-1);
        }

        /// <summary>+ was pressed: the target one above the value on the screen.</summary>
        private void OnPlus()
        {
            SendWorkers(1);
        }

        /// <summary>Gives the sender the absolute worker target <paramref name="step"/> away from the value on the screen.</summary>
        private void SendWorkers(int step)
        {
            BuildingInspectorModel? model = _inspector.Model;
            if (model != null && _availability.IsAllowed)
            {
                Send(CommandIntent.AssignWorkers(model.BuildingId, model.WorkersTarget + step));
            }
        }

        /// <summary>Upgrade was pressed.</summary>
        private void OnUpgrade()
        {
            BuildingInspectorModel? model = _inspector.Model;
            if (model != null && _availability.IsAllowed)
            {
                Send(CommandIntent.UpgradeBuilding(model.BuildingId));
            }
        }

        /// <summary>Sends the selected building's local stock contribution.</summary>
        private void OnLocalUpgradeStock()
        {
            BuildingInspectorModel? model = _inspector.Model;
            if (model != null && model.CanSupplyUpgradeFromLocalStock && _availability.IsAllowed)
            {
                Send(CommandIntent.SupplyUpgradeFromLocalStock(model.BuildingId));
            }
        }

        /// <summary>Re-energize couriers was pressed: the command has no argument.</summary>
        private void OnReenergize()
        {
            if (_inspector.Model != null && _availability.IsAllowed)
            {
                Send(CommandIntent.ReenergizeCouriers());
            }
        }

        /// <summary>Pause or Resume was pressed: <paramref name="paused"/> true pauses the shown building, false resumes it (CR-0008 D23).</summary>
        private void OnPause(bool paused)
        {
            BuildingInspectorModel? model = _inspector.Model;
            if (model != null && _availability.IsAllowed)
            {
                Send(CommandIntent.SetPaused(model.BuildingId, paused));
            }
        }

        /// <summary>Sends the chosen sale mode for the Trading Post shown by the inspector.</summary>
        private void OnSaleMode(bool stockpile)
        {
            BuildingInspectorModel? model = _inspector.Model;
            if (model != null && _availability.IsAllowed)
            {
                Send(CommandIntent.SetStockpile(model.BuildingId, stockpile));
            }
        }

        /// <summary>The close button was pressed: the tile is dropped, which hides the screen.</summary>
        private void OnClose()
        {
            _surveyDraft = null;
            _world.Selection!.ClearSelection();
            Refresh();
        }

        /// <summary>Cancel on a delivery line: sends <c>cancel-delivery</c> for that line of the shown station's courier (CR-0008 D18).</summary>
        private void OnCancelLine(int slot, int lineId)
        {
            if (_inspector.Model != null && _availability.IsAllowed)
            {
                Send(CommandIntent.CancelDelivery(_inspector.Model.BuildingId, slot, lineId));
            }
        }

        /// <summary>Cancel all on a courier: sends <c>cancel-delivery</c> without a line, which cancels its lines and its route (CR-0008 D18).</summary>
        private void OnCancelAll(int slot)
        {
            if (_inspector.Model != null && _availability.IsAllowed)
            {
                Send(CommandIntent.CancelDelivery(_inspector.Model.BuildingId, slot, 0));
            }
        }

        /// <summary>
        /// Gives the sender an intent and does not wait for it: the pending list shows it, and the feedback shows how it ended (a toast). The
        /// sender never throws but for a cancelled token, which is the normal end when the game is closing.
        /// </summary>
        private void Send(CommandIntent intent)
        {
            _ = SendAsync(intent);
        }

        /// <summary>Waits for the sender and ignores a cancel; logs anything else, so an un-awaited task never hides a fault.</summary>
        private async Task SendAsync(CommandIntent intent)
        {
            try
            {
                await _sender.SendAsync(intent, _cancellationToken);
            }
            catch (OperationCanceledException)
            {
                // The game is closing: nothing to show.
            }
            catch (Exception exception)
            {
                ClientLog.Exception(exception);
            }
        }
    }
}
