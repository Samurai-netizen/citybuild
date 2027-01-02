using CityBuilder.Application.Cities;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;

namespace CityBuilder.Infrastructure.Persistence.Mapping;

/// <summary>
/// Maps a <see cref="CityAggregate"/> to its rows and back, explicitly and without a database (<c>core-instructions/06-data-model.md</c>,
/// EF Core conventions). Only the engine's own state is stored; reserved outputs, stall reasons, workers provided and free, builders busy,
/// effective limits, totals and labor are derived from it after load. A building's nullable columns are null exactly when its phase doesn't
/// use them (<see cref="ToBuildingRow"/>); a construction site and a research waiting for goods have no times and need rows (CR-0008). Loading rows that break a rule of the engine or of this mapping throws, so a broken row is never
/// settled.
/// </summary>
public static class CityMapping
{
    /// <summary>The <c>phase</c> text of <see cref="BuildingPhase.Constructing"/>, as the API spells it (<c>05</c>).</summary>
    private const string _constructing = "Constructing";

    /// <summary>The <c>phase</c> text of <see cref="BuildingPhase.Upgrading"/>.</summary>
    private const string _upgrading = "Upgrading";

    /// <summary>The <c>phase</c> text of <see cref="BuildingPhase.Idle"/>.</summary>
    private const string _idle = "Idle";

    /// <summary>The <c>phase</c> text of <see cref="BuildingPhase.Queued"/> (CR-0013).</summary>
    private const string _queued = "Queued";

    /// <summary>The <c>phase</c> text of <see cref="BuildingPhase.Producing"/>.</summary>
    private const string _producing = "Producing";

    /// <summary>The stored spelling of a take action (CR-0008), as the API writes it.</summary>
    private const string _take = "take";

    /// <summary>The stored spelling of a put action (CR-0008), as the API writes it.</summary>
    private const string _put = "put";

    /// <summary>The <c>city_roads.kind</c> of a road (M1-03).</summary>
    private const string _roadKind = "road";

    /// <summary>The <c>city_roads.kind</c> of a bridge (M1-03).</summary>
    private const string _bridgeKind = "bridge";

    /// <summary>The <c>city_orders.slot</c> of the caravan in town (M1-05); the board's slots are 0 or more.</summary>
    private const short _caravanSlot = -1;

