#nullable enable

using System;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Feedback;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Build
{
    /// <summary>
    /// The placement flow without a screen (M0-46): pick a card, pick a tile, confirm, wait for the server. It holds which type and tile are
    /// picked, a hint for every tile of the grid from the latest city and the picked type (free, occupied, blocked or closed, M1-03), the words of the bar, and what each ending does:
    /// a success ends the flow, a failure keeps the card, drops the tile and keeps the error to show; while a command is on its way the picks are frozen. An occupied tile
    /// (red) can be picked, so the bar can say why, but it cannot be confirmed: nothing is sent for a tile the player was told is taken. That is
    /// a courtesy, not the rule: the server checks every command again (<c>09</c> UX rules). The model subtracts nothing and never creates a
    /// building; <see cref="TryConfirm"/> only makes the <see cref="CommandIntent"/> that the caller gives the <see cref="CommandSender"/>.
    /// While the connection does not allow a command (<see cref="SetCommandAvailability"/>, M0-55) Place is off and <see cref="HintText"/> gives the
    /// reason; the picks stay, so the player can go on choosing a tile and place when the connection is back.
    /// Two more modes (M1-06): <see cref="StartMove"/> moves a finished building (its type is the ghost and its site rules the tiles, Place
    /// sends <c>move-building</c>, the cost line says "Free"), and <see cref="StartDecoration"/> places an owned decoration (grass or soil
    /// only, Place sends <c>place-decoration</c>). A placed decoration takes its tile in every mode.
    /// </summary>
    public sealed class PlacementFlowModel
    {
        /// <summary>The content the building names come from.</summary>
        private readonly GameContent _content;

        /// <summary>The grid whose tiles are hinted.</summary>
        private readonly CityGrid _grid;

        /// <summary>The hints of the latest city, one per tile, row by row.</summary>
        private TileHint[] _hints;

        /// <summary>The hints of the city before; swapped with <see cref="_hints"/> on each update so a second without a change allocates nothing.</summary>
        private TileHint[] _scratch;

        /// <summary>The intent that was confirmed and has not ended; null when none is.</summary>
        private CommandIntent? _sending;

        /// <summary>The city of the last <see cref="Update"/>, so a new pick can make its hints again; null before the first.</summary>
        private CityState? _city;

        /// <summary>Whether a command may be sent now; allowed until <see cref="SetCommandAvailability"/> says otherwise.</summary>
        private CommandAvailability _availability = CommandAvailability.Allowed;

        /// <summary>Creates a flow with nothing picked, over a grid whose tiles are all free until <see cref="Update"/> says otherwise.</summary>
        /// <param name="content">The content that names the building types.</param>
        /// <param name="grid">The grid of the city.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public PlacementFlowModel(GameContent content, CityGrid grid)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _hints = new TileHint[grid.Width * grid.Height];
            _scratch = new TileHint[grid.Width * grid.Height];
        }

        /// <summary>Raised after anything the screen shows changed: the phase, the type, the tile, the hints or the error.</summary>
        public event Action? Changed;

        /// <summary>Raised when the flow ended by itself or by <see cref="Cancel"/>: the card and the tile should be dropped by whoever holds them.</summary>
        public event Action? Ended;

        /// <summary>The type picked, or null when none is.</summary>
        public BuildingTypeId? TypeId { get; private set; }

        /// <summary>The building being moved (M1-06), or null when the flow places a new building or a decoration.</summary>
        public int? MovingBuildingId { get; private set; }

        /// <summary>The decoration being placed (M1-06), or null when the flow places or moves a building.</summary>
        public DecorationId? Decoration { get; private set; }

        /// <summary>The cost line of the bar: "Free" for a move or a decoration (M1-06); empty for a new building.</summary>
        public string CostText => MovingBuildingId.HasValue || Decoration.HasValue ? Loc.Get("build.free") : string.Empty;

        /// <summary>The tile picked, or null when none is.</summary>
        public GridCoordinate? Tile { get; private set; }

        /// <summary>The words of the last failure (<see cref="FeedbackMessages"/>'s sentence for its code, never the code or the server's text), or empty; cleared by the next pick, confirm or cancel.</summary>
        public string ErrorText { get; private set; } = string.Empty;

        /// <summary>Where the player is.</summary>
        public PlacementPhase Phase
        {
            get
            {
                if (_sending != null)
                {
                    return PlacementPhase.Sending;
                }

                if (!TypeId.HasValue && !Decoration.HasValue)
                {
                    return PlacementPhase.Idle;
                }

                return Tile.HasValue ? PlacementPhase.Confirming : PlacementPhase.PickingTile;
            }
        }

        /// <summary>Whether the ground should show the hints: a card is picked, or a command is on its way.</summary>
        public bool ShowsHints => Phase != PlacementPhase.Idle;

        /// <summary>
        /// Whether <see cref="TryConfirm"/> can succeed: a type and a free tile are picked, nothing is on its way and the connection allows a
        /// command. A tile the hints do not show free (occupied, blocked or closed) cannot be confirmed; if a snapshot occupies the picked tile, this turns false at once.
        /// </summary>
        public bool CanConfirm => Phase == PlacementPhase.Confirming && _availability.IsAllowed && HintAt(Tile!.Value) == TileHint.Free;

        /// <summary>Whether <see cref="Cancel"/> does anything: a command that was sent cannot be taken back.</summary>
        public bool CanCancel => Phase != PlacementPhase.Idle && Phase != PlacementPhase.Sending;

        /// <summary>The hint of every tile, row by row (<c>y * width + x</c>). The array is reused: read it, don't keep it.</summary>
        public TileHint[] Hints => _hints;

        /// <summary>The hint of one tile of the grid; <see cref="TileHint.Free"/> for a tile outside it.</summary>
        public TileHint HintAt(GridCoordinate tile)
        {
            return _grid.Contains(tile) ? _hints[tile.Y * _grid.Width + tile.X] : TileHint.Free;
        }

        /// <summary>The line above the buttons: what to do next, or what is happening.</summary>
        public string PromptText
        {
            get
            {
                string name = NameOfType();
                if (MovingBuildingId.HasValue)
                {
                    return MovePrompt(name);
                }

                if (Decoration.HasValue)
                {
                    return DecorationPrompt();
                }

                switch (Phase)
                {
                    case PlacementPhase.PickingTile:
                        return Loc.Format("placement.pick_tile", name);
                    case PlacementPhase.Confirming:
                        return Loc.Format("placement.confirm", name, Tile!.Value.ToString());
                    case PlacementPhase.Sending:
                        return Loc.Format("placement.sending", name, SendingTile().ToString());
                    default:
                        return string.Empty;
                }
            }
        }

        /// <summary>The prompt of a move (M1-06), by phase.</summary>
        /// <param name="name">The moving building's type name.</param>
        private string MovePrompt(string name)
        {
            switch (Phase)
            {
                case PlacementPhase.PickingTile:
                    return Loc.Format("placement.move_pick", name);
                case PlacementPhase.Confirming:
                    return Loc.Format("placement.move_confirm", name, Tile!.Value.ToString());
                default:
                    return Loc.Format("placement.move_sending", name);
            }
        }

        /// <summary>The prompt of a decoration's placement (M1-06), by phase.</summary>
        private string DecorationPrompt()
        {
            string name = Loc.DecorationName(_content, Decoration!.Value);
            switch (Phase)
            {
                case PlacementPhase.PickingTile:
                    return Loc.Format("placement.deco_pick", name);
                case PlacementPhase.Confirming:
                    return Loc.Format("placement.deco_confirm", name, Tile!.Value.ToString());
                default:
                    return Loc.Format("placement.deco_sending", name, SendingTile().ToString());
            }
        }

        /// <summary>
        /// A warning about the pick, or empty: the connection's reason while no command may be sent, else that the picked tile is occupied in the
        /// displayed city. While it is shown <see cref="CanConfirm"/> is false.
        /// </summary>
        public string HintText
        {
            get
            {
                if (Phase == PlacementPhase.Confirming && !_availability.IsAllowed)
                {
                    return _availability.Reason;
                }

                if (Phase != PlacementPhase.Confirming)
                {
                    return string.Empty;
                }

                // Keep server validation order internally, but never identify a closed tile by its refusal.
                if (_city != null && Tile is GridCoordinate tile && _grid.Contains(tile) && !CityQueries.IsLandOpen(_city, _content, tile.X, tile.Y))
                {
                    return SentenceOf(ApiErrorCodes.LandClosed);
                }

                switch (HintAt(Tile!.Value))
                {
                    case TileHint.Occupied:
                        return Loc.Get("placement.tile_occupied");
                    case TileHint.Closed:
                        return SentenceOf(ApiErrorCodes.LandClosed);
                    case TileHint.Blocked:
                        return SentenceOf(BlockedCodeAt(Tile.Value));
                    default:
                        return string.Empty;
                }
            }
        }

        /// <summary>
        /// Sets the picked type (from the build menu's selection); null clears it, and with it the tile and the error. Does nothing when the
        /// type is the one already picked, and while a command is on its way: what was confirmed stays what it was until it ends. A new type
        /// ends a move or a decoration's placement.
        /// </summary>
        public void SetType(BuildingTypeId? typeId)
        {
            if (_sending != null || (TypeId == typeId && !MovingBuildingId.HasValue && !Decoration.HasValue))
            {
                return;
            }

            TypeId = typeId;
            MovingBuildingId = null;
            Decoration = null;
            ErrorText = string.Empty;
            if (!typeId.HasValue)
            {
                Tile = null;
            }

            if (_city != null)
            {
                MakeHints(_city);
            }

            Changed?.Invoke();
        }

        /// <summary>
        /// Starts moving the building <paramref name="buildingId"/> (M1-06, from the inspector): its type is the ghost and rules the tiles, its own
        /// tile counts as taken. Does nothing while a command is on its way, before the first <see cref="Update"/>, and for a building the city
        /// doesn't have or one that is not finished or is upgrading (the server would refuse it as busy).
        /// </summary>
        /// <param name="buildingId">The building's id.</param>
        public void StartMove(int buildingId)
        {
            if (_sending != null || _city == null || !_city.TryGetBuilding(buildingId, out Building? building)
                || !building.IsBuilt || building.Phase == BuildingPhase.Upgrading)
            {
                return;
            }

            TypeId = building.TypeId;
            MovingBuildingId = buildingId;
            Decoration = null;
            Tile = null;
            ErrorText = string.Empty;
            MakeHints(_city);
            Changed?.Invoke();
        }

        /// <summary>
        /// Starts placing an owned decoration (M1-06, from the decorations tab): only grass or soil on open land is free. Does nothing while a
        /// command is on its way.
        /// </summary>
        /// <param name="decoration">The decoration's id.</param>
        public void StartDecoration(DecorationId decoration)
        {
            if (_sending != null)
            {
                return;
            }

            TypeId = null;
            MovingBuildingId = null;
            Decoration = decoration;
            Tile = null;
            ErrorText = string.Empty;
            if (_city != null)
            {
                MakeHints(_city);
            }

            Changed?.Invoke();
        }

        /// <summary>
        /// Sets the picked tile (from the ground's selection); null clears it. Does nothing when it is the one already picked, and while a
        /// command is on its way.
        /// </summary>
        public void SetTile(GridCoordinate? tile)
        {
            if (_sending != null || Tile == tile)
            {
                return;
            }

            Tile = tile;
            ErrorText = string.Empty;
            Changed?.Invoke();
        }

        /// <summary>
        /// The connection changed (M0-55): Place follows whether a command may be sent. Raises <see cref="Changed"/> when the availability differs.
        /// A command already on its way is not touched.
        /// </summary>
        /// <param name="availability">Whether a command may be sent now.</param>
        public void SetCommandAvailability(CommandAvailability availability)
        {
            if (_availability.Equals(availability))
            {
                return;
            }

            _availability = availability;
            Changed?.Invoke();
        }

        /// <summary>
        /// Makes the hints for <paramref name="city"/> (<see cref="MakeHints"/>): a tile with a building of any phase or a road is occupied,
        /// and for a picked type a tile it can never use is blocked and one under mist closed; the others are free. Raises
        /// <see cref="Changed"/> only when a hint differs.
        /// </summary>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> is null.</exception>
        public void Update(CityState city)
        {
            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            _city = city;
            if (MakeHints(city))
            {
                Changed?.Invoke();
            }
        }

        /// <summary>
        /// Makes the hints for <paramref name="city"/> and the picked type, in the server's order of checks (<c>CityRules.PlaceBuilding</c>):
        /// a tile the type can never use is blocked, then a tile under mist is closed, then a tile with a building or road is occupied; with no
        /// type picked only buildings and roads mark tiles (M1-03).
        /// </summary>
        /// <param name="city">The displayed city.</param>
        /// <returns>Whether a hint differs from before.</returns>
        private bool MakeHints(CityState city)
        {
            Array.Clear(_scratch, 0, _scratch.Length);
            for (int index = 0; index < city.Buildings.Count; index++)
            {
                Building building = city.Buildings[index];
                if (_grid.Contains(new GridCoordinate(building.X, building.Y)))
                {
                    _scratch[building.Y * _grid.Width + building.X] = TileHint.Occupied;
                }
            }

            for (int index = 0; index < city.Roads.Count; index++)
            {
                RoadTile road = city.Roads[index];
                if (_grid.Contains(new GridCoordinate(road.X, road.Y)))
                {
                    _scratch[road.Y * _grid.Width + road.X] = TileHint.Occupied;
                }
            }

            for (int index = 0; index < city.PlacedDecorations.Count; index++)
            {
                PlacedDecoration placed = city.PlacedDecorations[index];
                if (_grid.Contains(new GridCoordinate(placed.X, placed.Y)))
                {
                    _scratch[placed.Y * _grid.Width + placed.X] = TileHint.Occupied;
                }
            }

            BuildingDefinition? definition = null;
            if (TypeId.HasValue)
            {
                _content.TryGetBuilding(TypeId.Value, out definition);
            }

            if (Decoration.HasValue)
            {
                MakeDecorationHints(city);
            }
            else if (definition != null)
            {
                for (int y = 0; y < _grid.Height; y++)
                {
                    for (int x = 0; x < _grid.Width; x++)
                    {
                        if (CityQueries.SiteError(_content, definition, x, y).HasValue)
                        {
                            _scratch[y * _grid.Width + x] = TileHint.Blocked;
                        }
                        else if (!CityQueries.IsLandOpen(city, _content, x, y))
                        {
                            _scratch[y * _grid.Width + x] = TileHint.Closed;
                        }
                    }
                }
            }

            bool changed = false;
            for (int index = 0; !changed && index < _hints.Length; index++)
            {
                changed = _hints[index] != _scratch[index];
            }

            if (!changed)
            {
                return false;
            }

            TileHint[] old = _hints;
            _hints = _scratch;
            _scratch = old;
            return true;
        }

        /// <summary>Marks the tiles a decoration can't use (M1-06, <c>DecorationRules.PlaceDecoration</c>): not grass or soil is blocked, mist closed.</summary>
        /// <param name="city">The displayed city.</param>
        private void MakeDecorationHints(CityState city)
        {
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    Terrain terrain = _content.TerrainAt(x, y);
                    if (terrain != Terrain.Grass && terrain != Terrain.Soil)
                    {
                        _scratch[y * _grid.Width + x] = TileHint.Blocked;
                    }
                    else if (!CityQueries.IsLandOpen(city, _content, x, y))
                    {
                        _scratch[y * _grid.Width + x] = TileHint.Closed;
                    }
                }
            }
        }

        /// <summary>The code the server would refuse the picked type on the blocked tile <paramref name="tile"/> with: the terrain or the unmet site.</summary>
        /// <param name="tile">A tile the hints mark blocked.</param>
        /// <returns>The <see cref="ApiErrorCodes"/> code.</returns>
        private string BlockedCodeAt(GridCoordinate tile)
        {
            if (!TypeId.HasValue || !_content.TryGetBuilding(TypeId.Value, out BuildingDefinition? definition))
            {
                return ApiErrorCodes.TerrainBlocked;
            }

            switch (CityQueries.SiteError(_content, definition, tile.X, tile.Y))
            {
                case MutationErrorCode.NeedsForest:
                    return ApiErrorCodes.NeedsForest;
                case MutationErrorCode.NeedsRock:
                    return ApiErrorCodes.NeedsRock;
                case MutationErrorCode.NeedsFertileSoil:
                    return ApiErrorCodes.NeedsFertileSoil;
                default:
                    return ApiErrorCodes.TerrainBlocked;
            }
        }

        /// <summary>The player's sentence for a server code (<see cref="FeedbackMessages"/>), the same words a refusal would show.</summary>
        /// <param name="code">An <see cref="ApiErrorCodes"/> code.</param>
        /// <returns>The sentence.</returns>
        private static string SentenceOf(string code)
        {
            return FeedbackMessages.TryGetErrorMessage(code, out string message) ? message : code;
        }

        /// <summary>
        /// The player pressed Place. Starts the command: the flow is <see cref="PlacementPhase.Sending"/> until <see cref="Succeeded"/> or
        /// <see cref="Failed"/>.
        /// </summary>
        /// <param name="intent">What to give the command sender, or null when <see cref="CanConfirm"/> is false.</param>
        /// <returns>True when there is an intent to send.</returns>
        public bool TryConfirm(out CommandIntent? intent)
        {
            if (!CanConfirm)
            {
                intent = null;
                return false;
            }

            GridCoordinate tile = Tile!.Value;
            if (MovingBuildingId.HasValue)
            {
                intent = _sending = CommandIntent.MoveBuilding(MovingBuildingId.Value, tile.X, tile.Y);
            }
            else if (Decoration.HasValue)
            {
                intent = _sending = CommandIntent.PlaceDecoration(Decoration.Value.Value, tile.X, tile.Y);
            }
            else
            {
                intent = _sending = CommandIntent.PlaceBuilding(TypeId!.Value.Value, tile.X, tile.Y);
            }

            ErrorText = string.Empty;
            Changed?.Invoke();
            return true;
        }

        /// <summary>The server accepted the command: the building comes with the snapshot, and the flow ends.</summary>
        public void Succeeded()
        {
            if (_sending == null)
            {
                return;
            }

            End();
        }

        /// <summary>
        /// The command did not take effect: the card stays picked, the tile is dropped, and <see cref="ErrorText"/> says why, so the player can
        /// try another tile.
        /// </summary>
        /// <param name="error">Why it failed.</param>
        /// <exception cref="ArgumentNullException"><paramref name="error"/> is null.</exception>
        public void Failed(ApiError error)
        {
            if (error == null)
            {
                throw new ArgumentNullException(nameof(error));
            }

            if (_sending == null)
            {
                return;
            }

            _sending = null;
            Tile = null;
            ErrorText = FeedbackMessages.ForError(error);
            Changed?.Invoke();
        }

        /// <summary>The player cancelled: the card, the tile and the error are dropped. Does nothing while a command is on its way, or when no card is picked.</summary>
        public void Cancel()
        {
            if (CanCancel)
            {
                End();
            }
        }

        /// <summary>Drops everything and tells the holders of the card and the tile.</summary>
        private void End()
        {
            _sending = null;
            TypeId = null;
            MovingBuildingId = null;
            Decoration = null;
            Tile = null;
            ErrorText = string.Empty;
            Changed?.Invoke();
            Ended?.Invoke();
        }

        /// <summary>The name of the picked type from the content, or its id when the content has none.</summary>
        private string NameOfType()
        {
            if (!TypeId.HasValue)
            {
                return string.Empty;
            }

            return Loc.BuildingName(_content, TypeId.Value);
        }

        /// <summary>The tile of the command on its way.</summary>
        private GridCoordinate SendingTile()
        {
            return new GridCoordinate(_sending!.X, _sending.Y);
        }
    }
}
