#nullable enable
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// Everything that is stored about one city (<c>core-instructions/04-simulation-model.md</c>, sections 3 to 5, 16 and 17): its clock, era,
    /// purse, buildings (with their stores and projects), research, roads, trips (section 18), couriers and routes (section 19). Values derived from it and the content (workers, builders,
    /// reservations, limits, labor, unlocks, city totals) are never stored;
    /// <see cref="CityQueries"/> computes them. Only the engine changes a city, through <see cref="Rules.CityRules"/> and
    /// <see cref="Settlement.Simulator"/>. Every list is sorted, so iterating it is deterministic.
    /// </summary>
    public sealed class CityState
    {
        /// <summary>The buildings, sorted by id; ids and tiles are unique.</summary>
        private readonly List<Building> _buildings;
        /// <summary>The completed research nodes, sorted by id, each once.</summary>
        private readonly List<ResearchId> _completedResearch;
        /// <summary>The roads, sorted by tile (column, then row), one per tile, never on a building's tile.</summary>
        private readonly List<RoadTile> _roads;
        /// <summary>The trips under way, sorted by id; each between two buildings of the city.</summary>
        private readonly List<Trip> _trips;
        /// <summary>The couriers, sorted by (station, slot), each pair once; each of a building of the city.</summary>
        private readonly List<Courier> _couriers;
        /// <summary>The routes, sorted by (station, slot), each pair once; every stop at a building of the city.</summary>
        private readonly List<Route> _routes;
        /// <summary>The couriers' delivery lines, sorted by (station, slot, id): each courier's queue in the order it runs it.</summary>
        private readonly List<DeliveryLine> _lines;

        /// <summary>
        /// Restores a city with every value, for example from the database. The city takes the building objects over: the caller must not keep
        /// using them. The values must form a valid city; the checks below are those that need no content.
        /// </summary>
        /// <param name="clock">The city clock in seconds, at least 0.</param>
        /// <param name="era">The era number, at least 1.</param>
        /// <param name="nextBuildingId">The id the next placed building gets, above every building's id, at least 1.</param>
        /// <param name="purse">The coins in the purse (the currency, <c>04</c> section 16), at least 0.</param>
        /// <param name="buildings">The buildings, in any order: unique ids, one building per tile.</param>
        /// <param name="completedResearch">The completed research nodes, in any order, each at most once.</param>
        /// <param name="activeResearch">The running research, or null; never a completed node.</param>
        /// <param name="roads">The roads, in any order: one per tile, none on a building's tile; null for none.</param>
        /// <param name="trips">The trips under way, in any order: unique ids below <paramref name="nextTripId"/>, between buildings of the city; null for none.</param>
        /// <param name="nextTripId">The id the next trip gets, above every trip's id, at least 1.</param>
        /// <param name="couriers">
        /// The couriers, in any order: each (station, slot) once, of a building of the city; a walking one's route exists and has its stop; every
        /// load part from a building of the city; null for none. That a station is a courier station with one courier per worker needs the
        /// content (invariant 9, the property tests).
        /// </param>
        /// <param name="routes">The routes, in any order: each (station, slot) once, every stop at a building of the city; null for none.</param>
        /// <param name="deliveryLines">
        /// The couriers' delivery lines, in any order: unique ids below <paramref name="nextLineId"/>, each of a courier of the city that has
        /// no route, between buildings of the city; null for none.
        /// </param>
        /// <param name="nextLineId">The id the next delivery line gets, above every line's id, at least 1.</param>
        /// <param name="nextQueuedOrder">
        /// The order the next queued construction or upgrade gets (CR-0013), above every building's queued order, at least 1; queued orders are
        /// unique.
        /// </param>
        /// <param name="chronicle">The city's Chronicle (M1-04, <c>04</c> section 20); null for one no chapter of which has opened yet.</param>
        /// <param name="ownedDecorations">
        /// The decorations the city owns and has not placed, with how many of each (M1-04; M1-06 places them): each at least 1, each id once;
        /// null for none.
        /// </param>
        /// <param name="orders">The city's merchant orders and caravan (M1-05, <c>04</c> section 21); null for a closed board with seed 0.</param>
        /// <param name="placedDecorations">
        /// The decorations standing on the map (M1-06), in any order: one per tile, none on a building's or a road's tile; null for none.
        /// </param>
        /// <param name="survey">The discovered tiles and the active discovery queue, or null for a new city.</param>
        /// <param name="townName">The town's name (M1-06); null for a town its player has not named, which shows the content's default.</param>
        /// <param name="supplies">The hall pantry stock and coverage, or null for a new pantry.</param>
        /// <param name="charteredAt">The Charter completion second for a founding city, at or before the clock, or null until earned.</param>
        /// <param name="townHallTransformed">Whether the chartered city chose its permanent Town Hall form.</param>
        /// <param name="preparedResearch">The paid project waiting for the active research slot, if any.</param>
        /// <exception cref="ArgumentNullException">A list or a building is null.</exception>
        /// <exception cref="ArgumentException">The values don't form a valid city; the message says which rule they break.</exception>
        public CityState(
            long clock,
            int era,
            int nextBuildingId,
            long purse,
            IEnumerable<Building> buildings,
            IEnumerable<ResearchId> completedResearch,
            ActiveResearch? activeResearch,
            IEnumerable<RoadTile>? roads = null,
            IEnumerable<Trip>? trips = null,
            int nextTripId = 1,
            IEnumerable<Courier>? couriers = null,
            IEnumerable<Route>? routes = null,
            IEnumerable<DeliveryLine>? deliveryLines = null,
            int nextLineId = 1,
            int nextQueuedOrder = 1,
            ChronicleState? chronicle = null,
            IEnumerable<KeyValuePair<DecorationId, long>>? ownedDecorations = null,
            OrderBoard? orders = null,
            IEnumerable<PlacedDecoration>? placedDecorations = null,
            string? townName = null,
            SurveyState? survey = null,
            SupplyState? supplies = null,
            long? charteredAt = null,
            bool townHallTransformed = false,
            PreparedResearch? preparedResearch = null)
        {
            TownName = townName;
            Survey = survey ?? new SurveyState();
            Supplies = supplies ?? new SupplyState();
            Orders = orders ?? new OrderBoard();
            Chronicle = chronicle ?? new ChronicleState();
            _ownedDecorations = SortedDecorations(ownedDecorations ?? Array.Empty<KeyValuePair<DecorationId, long>>());
            OwnedDecorations = new ReadOnlyDictionary<DecorationId, long>(_ownedDecorations);
            if (clock < 0 || era < 1 || nextBuildingId < 1 || purse < 0 || nextTripId < 1 || nextLineId < 1 || nextQueuedOrder < 1)
            {
                throw new ArgumentException(
                    "The clock and the purse must not be negative, and the era, the next building, trip and line ids and the next queued order must be at least 1.");
            }

            if (charteredAt < 0 || charteredAt > clock || (townHallTransformed && !charteredAt.HasValue))
            {
                throw new ArgumentException("The Charter must be earned by the city clock before the Town Hall can be transformed.", nameof(charteredAt));
            }

            CharteredAt = charteredAt;
            TownHallTransformed = townHallTransformed;
            Clock = clock;
            Era = era;
            NextBuildingId = nextBuildingId;
            ActiveResearch = activeResearch;
            Purse = purse;

            _buildings = SortedBuildings(buildings, nextBuildingId);
            NextQueuedOrder = nextQueuedOrder;
            RequireQueuedOrders(_buildings, nextQueuedOrder);
            _completedResearch = SortedResearch(completedResearch, activeResearch);
            if (preparedResearch is not null && (activeResearch is null || activeResearch.Id == preparedResearch.Id
                || HasCompletedResearch(preparedResearch.Id)))
            {
                throw new ArgumentException("Prepared research must wait behind a different active node and must not be completed.", nameof(preparedResearch));
            }

            PreparedResearch = preparedResearch;
            _roads = SortedRoads(roads ?? Array.Empty<RoadTile>(), _buildings);
            _placed = SortedPlaced(placedDecorations ?? Array.Empty<PlacedDecoration>(), _buildings, _roads);
            NextTripId = nextTripId;
            _trips = SortedTrips(trips ?? Array.Empty<Trip>(), nextTripId);
            foreach (Trip trip in _trips)
            {
                if (IndexOfBuilding(trip.SourceId) < 0 || IndexOfBuilding(trip.TargetId) < 0)
                {
                    throw new ArgumentException(FormattableString.Invariant($"Trip {trip.Id} names a building the city doesn't have."), nameof(trips));
                }
            }

            _routes = SortedByStationAndSlot(routes ?? Array.Empty<Route>(), route => (route.StationId, route.Slot), nameof(routes));
            foreach (Route route in _routes)
            {
                RequireBuilding(route.StationId, nameof(routes));
                foreach (RouteStop stop in route.Stops)
                {
                    RequireBuilding(stop.BuildingId, nameof(routes));
                }
            }

            _couriers = SortedByStationAndSlot(couriers ?? Array.Empty<Courier>(), courier => (courier.StationId, courier.Slot), nameof(couriers));
            NextLineId = nextLineId;
            _lines = SortedLines(deliveryLines ?? Array.Empty<DeliveryLine>(), nextLineId);
            foreach (DeliveryLine line in _lines)
            {
                RequireBuilding(line.SourceId, nameof(deliveryLines));
                RequireBuilding(line.TargetId, nameof(deliveryLines));
                if (FindCourier(line.StationId, line.Slot) < 0 || TryGetRoute(line.StationId, line.Slot, out _))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"Delivery line {line.Id} names courier {line.StationId}/{line.Slot}, which the city doesn't have or which has a route."), nameof(deliveryLines));
                }
            }

            foreach (Courier courier in _couriers)
            {
                RequireBuilding(courier.StationId, nameof(couriers));
                foreach (CourierLoad load in courier.Loads)
                {
                    RequireBuilding(load.FromId, nameof(couriers));
                }

                bool onRoute = TryGetRoute(courier.StationId, courier.Slot, out Route? route) && courier.ToStop <= route.Stops.Count;
                bool onLines = route is null && FirstLineIndex(courier.StationId, courier.Slot) >= 0 && courier.ToStop <= DeliveryLine.ReturnLoadStop;
                bool toStop = courier.State == CourierState.Walking || (courier.State == CourierState.Blocked && courier.ToStop >= 1);
                if (toStop && !onRoute && !onLines)
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"Courier {courier.StationId}/{courier.Slot} walks to stop {courier.ToStop}, which neither its slot's route nor its first delivery line has."), nameof(couriers));
                }

                if (courier.State == CourierState.Blocked)
                {
                    // A blocked courier waits at a building of the city (M1-03).
                    RequireBuilding(courier.WaitsAt, nameof(couriers));
                }
            }

            Buildings = _buildings.AsReadOnly();
            CompletedResearch = _completedResearch.AsReadOnly();
            Roads = _roads.AsReadOnly();
            Trips = _trips.AsReadOnly();
            Couriers = _couriers.AsReadOnly();
            Routes = _routes.AsReadOnly();
            DeliveryLines = _lines.AsReadOnly();
            PlacedDecorations = _placed.AsReadOnly();
        }

        /// <summary>Stock reserved in the hall pantry for the city's upkeep.</summary>
        public SupplyState Supplies { get; private set; }

        /// <summary>The city's discovered tiles and survey queue.</summary>
        public SurveyState Survey { get; private set; }

        /// <summary>The city's progress through the Chronicle: chapter, completed goals, counters (M1-04, <c>04</c> section 20).</summary>
        public ChronicleState Chronicle { get; private set; }

        /// <summary>The city's merchant orders and caravan (M1-05, <c>04</c> section 21).</summary>
        public OrderBoard Orders { get; private set; }

        /// <summary>The owned decorations by id (ordinal order), each with its count, at least 1 (M1-04; M1-06 places them).</summary>
        private readonly SortedDictionary<DecorationId, long> _ownedDecorations;

        /// <summary>
        /// The decorations the city owns and has not placed, by id (ordinal order), each with how many: what goal rewards gave it (M1-04,
        /// <c>04</c> section 20; M1-06 places them, M1-05's caravans give more).
        /// </summary>
        public IReadOnlyDictionary<DecorationId, long> OwnedDecorations { get; }

        /// <summary>The decorations standing on the map, by tile: column, then row (M1-06).</summary>
        private readonly List<PlacedDecoration> _placed;

        /// <summary>The decorations standing on the map, by tile: column, then row (M1-06). Owned ones not placed are in <see cref="OwnedDecorations"/>.</summary>
        public IReadOnlyList<PlacedDecoration> PlacedDecorations { get; }

        /// <summary>Clear progression and restore starting stock while preserving identity sequences for stale requests.</summary>
        internal void Restart(StartingCityDefinition starter, long clockOriginUnixSec)
        {
            _buildings.Clear();
            _completedResearch.Clear();
            _roads.Clear();
            _trips.Clear();
            _couriers.Clear();
            _routes.Clear();
            _lines.Clear();
            _ownedDecorations.Clear();
            _placed.Clear();
            Survey = new SurveyState();
            Supplies = new SupplyState();
            TownName = null;
            ActiveResearch = null;
            CharteredAt = null;
            TownHallTransformed = false;
            Clock = 0;
            Era = starter.Era;
            Purse = starter.Purse;
            Chronicle = new ChronicleState();
            Orders = new OrderBoard(Orders.Seed, clockOriginUnixSec);
        }

        /// <summary>
        /// The town's name (M1-06 decision 9), or null while its player has not named it (the content's <c>townName.defaultName</c> shows).
        /// The engine never reads it: it is kept here so it is saved with the city.
        /// </summary>
        public string? TownName { get; private set; }

        /// <summary>Sets the town's name; <see cref="Rules.CityRules.NameTown"/> checks it first.</summary>
        /// <param name="name">The checked name.</param>
        internal void Rename(string name) => TownName = name;

        /// <summary>The game seconds since the town started. Only a confirmed restart resets it.</summary>
        public long Clock { get; private set; }

        /// <summary>The number of the era the city is in.</summary>
        public int Era { get; private set; }

        /// <summary>The id the next placed building gets. Ids are never reused.</summary>
        public int NextBuildingId { get; private set; }

        /// <summary>
        /// The coins in the city's purse: the currency, in no building and uncapped; every coin cost is paid from it at once and the coins a
        /// cycle makes go into it (<c>04</c> section 16).
        /// </summary>
        public long Purse { get; private set; }

        /// <summary>The buildings, in ascending id order (the order they were placed in).</summary>
        public IReadOnlyList<Building> Buildings { get; }

        /// <summary>The completed research nodes, in ordinal id order.</summary>
        public IReadOnlyList<ResearchId> CompletedResearch { get; }

        /// <summary>The city-clock second when the founding city earned its Charter, if earned.</summary>
        public long? CharteredAt { get; private set; }

        /// <summary>Whether the player chose the permanent form of the founding Town Hall.</summary>
        public bool TownHallTransformed { get; private set; }

        /// <summary>The research in the city's one research slot, or null when the slot is free.</summary>
        public ActiveResearch? ActiveResearch { get; private set; }

        /// <summary>The funded next project, which can accept supplies while the working slot is occupied.</summary>
        public PreparedResearch? PreparedResearch { get; private set; }

        /// <summary>The roads, by tile: column, then row (<c>04</c> section 17).</summary>
        public IReadOnlyList<RoadTile> Roads { get; }

        /// <summary>The trips under way, by id (<c>04</c> section 18); each keeps a worker busy until it arrives.</summary>
        public IReadOnlyList<Trip> Trips { get; }

        /// <summary>The id the next trip gets. Ids are never reused.</summary>
        public int NextTripId { get; private set; }

        /// <summary>The couriers, by station id, then slot (<c>04</c> section 19); the order at one second.</summary>
        public IReadOnlyList<Courier> Couriers { get; }

        /// <summary>The routes, by station id, then slot (<c>04</c> section 19).</summary>
        public IReadOnlyList<Route> Routes { get; }

        /// <summary>
        /// The couriers' delivery lines (<c>04</c> section 18), by station id, slot, then line id: each courier's queue in the order it runs it,
        /// the first of a courier being the one it runs now.
        /// </summary>
        public IReadOnlyList<DeliveryLine> DeliveryLines { get; }

        /// <summary>The id the next delivery line gets. Ids are never reused.</summary>
        public int NextLineId { get; private set; }

        /// <summary>
        /// The order the next queued construction or upgrade gets (CR-0013, <c>04</c> section 8). Orders are never reused, so the queue starts
        /// them by their order: the order they were made in.
        /// </summary>
        public int NextQueuedOrder { get; private set; }

        /// <summary>How many delivery lines the courier of a station's slot has queued.</summary>
        /// <param name="stationId">The courier station's building id.</param>
        /// <param name="slot">The slot.</param>
        /// <returns>The number of its lines, 0 for none.</returns>
        public int CountLines(int stationId, int slot)
        {
            int first = FirstLineIndex(stationId, slot);
            if (first < 0)
            {
                return 0;
            }

            int end = first;
            while (end < _lines.Count && _lines[end].StationId == stationId && _lines[end].Slot == slot)
            {
                end++;
            }

            return end - first;
        }

        /// <summary>Looks up the line the courier of a station's slot runs now: the first of its queue.</summary>
        /// <param name="stationId">The courier station's building id.</param>
        /// <param name="slot">The slot.</param>
        /// <param name="line">The line, when the courier has one.</param>
        /// <returns>True when the courier has a line.</returns>
        public bool TryGetFirstLine(int stationId, int slot, [NotNullWhen(true)] out DeliveryLine? line)
        {
            int index = FirstLineIndex(stationId, slot);
            line = index >= 0 ? _lines[index] : null;
            return line is not null;
        }

        /// <summary>The index in <see cref="DeliveryLines"/> of the first line of a station's slot, or -1 when it has none.</summary>
        internal int FirstLineIndex(int stationId, int slot)
        {
            for (int index = 0; index < _lines.Count; index++)
            {
                DeliveryLine line = _lines[index];
                if (line.StationId == stationId && line.Slot == slot)
                {
                    return index;
                }

                if (line.StationId > stationId || (line.StationId == stationId && line.Slot > slot))
                {
                    return -1;
                }
            }

            return -1;
        }

        /// <summary>The index in <see cref="DeliveryLines"/> of the line with the id, or -1 when the city has none.</summary>
        internal int IndexOfLine(int id)
        {
            for (int index = 0; index < _lines.Count; index++)
            {
                if (_lines[index].Id == id)
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>Adds a line with the next line id at the end of its courier's queue; the caller checks the courier and the queue limit.</summary>
        internal DeliveryLine AddLine(int stationId, int slot, int sourceId, int targetId, ItemId item, long quantity)
        {
            var line = new DeliveryLine(NextLineId, stationId, slot, sourceId, targetId, item, quantity);
            NextLineId = checked(NextLineId + 1);
            // The new id is the highest, so the line goes after every line of a lower or equal (station, slot).
            int at = 0;
            while (at < _lines.Count
                && (_lines[at].StationId < stationId || (_lines[at].StationId == stationId && _lines[at].Slot <= slot)))
            {
                at++;
            }

            _lines.Insert(at, line);
            return line;
        }

        /// <summary>Removes the line at <paramref name="index"/> in <see cref="DeliveryLines"/>: it ended or was cancelled.</summary>
        internal void RemoveLineAt(int index) => _lines.RemoveAt(index);

        /// <summary>Removes every line of a station's slot.</summary>
        internal void RemoveLinesOf(int stationId, int slot)
        {
            int first = FirstLineIndex(stationId, slot);
            while (first >= 0 && first < _lines.Count && _lines[first].StationId == stationId && _lines[first].Slot == slot)
            {
                _lines.RemoveAt(first);
            }
        }

        /// <summary>Looks up the route of a station's slot.</summary>
        /// <param name="stationId">The courier station's building id.</param>
        /// <param name="slot">The slot.</param>
        /// <param name="route">The route, when the slot has one.</param>
        /// <returns>True when the slot has a route.</returns>
        public bool TryGetRoute(int stationId, int slot, [NotNullWhen(true)] out Route? route)
        {
            int index = FindByStationAndSlot(_routes, stationId, slot, r => (r.StationId, r.Slot));
            route = index >= 0 ? _routes[index] : null;
            return route is not null;
        }

        /// <summary>The index in <see cref="Couriers"/> of the courier of a station's slot, or the bitwise complement of where it would go.</summary>
        internal int FindCourier(int stationId, int slot) => FindByStationAndSlot(_couriers, stationId, slot, c => (c.StationId, c.Slot));

        /// <summary>Adds a courier; the caller checks that its slot has none.</summary>
        internal void AddCourier(Courier courier)
        {
            int index = FindCourier(courier.StationId, courier.Slot);
            if (index >= 0)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Station {courier.StationId} already has a courier in slot {courier.Slot}."));
            }

            _couriers.Insert(~index, courier);
        }

        /// <summary>Removes the courier at <paramref name="index"/> in <see cref="Couriers"/>; the caller has given its load back.</summary>
        internal void RemoveCourierAt(int index) => _couriers.RemoveAt(index);

        /// <summary>Sets a slot's route: replaces the one it has, or adds it.</summary>
        internal void SetRoute(Route route)
        {
            int index = FindByStationAndSlot(_routes, route.StationId, route.Slot, r => (r.StationId, r.Slot));
            if (index >= 0)
            {
                _routes[index] = route;
            }
            else
            {
                _routes.Insert(~index, route);
            }
        }

        /// <summary>Clears a slot's route, if it has one.</summary>
        internal void ClearRoute(int stationId, int slot)
        {
            int index = FindByStationAndSlot(_routes, stationId, slot, r => (r.StationId, r.Slot));
            if (index >= 0)
            {
                _routes.RemoveAt(index);
            }
        }

        /// <summary>Whether the city has completed a research node.</summary>
        /// <param name="id">The research node.</param>
        /// <returns>True when the node is in <see cref="CompletedResearch"/>.</returns>
        public bool HasCompletedResearch(ResearchId id) => _completedResearch.BinarySearch(id) >= 0;

        /// <summary>Looks up a building by its id.</summary>
        /// <param name="id">The building id.</param>
        /// <param name="building">The building, when the city has one with that id.</param>
        /// <returns>True when the city has the building.</returns>
        public bool TryGetBuilding(int id, [NotNullWhen(true)] out Building? building)
        {
            int index = IndexOfBuilding(id);
            building = index >= 0 ? _buildings[index] : null;
            return building is not null;
        }

        /// <summary>The index in <see cref="Buildings"/> of the building with the id, or -1 when the city has none: a binary search, the list being sorted by id.</summary>
        internal int IndexOfBuilding(int id)
        {
            int low = 0;
            int high = _buildings.Count - 1;
            while (low <= high)
            {
                // Overflow-free midpoint; the list is sorted by id.
                int middle = low + ((high - low) / 2);
                int middleId = _buildings[middle].Id;
                if (middleId == id)
                {
                    return middle;
                }

                if (middleId < id)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return -1;
        }

        /// <summary>Looks up the road on a tile.</summary>
        /// <param name="x">The tile column.</param>
        /// <param name="y">The tile row.</param>
        /// <param name="road">The road, when the tile has one.</param>
        /// <returns>True when a road lies on the tile.</returns>
        public bool TryGetRoad(int x, int y, out RoadTile road)
        {
            int index = FindRoad(x, y);
            road = index >= 0 ? _roads[index] : default;
            return index >= 0;
        }

        /// <summary>Looks up the building standing on a tile, in any phase.</summary>
        /// <param name="x">The tile column.</param>
        /// <param name="y">The tile row.</param>
        /// <param name="building">The building, when the tile has one.</param>
        /// <returns>True when a building stands on the tile.</returns>
        public bool TryGetBuildingAt(int x, int y, [NotNullWhen(true)] out Building? building)
        {
            for (int index = 0; index < _buildings.Count; index++)
            {
                if (_buildings[index].X == x && _buildings[index].Y == y)
                {
                    building = _buildings[index];
                    return true;
                }
            }

            building = null;
            return false;
        }

        /// <summary>Looks up the decoration standing on a tile (M1-06).</summary>
        /// <param name="x">The tile column.</param>
        /// <param name="y">The tile row.</param>
        /// <param name="decoration">The decoration, when the tile has one.</param>
        /// <returns>True when a decoration stands on the tile.</returns>
        public bool TryGetDecorationAt(int x, int y, [NotNullWhen(true)] out PlacedDecoration? decoration)
        {
            int index = FindPlaced(x, y);
            decoration = index >= 0 ? _placed[index] : null;
            return decoration is not null;
        }

        /// <summary>Takes one owned decoration onto a free tile (M1-06). The caller checks that it is owned and the tile free.</summary>
        internal void PlaceDecoration(DecorationId decoration, int x, int y)
        {
            long count = _ownedDecorations[decoration];
            if (count == 1)
            {
                _ownedDecorations.Remove(decoration);
            }
            else
            {
                _ownedDecorations[decoration] = count - 1;
            }

            int index = FindPlaced(x, y);
            if (index >= 0)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"A decoration stands on ({x}, {y}) already; the caller must check it first."));
            }

            _placed.Insert(~index, new PlacedDecoration(decoration, x, y));
        }

        /// <summary>Takes the decoration on a tile back into the owned ones (M1-06). The caller checks that one stands there.</summary>
        internal DecorationId PutAwayDecoration(int x, int y)
        {
            int index = FindPlaced(x, y);
            DecorationId id = _placed[index].Id;
            _placed.RemoveAt(index);
            AddDecoration(id);
            return id;
        }

        /// <summary>Removes a building (M1-06, demolition). The caller has already removed what names it: trips, lines, routes, couriers.</summary>
        internal void RemoveBuilding(int id) => _buildings.RemoveAt(IndexOfBuilding(id));

        /// <summary>Empties the research slot without completing the research (M1-06, cancelling); what it took stays spent.</summary>
        internal void CancelResearch() => ActiveResearch = null;

        /// <summary>Discards the prepared project and its outstanding goods without changing the active slot.</summary>
        internal void CancelPreparedResearch() => PreparedResearch = null;

        /// <summary>The index of the decoration on the tile, or the bitwise complement of its insert point: a binary search by column, then row.</summary>
        private int FindPlaced(int x, int y)
        {
            int low = 0;
            int high = _placed.Count - 1;
            while (low <= high)
            {
                // Overflow-free midpoint; the list is sorted by tile.
                int middle = low + ((high - low) / 2);
                PlacedDecoration at = _placed[middle];
                int order = at.X != x ? at.X.CompareTo(x) : at.Y.CompareTo(y);
                if (order == 0)
                {
                    return middle;
                }

                if (order < 0)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return ~low;
        }

        /// <summary>Takes coins out of the purse. The caller checks the purse first; it never drops below 0.</summary>
        internal void PayFromPurse(long coins)
        {
            if (coins < 0 || coins > Purse)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"The purse can't pay {coins} with {Purse}; the caller must check it first."));
            }

            Purse = checked(Purse - coins);
        }

        /// <summary>Puts coins into the purse (a cycle's coin output); the purse has no limit.</summary>
        internal void AddToPurse(long coins)
        {
            if (coins < 0)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Coins put into the purse are at least 0, not {coins}."));
            }

            Purse = checked(Purse + coins);
        }

        /// <summary>Gives the city one more of a decoration (a goal's reward, M1-04).</summary>
        internal void AddDecoration(DecorationId decoration)
        {
            _ownedDecorations.TryGetValue(decoration, out long count);
            _ownedDecorations[decoration] = checked(count + 1);
        }

        /// <summary>The owned decorations sorted by id; throws for a count below 1 or an id given twice.</summary>
        private static SortedDictionary<DecorationId, long> SortedDecorations(IEnumerable<KeyValuePair<DecorationId, long>> decorations)
        {
            var sorted = new SortedDictionary<DecorationId, long>();
            foreach (KeyValuePair<DecorationId, long> decoration in decorations)
            {
                if (decoration.Value < 1 || sorted.ContainsKey(decoration.Key))
                {
                    throw new ArgumentException(
                        $"Owned decoration '{decoration.Key}' must have a count of at least 1 and be listed once.", nameof(decorations));
                }

                sorted.Add(decoration.Key, decoration.Value);
            }

            return sorted;
        }

        /// <summary>Places a new building with the next id; it is constructing from now until <paramref name="endsAt"/>.</summary>
        internal Building AddBuilding(BuildingTypeId typeId, int x, int y, long endsAt) =>
            Append(Building.StartConstruction(NextBuildingId, typeId, x, y, Clock, endsAt));

        /// <summary>Places a construction site with the next id: constructing without a timer until <paramref name="needs"/> are delivered.</summary>
        internal Building AddConstructionSite(BuildingTypeId typeId, int x, int y, IReadOnlyList<ItemQuantity> needs) =>
            Append(Building.StartConstructionSite(NextBuildingId, typeId, x, y, needs));

        /// <summary>Places a crew construction with the next id, waiting for workers and any material needs.</summary>
        internal Building AddCrewConstruction(BuildingTypeId typeId, int x, int y, long work, IReadOnlyList<ItemQuantity> needs) =>
            Append(Building.OrderCrewConstruction(NextBuildingId, typeId, x, y, Clock, work, needs));

        /// <summary>Places a construction in the builder queue with the next id and the next queued order (CR-0013).</summary>
        internal Building AddQueuedConstruction(BuildingTypeId typeId, int x, int y) =>
            Append(Building.Queue(NextBuildingId, typeId, x, y, TakeQueuedOrder()));

        /// <summary>Hands out the next queued order (CR-0013) and moves the counter on.</summary>
        internal int TakeQueuedOrder()
        {
            int order = NextQueuedOrder;
            NextQueuedOrder = checked(NextQueuedOrder + 1);
            return order;
        }

        /// <summary>
        /// Starts a trip with the next trip id, carrying its first load of <paramref name="quantity"/> with <paramref name="remaining"/> still in
        /// the source for later loads; ids only grow, so appending keeps the list sorted.
        /// </summary>
        internal Trip AddTrip(int sourceId, int targetId, ItemId item, long quantity, long arrivesAt, long remaining = 0)
        {
            var trip = new Trip(NextTripId, sourceId, targetId, item, quantity, Clock, arrivesAt, remaining);
            NextTripId = checked(NextTripId + 1);
            _trips.Add(trip);
            return trip;
        }

        /// <summary>Ends the trip at <paramref name="index"/> in <see cref="Trips"/>: it arrived, and the caller has delivered its goods.</summary>
        internal void RemoveTripAt(int index) => _trips.RemoveAt(index);

        /// <summary>
        /// Puts a level-1 road, or a bridge (M1-03), on an empty tile. The caller checks that the tile has neither a road nor a building, and
        /// that a bridge stands on water.
        /// </summary>
        internal void PlaceRoad(int x, int y, bool isBridge = false)
        {
            int index = FindRoad(x, y);
            if (index >= 0 || TryGetBuildingAt(x, y, out _))
            {
                throw new InvalidOperationException(FormattableString.Invariant($"The tile ({x}, {y}) is not empty; the caller must check it first."));
            }

            _roads.Insert(~index, new RoadTile(x, y, 1, isBridge));
        }

        /// <summary>Sets the level of the road on a tile. The caller checks that the tile has a road and that the content has the level.</summary>
        internal void SetRoadLevel(int x, int y, int level) => _roads[RequireRoad(x, y)] = new RoadTile(x, y, level);

        /// <summary>Takes the road off a tile. The caller checks that the tile has one.</summary>
        internal void RemoveRoad(int x, int y) => _roads.RemoveAt(RequireRoad(x, y));

        /// <summary>Fills the free research slot with a running timer from now. The caller checks that it is free.</summary>
        internal void StartResearch(ResearchId id, long duration, int baselineWorkers, int workers) =>
            StartResearchAt(id, Clock, duration, baselineWorkers, workers);

        /// <summary>Starts a funded research at a settlement event or at the city clock during a command.</summary>
        private void StartResearchAt(ResearchId id, long time, long duration, int baselineWorkers, int workers)
        {
            long end = checked(time + duration);
            ResearchWork? work = null;
            if (baselineWorkers > 0)
            {
                long total = checked(duration * baselineWorkers);
                work = new ResearchWork(time, total, total, workers);
            }

            FillResearchSlot(new ActiveResearch(id, time, work is null ? end : work.EndsAt, null, work));
        }

        /// <summary>Fills the free research slot with a research waiting for <paramref name="needs"/> at the science building.</summary>
        internal void StartResearchWaiting(ResearchId id, IReadOnlyList<ItemQuantity> needs) => FillResearchSlot(ActiveResearch.Waiting(id, needs));

        /// <summary>
        /// Completes the running research: the node joins <see cref="CompletedResearch"/> and the slot is free. Its effects are derived from
        /// the completed list (<see cref="CityQueries"/>), so they apply from this moment on.
        /// </summary>
        internal ResearchId CompleteResearch()
        {
            ActiveResearch running = ActiveResearch ?? throw new InvalidOperationException("No research is running.");
            int index = _completedResearch.BinarySearch(running.Id);

            // The constructor rejects a running node that is also completed, and CityRules.StartResearch never starts a completed one, so the
            // search misses and gives the insert point.
            _completedResearch.Insert(~index, running.Id);
            ActiveResearch = null;
            return running.Id;
        }

        /// <summary>Records the first completion of a Charter-granting node at its actual settlement second.</summary>
        internal void RecordCharter(long time) => CharteredAt ??= time;

        /// <summary>Stores the player's permanent form choice for the unique founding Town Hall.</summary>
        internal void TransformTownHall() => TownHallTransformed = true;

        /// <summary>Keeps the paid project separate until the active slot opens.</summary>
        internal void PrepareResearch(ResearchId id, IReadOnlyList<ItemQuantity> needs) =>
            PreparedResearch = new PreparedResearch(id, needs);

        /// <summary>Moves the prepared project into the free slot at the handoff second, keeping its outstanding goods.</summary>
        internal void PromotePreparedResearch(GameContent content, long time)
        {
            if (PreparedResearch is not { } prepared)
            {
                return;
            }

            if (prepared.Needs.Count > 0)
            {
                FillResearchSlot(new ActiveResearch(prepared.Id, null, null, prepared.Needs));
            }
            else
            {
                if (!content.TryGetResearch(prepared.Id, out ResearchDefinition? node)
                    || CityQueries.ScienceBuilding(this, content) is not { } science)
                {
                    throw new InvalidOperationException("Prepared research requires a matching node and a completed science building.");
                }

                StartResearchAt(prepared.Id, time, node.DurationSeconds, content.Rules.ResearchBaselineWorkers, science.AssignedWorkers);
            }

            PreparedResearch = null;
        }

        /// <summary>Puts a research into the free slot. The caller checks that it is free.</summary>
        private void FillResearchSlot(ActiveResearch research)
        {
            if (ActiveResearch != null)
            {
                throw new InvalidOperationException("The research slot is busy; the caller must check it first.");
            }

            ActiveResearch = research;
        }

        /// <summary>Gives the next building id to a new building and adds it; ids only grow, so appending keeps the list sorted.</summary>
        private Building Append(Building building)
        {
            NextBuildingId = checked(NextBuildingId + 1);
            _buildings.Add(building);
            return building;
        }

        /// <summary>Moves the clock forward to <paramref name="clock"/>. The clock never decreases (<c>04</c> invariant 7).</summary>
        internal void AdvanceClockTo(long clock)
        {
            if (clock < Clock)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"The clock can't move back from {Clock} to {clock}."));
            }

            Clock = clock;
        }

        /// <summary>
        /// The restoring constructor's buildings, checked and sorted by id: none null, every id below the next building id and unique, every tile
        /// used once.
        /// </summary>
        private static List<Building> SortedBuildings(IEnumerable<Building> buildings, int nextBuildingId)
        {
            if (buildings is null)
            {
                throw new ArgumentNullException(nameof(buildings));
            }

            var sorted = new List<Building>();
            var tiles = new HashSet<(int X, int Y)>();
            foreach (Building building in buildings)
            {
                if (building is null)
                {
                    throw new ArgumentNullException(nameof(buildings), "A building is null.");
                }

                if (building.Id >= nextBuildingId || !tiles.Add((building.X, building.Y)))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"Building {building.Id}: its id is not below the next building id, or its tile is taken."),
                        nameof(buildings));
                }

                sorted.Add(building);
            }

            sorted.Sort((left, right) => left.Id.CompareTo(right.Id));
            for (int index = 1; index < sorted.Count; index++)
            {
                if (sorted[index].Id == sorted[index - 1].Id)
                {
                    throw new ArgumentException(FormattableString.Invariant($"Building {sorted[index].Id} is listed twice."), nameof(buildings));
                }
            }

            return sorted;
        }

        /// <summary>Throws unless every queued order is below <paramref name="nextQueuedOrder"/> and no two buildings share one (CR-0013).</summary>
        private static void RequireQueuedOrders(List<Building> buildings, int nextQueuedOrder)
        {
            var orders = new HashSet<int>();
            foreach (Building building in buildings)
            {
                if (building.QueuedOrder > 0 && (building.QueuedOrder >= nextQueuedOrder || !orders.Add(building.QueuedOrder)))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"Building {building.Id}: its queued order {building.QueuedOrder} is not below the next queued order, or is taken."),
                        nameof(buildings));
                }
            }
        }

        /// <summary>The index of the road on a tile in <see cref="_roads"/>, or the bitwise complement of where it would go (binary search by tile).</summary>
        private int FindRoad(int x, int y)
        {
            int low = 0;
            int high = _roads.Count - 1;
            while (low <= high)
            {
                // Overflow-free midpoint; the list is sorted by tile.
                int middle = low + ((high - low) / 2);
                RoadTile road = _roads[middle];
                int order = road.X != x ? road.X.CompareTo(x) : road.Y.CompareTo(y);
                if (order == 0)
                {
                    return middle;
                }

                if (order < 0)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return ~low;
        }

        /// <summary>The index of the road on a tile; throws when the tile has none (the caller's check is missing).</summary>
        private int RequireRoad(int x, int y)
        {
            int index = FindRoad(x, y);
            return index >= 0
                ? index
                : throw new InvalidOperationException(FormattableString.Invariant($"The tile ({x}, {y}) has no road; the caller must check it first."));
        }

        /// <summary>The restoring constructor's roads, checked and sorted by tile: one per tile, none on a building's tile.</summary>
        private static List<RoadTile> SortedRoads(IEnumerable<RoadTile> roads, List<Building> buildings)
        {
            var sorted = new List<RoadTile>(roads);
            sorted.Sort(RoadTile.CompareTiles);
            var buildingTiles = new HashSet<(int X, int Y)>();
            foreach (Building building in buildings)
            {
                buildingTiles.Add((building.X, building.Y));
            }

            for (int index = 0; index < sorted.Count; index++)
            {
                RoadTile road = sorted[index];
                bool isRepeated = index > 0 && RoadTile.CompareTiles(road, sorted[index - 1]) == 0;
                if (isRepeated || buildingTiles.Contains((road.X, road.Y)))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"The road at ({road.X}, {road.Y}) shares its tile with another road or a building."), nameof(roads));
                }
            }

            return sorted;
        }

        /// <summary>The placed decorations sorted by tile; throws for two on one tile or one on a building's or a road's tile.</summary>
        private static List<PlacedDecoration> SortedPlaced(IEnumerable<PlacedDecoration> placed, List<Building> buildings, List<RoadTile> roads)
        {
            var sorted = new List<PlacedDecoration>(placed);
            sorted.Sort(PlacedDecoration.CompareTiles);
            var taken = new HashSet<(int X, int Y)>();
            foreach (Building building in buildings)
            {
                taken.Add((building.X, building.Y));
            }

            foreach (RoadTile road in roads)
            {
                taken.Add((road.X, road.Y));
            }

            for (int index = 0; index < sorted.Count; index++)
            {
                PlacedDecoration decoration = sorted[index];
                bool isRepeated = index > 0 && PlacedDecoration.CompareTiles(decoration, sorted[index - 1]) == 0;
                if (isRepeated || taken.Contains((decoration.X, decoration.Y)))
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"The decoration at ({decoration.X}, {decoration.Y}) shares its tile."), nameof(placed));
                }
            }

            return sorted;
        }

        /// <summary>Throws when the city has no building with the id (a restored courier or route names one).</summary>
        private void RequireBuilding(int id, string parameter)
        {
            if (IndexOfBuilding(id) < 0)
            {
                throw new ArgumentException(FormattableString.Invariant($"A courier or route names building {id}, which the city doesn't have."), parameter);
            }
        }

        /// <summary>The restoring constructor's couriers or routes, checked and sorted by (station, slot): none null, each pair once.</summary>
        private static List<T> SortedByStationAndSlot<T>(IEnumerable<T> values, Func<T, (int Station, int Slot)> key, string parameter)
            where T : class
        {
            var sorted = new List<T>();
            foreach (T value in values)
            {
                sorted.Add(value ?? throw new ArgumentNullException(parameter, "An entry of the list is null."));
            }

            sorted.Sort((left, right) => key(left).CompareTo(key(right)));
            for (int index = 1; index < sorted.Count; index++)
            {
                if (key(sorted[index]) == key(sorted[index - 1]))
                {
                    throw new ArgumentException(FormattableString.Invariant($"Station {key(sorted[index]).Station}, slot {key(sorted[index]).Slot} is listed twice."), parameter);
                }
            }

            return sorted;
        }

        /// <summary>The index of a station's slot in a list sorted by (station, slot), or the bitwise complement of where it would go.</summary>
        private static int FindByStationAndSlot<T>(List<T> list, int stationId, int slot, Func<T, (int Station, int Slot)> key)
        {
            int low = 0;
            int high = list.Count - 1;
            while (low <= high)
            {
                // Overflow-free midpoint; the list is sorted by (station, slot).
                int middle = low + ((high - low) / 2);
                int order = key(list[middle]).CompareTo((stationId, slot));
                if (order == 0)
                {
                    return middle;
                }

                if (order < 0)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return ~low;
        }

        /// <summary>The restoring constructor's trips, checked and sorted by id: none null, every id unique and below the next trip id.</summary>
        private static List<Trip> SortedTrips(IEnumerable<Trip> trips, int nextTripId)
        {
            var sorted = new List<Trip>();
            foreach (Trip trip in trips)
            {
                sorted.Add(trip ?? throw new ArgumentNullException(nameof(trips), "A trip in the list is null."));
            }

            sorted.Sort((left, right) => left.Id.CompareTo(right.Id));
            for (int index = 0; index < sorted.Count; index++)
            {
                if (sorted[index].Id >= nextTripId || (index > 0 && sorted[index].Id == sorted[index - 1].Id))
                {
                    throw new ArgumentException(FormattableString.Invariant($"Trip {sorted[index].Id}: listed twice or not below the next trip id {nextTripId}."), nameof(trips));
                }
            }

            return sorted;
        }

        /// <summary>The restoring constructor's delivery lines, checked and sorted by (station, slot, id): none null, every id unique and below the next line id.</summary>
        private static List<DeliveryLine> SortedLines(IEnumerable<DeliveryLine> lines, int nextLineId)
        {
            var sorted = new List<DeliveryLine>();
            foreach (DeliveryLine line in lines)
            {
                sorted.Add(line ?? throw new ArgumentNullException(nameof(lines), "A delivery line in the list is null."));
            }

            sorted.Sort((left, right) => (left.StationId, left.Slot, left.Id).CompareTo((right.StationId, right.Slot, right.Id)));
            var ids = new List<int>(sorted.Count);
            for (int index = 0; index < sorted.Count; index++)
            {
                ids.Add(sorted[index].Id);
            }

            ids.Sort();
            for (int index = 0; index < ids.Count; index++)
            {
                if (ids[index] >= nextLineId || (index > 0 && ids[index] == ids[index - 1]))
                {
                    throw new ArgumentException(FormattableString.Invariant($"Delivery line {ids[index]}: listed twice or not below the next line id {nextLineId}."), nameof(lines));
                }
            }

            return sorted;
        }

        /// <summary>The restoring constructor's completed research, checked and sorted: each node once, and not also the running one.</summary>
        private static List<ResearchId> SortedResearch(IEnumerable<ResearchId> completedResearch, ActiveResearch? activeResearch)
        {
            if (completedResearch is null)
            {
                throw new ArgumentNullException(nameof(completedResearch));
            }

            var sorted = new List<ResearchId>(completedResearch);
            sorted.Sort();
            for (int index = 0; index < sorted.Count; index++)
            {
                bool isRepeated = index > 0 && sorted[index] == sorted[index - 1];
                bool isActive = activeResearch != null && sorted[index] == activeResearch.Id;
                if (isRepeated || isActive)
                {
                    throw new ArgumentException(
                        FormattableString.Invariant($"Research {sorted[index]}: completed twice, or both completed and running."),
                        nameof(completedResearch));
                }
            }

            return sorted;
        }
    }
}