    /// <summary>
    /// The city's rows as they are now. The <c>cities</c> row carries the aggregate's <see cref="CityAggregate.StateVersion"/>; its wall
    /// times (<c>created_at</c>, <c>updated_at</c>) are left at their default for the repository to set. Store rows exist only for the goods
    /// a store holds now (the engine drops a good at 0; the repository keeps an emptied row at 0), need rows only for what is still missing,
    /// road rows only for the tiles that have a road, trip rows only for the trips under way.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <returns>The rows, children in the engine's order (buildings, trips and research by id, goods by id, roads by column, then row).</returns>
    /// <exception cref="InvalidOperationException">A completed research has no completion clock (the city was advanced around
    /// <see cref="CityAggregate.Advance"/>).</exception>
    /// <exception cref="OverflowException">A value doesn't fit its column (<c>smallint</c>).</exception>
    public static CityRows ToRows(CityAggregate city)
    {
        ArgumentNullException.ThrowIfNull(city);

        CityState state = city.State;
        ActiveResearch? active = state.ActiveResearch;
        var cityRow = new CityRow
        {
            Id = city.CityId,
            PlayerId = city.PlayerId,
            Era = checked((short)state.Era),
            ClockSeconds = state.Clock,
            LastSettledUnix = city.LastSettledUnixSec,
            LastSeenUnix = city.LastSeenUnixSec,
            NextBuildingId = state.NextBuildingId,
            Purse = state.Purse,
            NextTripId = state.NextTripId,
            NextLineId = state.NextLineId,
            NextQueuedOrder = state.NextQueuedOrder,
            ChronicleChapter = checked((short)state.Chronicle.OpenChapter),
            OrdersFulfilled = state.Chronicle.OrdersFulfilled,
            CaravansFulfilled = state.Chronicle.CaravansFulfilled,
            TownNamed = state.Chronicle.TownNamed,
            TownName = state.TownName,
            OrderSeed = state.Orders.Seed,
            ClockOriginUnix = state.Orders.ClockOriginUnixSec,
            OrdersOpen = state.Orders.IsOpen,
            NextOrderNumber = state.Orders.NextOrderNumber,
            NextCaravanAt = state.Orders.NextCaravanAt,
            CaravansArrived = state.Orders.CaravansArrived,
            ResearchId = active?.Id.Value,
            ResearchStartedAt = active?.StartedAt,
            ResearchEndsAt = active?.EndsAt,
            ResearchSegmentStartedAt = active?.Work?.SegmentStartedAt,
            ResearchTotalWork = active?.Work?.Total,
            ResearchRemainingWork = active?.Work?.Remaining,
            ResearchWorkers = active?.Work?.Workers,
            ResearchLegacyUntil = active?.LegacyUntil,
            ResearchSpeedPermille = active?.Work?.SpeedPermille ?? IntegerMath.PermilleScale,
            ResearchRemainingFraction = active?.Work?.RemainingFraction ?? 0,
            FoundingState = FoundingStateMapping.Write(state),
            StateVersion = city.StateVersion,
            ContentVersion = city.ContentVersion,
            Survey = SurveyMapping.Write(state.Survey),
        };

        var buildings = state.Buildings.Select(building => ToBuildingRow(city.CityId, building)).ToList();
        var stores = state.Buildings
            .SelectMany(building => building.Store.Select(stock => new CityStoreRow
            {
                CityId = city.CityId,
                BuildingId = building.Id,
                ItemId = stock.Key.Value,
                Quantity = stock.Value,
            }))
            .ToList();
        var projectNeeds = state.Buildings
            .SelectMany(building => building.Needs.Select(need => new CityProjectNeedRow
            {
                CityId = city.CityId,
                BuildingId = building.Id,
                ItemId = need.Key.Value,
                Quantity = need.Value,
            }))
            .ToList();
        var researchNeeds = (active?.Needs ?? new Dictionary<ItemId, long>())
            .Select(need => new CityResearchNeedRow { CityId = city.CityId, ItemId = need.Key.Value, Quantity = need.Value })
            .ToList();
        var trips = state.Trips
            .Select(trip => new CityTripRow
            {
                CityId = city.CityId,
                TripId = trip.Id,
                SourceId = trip.SourceId,
                TargetId = trip.TargetId,
                ItemId = trip.Item.Value,
                Quantity = trip.Quantity,
                DepartedAt = trip.DepartedAt,
                ArrivesAt = trip.ArrivesAt,
                Remaining = trip.Remaining,
                Leg = trip.Leg.ToString(),
            })
            .ToList();
        var deliveryLines = state.DeliveryLines
            .Select(line => new CityDeliveryLineRow
            {
                CityId = city.CityId,
                LineId = line.Id,
                StationId = line.StationId,
                Slot = checked((short)line.Slot),
                SourceId = line.SourceId,
                TargetId = line.TargetId,
                ItemId = line.Item.Value,
                Quantity = line.Quantity,
            })
            .ToList();
        var research = state.CompletedResearch
            .Select(id => new CityResearchRow { CityId = city.CityId, ResearchId = id.Value, CompletedAt = CompletedAt(city, id) })
            .ToList();
        var roads = state.Roads
            .Select(road => new CityRoadRow
            {
                CityId = city.CityId,
                X = checked((short)road.X),
                Y = checked((short)road.Y),
                Level = checked((short)road.Level),
                Kind = road.IsBridge ? _bridgeKind : _roadKind,
            })
            .ToList();

        var couriers = state.Couriers
            .Select(courier => new CityCourierRow
            {
                CityId = city.CityId,
                StationId = courier.StationId,
                Slot = checked((short)courier.Slot),
                State = courier.State.ToString(),
                ToStop = checked((short)courier.ToStop),
                DepartedAt = courier.DepartedAt,
                ArrivesAt = courier.ArrivesAt,
                StaminaSeconds = courier.Stamina,
                WaitsAt = courier.State == CourierState.Blocked ? courier.WaitsAt : null,
                WalkFromId = courier.WalkFromId > 0 ? courier.WalkFromId : null,
            })
            .ToList();
        var courierLoads = state.Couriers
            .SelectMany(courier => courier.Loads.Select(part => new CityCourierLoadRow
            {
                CityId = city.CityId,
                StationId = courier.StationId,
                Slot = checked((short)courier.Slot),
                ItemId = part.Item.Value,
                FromBuildingId = part.FromId,
                Quantity = part.Quantity,
            }))
            .ToList();
        var routeActions = state.Routes
            .SelectMany(route => route.Stops.SelectMany((stop, stopIndex) => stop.Actions.Select((action, actionIndex) => new CityRouteActionRow
            {
                CityId = city.CityId,
                StationId = route.StationId,
                Slot = checked((short)route.Slot),
                StopIndex = checked((short)stopIndex),
                ActionIndex = checked((short)actionIndex),
                BuildingId = stop.BuildingId,
                Kind = action.Kind == RouteActionKind.Take ? _take : _put,
                ItemId = action.Item.Value,
                Amount = action.Amount.ToString(),
            })))
            .ToList();

        ChronicleState chronicle = state.Chronicle;
        var goals = chronicle.Goals
            .Select(goal => new CityGoalRow { CityId = city.CityId, GoalId = goal.Id.Value, CompletedAt = goal.CompletedAt, ClaimedAt = goal.ClaimedAt })
            .ToList();
        // The baseline is a copy of the produced counters when a chapter opened, and they never go down, so every baseline item has a counter.
        var counters = chronicle.Produced
            .Select(produced => new CityChronicleCounterRow
            {
                CityId = city.CityId,
                ItemId = produced.Key.Value,
                Produced = produced.Value,
                Baseline = chronicle.Baseline.TryGetValue(produced.Key, out long baseline) ? baseline : 0,
            })
            .ToList();
        if (chronicle.Baseline.Keys.Any(item => !chronicle.Produced.ContainsKey(item)))
        {
            throw new InvalidOperationException($"The Chronicle of city {city.CityId} has a baseline for an item it never produced.");
        }

        var decorations = state.OwnedDecorations
            .Select(decoration => new CityDecorationRow { CityId = city.CityId, DecorationId = decoration.Key.Value, Count = decoration.Value })
            .ToList();

        (List<CityOrderRow> orders, List<CityOrderGoodRow> orderGoods) = ToOrderRows(city.CityId, state.Orders);
        var placed = state.PlacedDecorations
            .Select(decoration => new CityPlacedDecorationRow
            {
                CityId = city.CityId,
                X = checked((short)decoration.X),
                Y = checked((short)decoration.Y),
                DecorationId = decoration.Id.Value,
            })
            .ToList();

        return new CityRows(
            cityRow, buildings, stores, projectNeeds, research, researchNeeds, roads, trips, couriers, courierLoads, routeActions, deliveryLines,
            goals, counters, decorations, orders, orderGoods, placed);
    }

    /// <summary>The city the rows describe, with its engine state built from them.</summary>
    /// <param name="rows">The city's rows; every child row belongs to the city row.</param>
    /// <returns>The city.</returns>
    /// <exception cref="InvalidOperationException">A row breaks a rule of the engine or of this mapping; the message names the row.</exception>
    public static CityAggregate ToAggregate(CityRows rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        CityRow city = rows.City;
        RequireOwnRows(rows);
        try
        {
            ILookup<int, CityStoreRow> stores = rows.Stores.ToLookup(row => row.BuildingId);
            ILookup<int, CityProjectNeedRow> needs = rows.ProjectNeeds.ToLookup(row => row.BuildingId);
            RequireKnownBuildings(rows);
            FoundingStateMapping.Data? founding = FoundingStateMapping.Read(city.FoundingState);
            var state = new CityState(
                city.ClockSeconds,
                city.Era,
                city.NextBuildingId,
                city.Purse,
                rows.Buildings.Select(row => ToBuilding(row, stores[row.BuildingId], needs[row.BuildingId])),
                rows.Research.Select(row => new ResearchId(row.ResearchId)),
                ToActiveResearch(city, rows.ResearchNeeds),
                rows.Roads.Select(ToRoad),
                rows.Trips.Select(row => new Trip(
                    row.TripId, row.SourceId, row.TargetId, new ItemId(row.ItemId), row.Quantity, row.DepartedAt, row.ArrivesAt, row.Remaining, ToLeg(row))),
                city.NextTripId,
                ToCouriers(rows),
                ToRoutes(rows),
                rows.DeliveryLines.Select(row => new DeliveryLine(
                    row.LineId, row.StationId, row.Slot, row.SourceId, row.TargetId, new ItemId(row.ItemId), row.Quantity)),
                city.NextLineId,
                city.NextQueuedOrder,
                ToChronicle(rows, founding),
                rows.Decorations.Select(row => new KeyValuePair<DecorationId, long>(new DecorationId(row.DecorationId), row.Count)),
                ToOrderBoard(rows),
                rows.PlacedDecorations.Select(row => new PlacedDecoration(new DecorationId(row.DecorationId), row.X, row.Y)),
                city.TownName,
                SurveyMapping.Read(city.Survey),
                founding?.Supplies?.ToSupplyState(),
                founding?.CharteredAt,
                founding?.TownHallTransformed ?? false,
                founding?.Prepared?.ToPreparedResearch());
            IEnumerable<KeyValuePair<ResearchId, long>> completedAt =
                rows.Research.Select(row => new KeyValuePair<ResearchId, long>(new ResearchId(row.ResearchId), row.CompletedAt));

            return new CityAggregate(
                city.Id, city.PlayerId, state, completedAt, city.LastSettledUnix, city.StateVersion, city.ContentVersion, city.LastSeenUnix);
        }
        catch (ArgumentException exception)
        {
            throw new InvalidOperationException($"The stored city {city.Id} is not valid: {exception.Message}", exception);
        }
    }

    /// <summary>
    /// The building's row. Its nullable columns are null exactly when the phase doesn't use them, where the engine keeps 0: Constructing
    /// uses the start and the end, except a construction site (no timer yet, CR-0008), which uses neither; Upgrading the start, the end and the
    /// target level; Idle and Queued none; Producing the start, the cycle labor, the labor remaining and the segment start, and the end unless the cycle
    /// is frozen (no workers). A cycle can start at clock 0, so 0 is a real value, never a stand-in for null. Its store and needs are rows of
    /// their own. A queued order (CR-0013) goes into <c>queued_order</c>, null for a building without one.
    /// </summary>
    /// <param name="cityId">The city's id.</param>
    /// <param name="building">The building.</param>
    /// <returns>The row.</returns>
    private static CityBuildingRow ToBuildingRow(Guid cityId, Building building)
    {
        BuildingPhase phase = building.Phase;
        bool producing = phase == BuildingPhase.Producing;
        return new CityBuildingRow
        {
            CityId = cityId,
            BuildingId = building.Id,
            TypeId = building.TypeId.Value,
            X = checked((short)building.X),
            Y = checked((short)building.Y),
            Level = checked((short)building.Level),
            AssignedWorkers = checked((short)building.AssignedWorkers),
            Phase = PhaseText(phase),
            PhaseStartedAt = phase is BuildingPhase.Idle or BuildingPhase.Queued
                || (building.IsConstructionSite && building.ConstructionWorkRemaining == 0) ? null : building.PhaseStartedAt,
            PhaseEndsAt = building.PhaseEndsAt,
            TargetLevel = phase == BuildingPhase.Upgrading ? checked((short)building.TargetLevel) : null,
            CycleLabor = producing ? building.CycleLabor : null,
            LaborRemaining = producing ? building.LaborRemaining : null,
            SegmentStartedAt = producing ? building.SegmentStartedAt : null,
            ConstructionWorkers = building.ConstructionWorkers,
            ConstructionWorkRemaining = building.ConstructionWorkRemaining,
            ConstructionSegmentStartedAt = building.ConstructionSegmentStartedAt,
            ConstructionUnderShortage = building.ConstructionUnderShortage,
            CycleSpeedPermille = building.CycleSpeedPermille,
            LaborRemainingFraction = building.LaborRemainingFraction,
            Paused = building.Paused,
            Stockpile = building.Stockpile,
            QueuedOrder = building.QueuedOrder > 0 ? building.QueuedOrder : null,
        };
    }

    /// <summary>
    /// The building of a row with its store and need rows, after checking that each nullable column is null exactly when the phase doesn't
    /// use it (<see cref="ToBuildingRow"/>; a building constructing without a start is a site, which the engine requires to have needs); the
    /// engine's constructor checks the rest.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="store">The building's <c>city_stores</c> rows; a row at 0 is no stock.</param>
    /// <param name="needs">The building's <c>city_project_needs</c> rows.</param>
    /// <returns>The building.</returns>
    /// <exception cref="ArgumentException">The row breaks a rule; the message names the building.</exception>
    private static Building ToBuilding(CityBuildingRow row, IEnumerable<CityStoreRow> store, IEnumerable<CityProjectNeedRow> needs)
    {
        BuildingPhase phase = ParsePhase(row);
        bool producing = phase == BuildingPhase.Producing;
        bool site = phase == BuildingPhase.Constructing && !row.PhaseStartedAt.HasValue && !row.PhaseEndsAt.HasValue;
        bool endRequired = (phase is BuildingPhase.Constructing or BuildingPhase.Upgrading)
            && !site && row.ConstructionWorkRemaining == 0;
        bool columnsMatchPhase =
            row.PhaseStartedAt.HasValue == (phase is not (BuildingPhase.Idle or BuildingPhase.Queued) && !site)
            && (row.PhaseEndsAt.HasValue || !endRequired)
            && (!row.PhaseEndsAt.HasValue || phase is not (BuildingPhase.Idle or BuildingPhase.Queued))
            && row.TargetLevel.HasValue == (phase == BuildingPhase.Upgrading)
            && row.CycleLabor.HasValue == producing
            && row.LaborRemaining.HasValue == producing
            && row.SegmentStartedAt.HasValue == producing;
        if (!columnsMatchPhase)
        {
            throw new ArgumentException($"Building {row.BuildingId}: a nullable column is set or null against its phase {row.Phase}.");
        }

        return new Building(
            row.BuildingId,
            new BuildingTypeId(row.TypeId),
            row.X,
            row.Y,
            row.Level,
            row.AssignedWorkers,
            phase,
            row.PhaseStartedAt ?? 0,
            row.PhaseEndsAt,
            row.TargetLevel ?? 0,
            row.CycleLabor ?? 0,
            row.LaborRemaining ?? 0,
            row.SegmentStartedAt ?? 0,
            store.Where(stock => stock.Quantity > 0).Select(stock => new KeyValuePair<ItemId, long>(new ItemId(stock.ItemId), stock.Quantity)),
            needs.Select(need => new KeyValuePair<ItemId, long>(new ItemId(need.ItemId), need.Quantity)),
            row.Paused,
            row.QueuedOrder ?? 0,
            row.Stockpile,
            row.ConstructionWorkers,
            row.ConstructionWorkRemaining,
            row.ConstructionSegmentStartedAt,
            row.ConstructionUnderShortage,
            row.CycleSpeedPermille,
            row.LaborRemainingFraction);
    }

    /// <summary>
    /// Restores an empty, delivery-waiting, fixed-timer or staffed research slot from the city and need rows.
    /// </summary>
    /// <param name="city">The row.</param>
    /// <param name="needs">The <c>city_research_needs</c> rows.</param>
    /// <returns>The running research, or <see langword="null"/> when the research slot is free.</returns>
    /// <exception cref="ArgumentException">The columns and rows fit none of the three, or the engine rejects the values.</exception>
    private static ActiveResearch? ToActiveResearch(CityRow city, IReadOnlyList<CityResearchNeedRow> needs)
    {
        bool hasLabor = city.ResearchSegmentStartedAt.HasValue || city.ResearchTotalWork.HasValue
            || city.ResearchRemainingWork.HasValue || city.ResearchWorkers.HasValue;
        if (city.ResearchId is null)
        {
            if (city.ResearchStartedAt.HasValue || city.ResearchEndsAt.HasValue || hasLabor || city.ResearchLegacyUntil.HasValue || needs.Count > 0)
            {
                throw new ArgumentException("An empty research slot cannot have timing, labor or need rows.");
            }

            return null;
        }

        ResearchWork? work = hasLabor ? new ResearchWork(
            city.ResearchSegmentStartedAt ?? throw new ArgumentException("Research labor needs a segment start."),
            city.ResearchTotalWork ?? throw new ArgumentException("Research labor needs a total."),
            city.ResearchRemainingWork ?? throw new ArgumentException("Research labor needs a remaining balance."),
            city.ResearchWorkers ?? throw new ArgumentException("Research labor needs a worker count."),
            city.ResearchSpeedPermille,
            city.ResearchRemainingFraction) : null;
        if (work?.SegmentStartedAt > city.ClockSeconds || city.ResearchLegacyUntil < city.ClockSeconds)
        {
            throw new ArgumentException("The city clock must be within the research segment or at most its pending cutover.");
        }

        return new ActiveResearch(
            new ResearchId(city.ResearchId),
            city.ResearchStartedAt,
            city.ResearchEndsAt,
            needs.Select(need => new KeyValuePair<ItemId, long>(new ItemId(need.ItemId), need.Quantity)),
            work,
            city.ResearchLegacyUntil);
    }

    /// <summary>The <c>phase</c> text of a phase.</summary>
    /// <param name="phase">The phase.</param>
    /// <returns>Its text.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The phase is not defined.</exception>
    private static string PhaseText(BuildingPhase phase) => phase switch
    {
        BuildingPhase.Constructing => _constructing,
        BuildingPhase.Upgrading => _upgrading,
        BuildingPhase.Idle => _idle,
        BuildingPhase.Producing => _producing,
        BuildingPhase.Queued => _queued,
        _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, "Not a defined building phase."),
    };

    /// <summary>The phase a row's <c>phase</c> text names, compared exactly.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The phase.</returns>
    /// <exception cref="ArgumentException">The text names no phase.</exception>
    private static BuildingPhase ParsePhase(CityBuildingRow row) => row.Phase switch
    {
        _constructing => BuildingPhase.Constructing,
        _upgrading => BuildingPhase.Upgrading,
        _idle => BuildingPhase.Idle,
        _producing => BuildingPhase.Producing,
        _queued => BuildingPhase.Queued,
        _ => throw new ArgumentException($"Building {row.BuildingId}: the phase '{row.Phase}' is not one of the defined phases."),
    };

    /// <summary>The completion clock of a completed research.</summary>
    /// <param name="city">The city.</param>
    /// <param name="id">A research the city completed.</param>
    /// <returns>The city-clock second it completed.</returns>
    /// <exception cref="InvalidOperationException">The aggregate has no clock for it.</exception>
    private static long CompletedAt(CityAggregate city, ResearchId id) =>
        city.ResearchCompletedAt.TryGetValue(id, out long completedAt)
            ? completedAt
            : throw new InvalidOperationException(
                $"City {city.CityId}: research {id} completed without a completion clock; advance a city only through CityAggregate.Advance.");

    /// <summary>The couriers of the rows, each with its load parts; a state the engine doesn't name fails the load.</summary>
    /// <param name="rows">The city's rows.</param>
    /// <returns>The couriers.</returns>
    /// <exception cref="ArgumentException">A row's state is not a courier state, or its values form no courier.</exception>
    private static IEnumerable<Courier> ToCouriers(CityRows rows)
    {
        ILookup<(int Station, short Slot), CityCourierLoadRow> loads = rows.CourierLoads.ToLookup(row => (row.StationId, row.Slot));
        if (rows.CourierLoads.Any(load => !rows.Couriers.Any(courier => courier.StationId == load.StationId && courier.Slot == load.Slot)))
        {
            throw new ArgumentException("A courier load row names a courier the city doesn't have.");
        }

        return rows.Couriers.Select(row => new Courier(
            row.StationId,
            row.Slot,
            row.State switch
            {
                nameof(CourierState.AtStation) => CourierState.AtStation,
                nameof(CourierState.Walking) => CourierState.Walking,
                nameof(CourierState.Returning) => CourierState.Returning,
                nameof(CourierState.Resting) => CourierState.Resting,
                nameof(CourierState.Blocked) => CourierState.Blocked,
                _ => throw new ArgumentException($"Courier {row.StationId}/{row.Slot} has the state '{row.State}', which no courier has."),
            },
            row.ToStop,
            row.DepartedAt,
            row.ArrivesAt,
            row.StaminaSeconds,
            loads[(row.StationId, row.Slot)].Select(load => new CourierLoad(new ItemId(load.ItemId), load.FromBuildingId, load.Quantity)),
            row.WaitsAt ?? 0,
            row.WalkFromId ?? 0));
    }

    /// <summary>
    /// The routes of the rows: per (station, slot) the actions in order of stop, then action, both counted from 0 without a gap; every action
    /// of one stop names the same building; the kind is <c>take</c> or <c>put</c> and the amount an amount's text (<c>05</c> → Amounts).
    /// </summary>
    /// <param name="rows">The city's rows.</param>
    /// <returns>The routes.</returns>
    /// <exception cref="ArgumentException">The rows form no route.</exception>
    private static List<Route> ToRoutes(CityRows rows)
    {
        var routes = new List<Route>();
        foreach (var slot in rows.RouteActions.GroupBy(row => (row.StationId, row.Slot)).OrderBy(group => group.Key))
        {
            var stops = new List<RouteStop>();
            foreach (var stop in slot.GroupBy(row => row.StopIndex).OrderBy(group => group.Key))
            {
                CityRouteActionRow[] actions = [.. stop.OrderBy(row => row.ActionIndex)];
                bool ordered = stop.Key == stops.Count && actions.Select((row, index) => row.ActionIndex == index).All(fits => fits);
                if (!ordered || actions.Any(row => row.BuildingId != actions[0].BuildingId))
                {
                    throw new ArgumentException(
                        $"Route {slot.Key.StationId}/{slot.Key.Slot}, stop {stop.Key}: its stops and actions are not counted from 0 without a gap, or its actions name two buildings.");
                }

                stops.Add(new RouteStop(actions[0].BuildingId, actions.Select(ToAction)));
            }

            routes.Add(new Route(slot.Key.StationId, slot.Key.Slot, stops));
        }

        return routes;
    }

    /// <summary>One route action of its row.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The action.</returns>
    /// <exception cref="ArgumentException">The kind is not <c>take</c> or <c>put</c>, or the amount is no amount.</exception>
    private static RouteAction ToAction(CityRouteActionRow row)
    {
        RouteActionKind kind = row.Kind switch
        {
            _take => RouteActionKind.Take,
            _put => RouteActionKind.Put,
            _ => throw new ArgumentException($"Route action kind '{row.Kind}' is neither {_take} nor {_put}."),
        };
        return Amount.TryParse(row.Amount, out Amount? amount)
            ? new RouteAction(kind, new ItemId(row.ItemId), amount)
            : throw new ArgumentException($"Route action amount '{row.Amount}' is no amount.");
    }

    /// <summary>Checks that every store and need row belongs to a building of the city (the foreign key's rule, checked again on load).</summary>
    /// <param name="rows">The city's rows.</param>
    /// <exception cref="ArgumentException">A store or need row names a building the city doesn't have.</exception>
    private static void RequireKnownBuildings(CityRows rows)
    {
        var ids = rows.Buildings.Select(row => row.BuildingId).ToHashSet();
        int? unknown = rows.Stores.Select(row => row.BuildingId).Concat(rows.ProjectNeeds.Select(row => row.BuildingId))
            .Where(id => !ids.Contains(id))
            .Select(id => (int?)id)
            .FirstOrDefault();
        if (unknown is not null)
        {
            throw new ArgumentException($"A store or need row names building {unknown}, which the city doesn't have.");
        }
    }

    /// <summary>The leg of a stored trip, from its <c>leg</c> text.</summary>
    /// <param name="row">The trip's row.</param>
    /// <returns>The leg.</returns>
    /// <exception cref="ArgumentException">The text names no leg.</exception>
    private static TripLeg ToLeg(CityTripRow row) => row.Leg switch
    {
        nameof(TripLeg.ToTarget) => TripLeg.ToTarget,
        nameof(TripLeg.ToSource) => TripLeg.ToSource,
        nameof(TripLeg.Waiting) => TripLeg.Waiting,
        nameof(TripLeg.BlockedAtSource) => TripLeg.BlockedAtSource,
        nameof(TripLeg.BlockedAtTarget) => TripLeg.BlockedAtTarget,
        _ => throw new ArgumentException($"Trip {row.TripId} has the leg '{row.Leg}', which no trip has."),
    };

    /// <summary>
    /// The city's Chronicle from its <c>cities</c> columns and its goal and counter rows (M1-04): a baseline of 0 is no baseline, as the engine
    /// keeps only quantities above 0.
    /// </summary>
    /// <param name="rows">The city's rows.</param>
    /// <param name="founding">Founding-specific Chronicle data, if saved.</param>
    /// <returns>The Chronicle.</returns>
    private static ChronicleState ToChronicle(CityRows rows, FoundingStateMapping.Data? founding) =>
        new(
            rows.City.ChronicleChapter,
            rows.Goals.Select(row => new GoalRecord(new GoalId(row.GoalId), row.CompletedAt, row.ClaimedAt)),
            rows.ChronicleCounters.Select(row => new KeyValuePair<ItemId, long>(new ItemId(row.ItemId), row.Produced)),
            rows.ChronicleCounters.Where(row => row.Baseline > 0).Select(row => new KeyValuePair<ItemId, long>(new ItemId(row.ItemId), row.Baseline)),
            rows.City.OrdersFulfilled,
            rows.City.CaravansFulfilled,
            rows.City.TownNamed,
            FoundingStateMapping.Amounts(founding?.SuppliesDelivered),
            FoundingStateMapping.Amounts(founding?.UpkeepConsumed),
            founding?.CharterBaseline?.ToCharterBaseline());

    /// <summary>
    /// The order board's rows (M1-05): one <c>city_orders</c> row for the caravan in town (slot −1), then one per slot in slot order, an order
    /// or empty with its refill second; one <c>city_order_goods</c> row per good of an order, in the same order, goods by item id.
    /// </summary>
    /// <param name="cityId">The city.</param>
    /// <param name="board">The board.</param>
    /// <returns>The order rows and their goods rows.</returns>
    private static (List<CityOrderRow> Orders, List<CityOrderGoodRow> Goods) ToOrderRows(Guid cityId, OrderBoard board)
    {
        var orders = new List<CityOrderRow>();
        var goods = new List<CityOrderGoodRow>();
        if (board.Caravan is not null)
        {
            Add(_caravanSlot, board.Caravan, null);
        }

        for (int index = 0; index < board.Slots.Count; index++)
        {
            OrderSlot slot = board.Slots[index];
            Add(checked((short)index), slot.Order, slot.RefillAt);
        }

        return (orders, goods);

        // The row of one slot, and the rows of its order's goods.
        void Add(short slot, MerchantOrder? order, long? refillAt)
        {
            orders.Add(new CityOrderRow
            {
                CityId = cityId,
                Slot = slot,
                OrderNumber = order?.Number,
                MerchantId = order?.Merchant.Value,
                Price = order?.Price,
                CreatedAt = order?.CreatedAt,
                DecorationId = order?.Decoration?.Value,
                RefillAt = order is null ? refillAt : null,
            });
            goods.AddRange((order?.Goods ?? []).Select(good =>
                new CityOrderGoodRow { CityId = cityId, Slot = slot, ItemId = good.Item.Value, Quantity = good.Quantity }));
        }
    }

    /// <summary>
    /// The order board from its <c>cities</c> columns and its order and goods rows (M1-05). The slots must be 0, 1, 2, … with no gap, a held
    /// order has goods and an empty slot has none; the board's own rules (<see cref="OrderBoard"/>) check the rest.
    /// </summary>
    /// <param name="rows">The city's rows.</param>
    /// <returns>The board.</returns>
    /// <exception cref="ArgumentException">A row breaks one of these rules; the message says which.</exception>
    private static OrderBoard ToOrderBoard(CityRows rows)
    {
        CityRow city = rows.City;
        ILookup<short, CityOrderGoodRow> goods = rows.OrderGoods.ToLookup(row => row.Slot);
        if (rows.OrderGoods.Any(good => !rows.Orders.Any(order => order.Slot == good.Slot && order.OrderNumber is not null)))
        {
            throw new ArgumentException("A goods row belongs to no held order.");
        }

        List<CityOrderRow> slots = rows.Orders.Where(row => row.Slot != _caravanSlot).OrderBy(row => row.Slot).ToList();
        if (slots.Where((row, index) => row.Slot != index).Any())
        {
            throw new ArgumentException("The order slots are not 0, 1, 2, … with no gap.");
        }

        CityOrderRow? caravan = rows.Orders.SingleOrDefault(row => row.Slot == _caravanSlot);
        return new OrderBoard(
            city.OrderSeed,
            city.ClockOriginUnix,
            city.OrdersOpen,
            slots.Select(row => row.OrderNumber is null
                ? new OrderSlot(row.RefillAt ?? throw new ArgumentException($"Order slot {row.Slot} holds no order and has no refill second."))
                : new OrderSlot(ToOrder(row, goods[row.Slot]))),
            city.NextOrderNumber,
            caravan is null ? null : ToOrder(caravan, goods[caravan.Slot]),
            city.NextCaravanAt,
            city.CaravansArrived);
    }

    /// <summary>The order a held <c>city_orders</c> row and its goods rows describe.</summary>
    /// <param name="row">The order's row; its order number is set.</param>
    /// <param name="goods">Its goods rows.</param>
    /// <returns>The order.</returns>
    /// <exception cref="ArgumentException">A value is missing or breaks a rule of <see cref="MerchantOrder"/>.</exception>
    private static MerchantOrder ToOrder(CityOrderRow row, IEnumerable<CityOrderGoodRow> goods)
    {
        if (row.OrderNumber is not long number || row.MerchantId is null || row.Price is not long price || row.CreatedAt is not long createdAt
            || row.RefillAt is not null)
        {
            throw new ArgumentException($"Order slot {row.Slot}: a held order needs its number, merchant, price and second, and no refill second.");
        }

        return new MerchantOrder(
            number,
            new MerchantId(row.MerchantId),
            goods.Select(good => new KeyValuePair<ItemId, long>(new ItemId(good.ItemId), good.Quantity)),
            price,
            createdAt,
            row.DecorationId is null ? null : new DecorationId(row.DecorationId));
    }

    /// <summary>Checks that every child row belongs to the city row.</summary>
    /// <param name="rows">The city's rows.</param>
    /// <exception cref="InvalidOperationException">A child row names another city.</exception>
    private static void RequireOwnRows(CityRows rows)
    {
        Guid cityId = rows.City.Id;
        bool allOwn = rows.Buildings.All(row => row.CityId == cityId)
            && rows.Stores.All(row => row.CityId == cityId)
            && rows.ProjectNeeds.All(row => row.CityId == cityId)
            && rows.Research.All(row => row.CityId == cityId)
            && rows.ResearchNeeds.All(row => row.CityId == cityId)
            && rows.Roads.All(row => row.CityId == cityId)
            && rows.Trips.All(row => row.CityId == cityId)
            && rows.Couriers.All(row => row.CityId == cityId)
            && rows.CourierLoads.All(row => row.CityId == cityId)
            && rows.RouteActions.All(row => row.CityId == cityId)
            && rows.DeliveryLines.All(row => row.CityId == cityId)
            && rows.Goals.All(row => row.CityId == cityId)
            && rows.ChronicleCounters.All(row => row.CityId == cityId)
            && rows.Decorations.All(row => row.CityId == cityId)
            && rows.PlacedDecorations.All(row => row.CityId == cityId)
            && rows.Orders.All(row => row.CityId == cityId)
            && rows.OrderGoods.All(row => row.CityId == cityId);
        if (!allOwn)
        {
            throw new InvalidOperationException($"The rows of city {cityId} include a row of another city.");
        }
    }

    /// <summary>The road of a <c>city_roads</c> row: a bridge for the kind <c>bridge</c>; another kind fails the load.</summary>
    private static RoadTile ToRoad(CityRoadRow row) => row.Kind switch
    {
        _roadKind => new RoadTile(row.X, row.Y, row.Level),
        _bridgeKind => new RoadTile(row.X, row.Y, row.Level, isBridge: true),
        _ => throw new InvalidOperationException($"The road at ({row.X}, {row.Y}) has the unknown kind '{row.Kind}'."),
    };
}
