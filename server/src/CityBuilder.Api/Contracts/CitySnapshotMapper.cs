using System.Globalization;
using CityBuilder.Application.Cities;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Api.Contracts;

/// <summary>
/// Maps a settled city to the <see cref="CitySnapshot"/> of <c>GET /api/v1/city</c> and of the command endpoints (<c>CommandEndpoints</c>), which pass what
/// their <c>CommandSuccess</c> holds. It only reads: every number comes from the city and the engine's queries (<see cref="CityQueries"/>,
/// <see cref="StallReason"/>), so the client and the server never disagree on a derived value. Lists and maps are sorted explicitly, and
/// the building phases have written wire names, like the content (<see cref="ContentResponseMapper"/>).
/// </summary>
public static partial class CitySnapshotMapper
{
    /// <summary>The format of <c>serverTimeUtc</c>: whole seconds, UTC, a literal <c>Z</c> (<c>05</c>).</summary>
    private const string _serverTimeFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    /// <summary>Maps the settled city and its settlement to the snapshot.</summary>
    /// <param name="requestId">The request id of the command that produced it, or <see langword="null"/> for a read.</param>
    /// <param name="city">The city after the request, settled; the snapshot reads it and changes nothing.</param>
    /// <param name="settlement">The settlement that ran in the request.</param>
    /// <param name="stateVersion">The city's stored version after the request.</param>
    /// <param name="serverTime">The server time of the request; the snapshot shows it floored to the second.</param>
    /// <param name="content">The game content the city was settled with.</param>
    /// <returns>The snapshot.</returns>
    /// <exception cref="ArgumentNullException">A reference is null.</exception>
    /// <exception cref="InvalidOperationException">The city has a building or research the content doesn't know, or a building phase this
    /// mapper doesn't know (the city and the content don't belong together, or an engine change forgot the contract).</exception>
    public static CitySnapshot ToSnapshot(
        Guid? requestId, CityAggregate city, Settlement settlement, long stateVersion, DateTimeOffset serverTime, GameContent content)
    {
        ArgumentNullException.ThrowIfNull(city);
        ArgumentNullException.ThrowIfNull(settlement);
        ArgumentNullException.ThrowIfNull(content);

        CityState state = city.State;
        return new CitySnapshot(
            requestId,
            stateVersion,
            DateTimeOffset.FromUnixTimeSeconds(serverTime.ToUnixTimeSeconds()).ToString(_serverTimeFormat, CultureInfo.InvariantCulture),
            content.ContentVersion,
            new SnapshotCity(
                state.Clock,
                state.Era,
                state.Purse,
                CityQueries.IsChartered(state, content),
                OpenAreas(state, content),
                ToTotals(state, content),
                new SnapshotWorkers(
                    CityQueries.WorkersProvided(state, content),
                    CityQueries.WorkersAssigned(state),
                    state.Trips.Count,
                    CityQueries.FreeWorkers(state, content)),
                new SnapshotBuilders(
                    CityQueries.BuilderSlots(state, content), CityQueries.BuildersBusy(state), CityQueries.QueuedOrders(state), content.Rules.BuilderQueueLength),
                ToResearch(state, content.Founding is not null),
                state.Buildings.OrderBy(building => building.Id).Select(building => ToBuilding(state, content, building)).ToArray(),
                state.Roads.OrderBy(road => road.X).ThenBy(road => road.Y).Select(road => new SnapshotRoad(road.X, road.Y, road.Level, road.IsBridge ? "bridge" : "road")).ToArray(),
                state.Trips.OrderBy(trip => trip.Id)
                    .Select(trip => new SnapshotTrip(
                        trip.Id, trip.SourceId, trip.TargetId, trip.Item.Value, trip.Quantity, trip.DepartedAt, trip.ArrivesAt, trip.Remaining, trip.Leg.ToString()))
                    .ToArray(),
                state.Couriers.OrderBy(courier => courier.StationId).ThenBy(courier => courier.Slot).Select(courier => ToCourier(state, courier)).ToArray(),
                state.Routes.OrderBy(route => route.StationId).ThenBy(route => route.Slot).Select(ToRoute).ToArray(),
                state.DeliveryLines.OrderBy(line => line.StationId).ThenBy(line => line.Slot).ThenBy(line => line.Id)
                    .Select(line => new SnapshotDeliveryLine(line.Id, line.StationId, line.Slot, line.SourceId, line.TargetId, line.Item.Value, line.Quantity))
                    .ToArray(),
                ToChronicle(state, content),
                new SortedDictionary<string, long>(
                    state.OwnedDecorations.ToDictionary(pair => pair.Key.Value, pair => pair.Value, StringComparer.Ordinal), StringComparer.Ordinal),
                ToOrders(state.Orders),
                state.TownName ?? content.TownName?.DefaultName,
                state.PlacedDecorations.Select(placed => new SnapshotPlacedDecoration(placed.Id.Value, placed.X, placed.Y)).ToArray(),
                content.Map?.Survey is null ? null : new SnapshotSurvey(
                    state.Survey.Discovered.Select(tile => new TileRequest(tile.X, tile.Y)).ToArray(),
                    state.Survey.Queue.Select(tile => new TileRequest(tile.X, tile.Y)).ToArray(),
                    state.Survey.WorkDone),
                ToFounding(state, content)),
            new SnapshotSettlement(
                settlement.ElapsedSeconds,
                ToAmounts(settlement.Produced),
                ToAmounts(settlement.Consumed),
                ToAmounts(settlement.Delivered),
                ToAmounts(settlement.Moved),
                ToAmounts(settlement.Refunded),
                settlement.CourierSeconds,
                settlement.TiredCouriers.Select(tired => new SnapshotTiredCourier(tired.StationId, tired.Slot, tired.At)).ToArray(),
                settlement.CompletedBuildings.Order().ToArray(),
                settlement.CompletedResearch.Select(id => id.Value).Order(StringComparer.Ordinal).ToArray(),
                settlement.CompletedGoals.Select(id => id.Value).Order(StringComparer.Ordinal).ToArray(),
                settlement.EraChanged,
                content.Founding is null ? null : ToAmounts(settlement.UpkeepConsumed)));
    }

    /// <summary>
    /// The order board as the snapshot shows it (M1-05): its slots in slot order, the caravan and its times; never the seed or the clock
    /// origin.
    /// </summary>
    /// <param name="board">The city's board.</param>
    /// <returns>The <c>orders</c> object.</returns>
    private static SnapshotOrders ToOrders(OrderBoard board) =>
        new(
            board.IsOpen,
            board.Slots.Select((slot, index) => new SnapshotOrderSlot(index, slot.Order is null ? null : ToOrder(slot.Order), slot.RefillAt)).ToArray(),
            board.Caravan is null ? null : ToOrder(board.Caravan),
            board.NextCaravanAt,
            board.CaravansArrived);

    /// <summary>One order or caravan as the snapshot shows it: its goods by item id.</summary>
    /// <param name="order">The order.</param>
    /// <returns>The order object.</returns>
    private static SnapshotOrder ToOrder(MerchantOrder order) =>
        new(
            order.Number,
            order.Merchant.Value,
            new SortedDictionary<string, long>(order.Goods.ToDictionary(good => good.Item.Value, good => good.Quantity, StringComparer.Ordinal), StringComparer.Ordinal),
            order.Price,
            order.CreatedAt,
            order.Decoration?.Value);

    /// <summary>
    /// The Chronicle as the snapshot shows it (M1-04): every goal of every opened chapter, by chapter, then in the content's order, with its
    /// progress from <see cref="ChronicleQueries"/> (at most the target; a completed goal its target) and its times.
    /// </summary>
    /// <param name="state">The city.</param>
    /// <param name="content">The content.</param>
    /// <returns>The snapshot's chronicle.</returns>
    private static SnapshotChronicle ToChronicle(CityState state, GameContent content)
    {
        var goals = new List<SnapshotGoal>();
        foreach (ChapterDefinition chapter in content.Chapters.Where(chapter => chapter.Number <= state.Chronicle.OpenChapter))
        {
            foreach (GoalDefinition goal in chapter.Goals)
            {
                long target = ChronicleQueries.Target(state, content, goal);
                if (state.Chronicle.TryGetGoal(goal.Id, out GoalRecord? record))
                {
                    goals.Add(new SnapshotGoal(goal.Id.Value, chapter.Number, target, target, record.CompletedAt, record.ClaimedAt));
                }
                else
                {
                    goals.Add(new SnapshotGoal(
                        goal.Id.Value, chapter.Number, Math.Min(ChronicleQueries.Current(state, content, goal), target), target, null, null));
                }
            }
        }

        return new SnapshotChronicle(state.Chronicle.OpenChapter, goals);
    }

    /// <summary>A courier as the snapshot shows it: its state by name, its load by item id (ordinal), then origin.</summary>
    /// <param name="state">The city holding its routes and deliveries.</param>
    /// <param name="courier">The courier.</param>
    /// <returns>The snapshot's courier.</returns>
    private static SnapshotCourier ToCourier(CityState state, Courier courier)
    {
        bool returningCargo = courier.ToStop == DeliveryLine.ReturnLoadStop && !state.TryGetRoute(courier.StationId, courier.Slot, out _);
        return new(
            courier.StationId,
            courier.Slot,
            courier.State.ToString(),
            returningCargo ? 1 : courier.ToStop,
            courier.DepartedAt,
            courier.ArrivesAt,
            courier.Stamina,
            courier.Loads.OrderBy(part => part.Item.Value, StringComparer.Ordinal).ThenBy(part => part.FromId)
                .Select(part => new SnapshotCourierLoad(part.Item.Value, part.FromId, part.Quantity)).ToArray(),
            courier.State == CourierState.Blocked ? courier.WaitsAt : null,
            courier.WalkFromId > 0 ? courier.WalkFromId : null,
            returningCargo);
    }

    /// <summary>The map's areas the city may use, by letter; none for content without a map (M1-03).</summary>
    /// <param name="state">The city.</param>
    /// <param name="content">The content.</param>
    /// <returns>The area letters as one-letter strings.</returns>
    private static string[] OpenAreas(CityState state, GameContent content) =>
        content.Map is null
            ? []
            : [.. content.Map.AreaLetters.Where(area => CityQueries.IsAreaOpen(state, content, area)).Order().Select(area => area.ToString())];

    /// <summary>A route as <c>set-route</c> sends it: the stops in order, each action's kind as <c>take</c> or <c>put</c> and its amount's text.</summary>
    /// <param name="route">The route.</param>
    /// <returns>The snapshot's route.</returns>
    private static SnapshotRoute ToRoute(Simulation.State.Route route) =>
        new(
            route.StationId,
            route.Slot,
            route.Stops.Select(stop => new SnapshotRouteStop(
                stop.BuildingId,
                stop.Actions.Select(action => new SnapshotRouteAction(
                    action.Kind == RouteActionKind.Take ? "take" : "put", action.Item.Value, action.Amount.ToString())).ToArray())).ToArray());

    /// <summary>Maps the research slot and the completed research.</summary>
    /// <param name="state">The city.</param>
    /// <param name="founding">Whether to include precise founding labor fields.</param>
    /// <returns>The <c>research</c> object; the running research's fields are null when the slot is free.</returns>
    private static SnapshotResearch ToResearch(CityState state, bool founding)
    {
        ActiveResearch? active = state.ActiveResearch;
        return new SnapshotResearch(
            active?.Id.Value,
            active?.StartedAt,
            active?.EndsAt,
            ToAmounts(active?.Needs ?? new Dictionary<ItemId, long>()),
            state.CompletedResearch.Select(id => id.Value).Order(StringComparer.Ordinal).ToArray(),
            active?.Work is { } work
                ? new SnapshotResearchWork(work.SegmentStartedAt, work.Total, work.Remaining, work.Workers,
                    founding ? work.SpeedPermille : null, founding ? work.RemainingFraction : null)
                : null,
            state.PreparedResearch is { } prepared ? new SnapshotPreparedResearch(prepared.Id.Value, ToAmounts(prepared.Needs)) : null);
    }

    /// <summary>Maps one building, with the values the engine derives for display.</summary>
    /// <param name="state">The city the building is in.</param>
    /// <param name="content">The game content.</param>
    /// <param name="building">The building.</param>
    /// <returns>Its snapshot object.</returns>
    private static SnapshotBuilding ToBuilding(CityState state, GameContent content, Building building)
    {
        if (!content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition))
        {
            throw new InvalidOperationException($"Building {building.Id} has type {building.TypeId}, which the content does not know.");
        }

        return new SnapshotBuilding(
            building.Id,
            building.TypeId.Value,
            building.X,
            building.Y,
            building.Level,
            CityQueries.MaxLevel(state, content, building.TypeId),
            building.AssignedWorkers,
            definition.GetLevel(building.Level).MaxWorkers,
            building.Phase switch
            {
                BuildingPhase.Constructing => "Constructing",
                BuildingPhase.Upgrading => "Upgrading",
                BuildingPhase.Idle => "Idle",
                BuildingPhase.Producing => "Producing",
                BuildingPhase.Queued => "Queued",
                _ => throw new InvalidOperationException($"Building phase {building.Phase} has no wire name; add it to the contract."),
            },
            building.PhaseStartedAt,
            building.PhaseEndsAt,
            building.CycleLabor,
            building.LaborRemaining,
            building.SegmentStartedAt,
            StallReason.Of(state, content, building)?.ToString(),
            ToAmounts(building.Store),
            ToStoreLimits(state, content, definition.GetLevel(building.Level), building),
            ToAmounts(building.Needs),
            building.IsConstructionSite ? "Construction" : building.HasUpgradeWaiting ? "Upgrade" : null,
            building.Paused,
            building.Stockpile,
            building.QueuedOrder > 0 ? CityQueries.QueuePlace(state, building) : null);
    }

    /// <summary>Every item's city total (<see cref="CityQueries.Totals"/>), by item id, 0 included.</summary>
    /// <param name="state">The city.</param>
    /// <param name="content">The game content.</param>
    /// <returns>Item id to total.</returns>
    private static SortedDictionary<string, long> ToTotals(CityState state, GameContent content)
    {
        var totals = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (ItemQuantity total in CityQueries.Totals(state, content))
        {
            totals.Add(total.Item.Value, total.Quantity);
        }

        return totals;
    }

    /// <summary>The effective limit of every good the building's level stores (<see cref="CityQueries.TryGetEffectiveLimit"/>), by item id.</summary>
    /// <param name="state">The city, whose completed research raises the limits.</param>
    /// <param name="content">The game content.</param>
    /// <param name="level">The building's current level.</param>
    /// <param name="building">The building.</param>
    /// <returns>Item id to limit; empty for a level without a store.</returns>
    private static SortedDictionary<string, long> ToStoreLimits(CityState state, GameContent content, BuildingLevelDefinition level, Building building)
    {
        var limits = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (ItemQuantity good in level.Storage)
        {
            if (CityQueries.TryGetEffectiveLimit(state, content, building, good.Item, out long limit))
            {
                limits.Add(good.Item.Value, limit);
            }
        }

        return limits;
    }

    /// <summary>Maps item quantities to a JSON object: item id to quantity, in ordinal id order.</summary>
    /// <param name="quantities">The quantities, for example the stock or a settlement's totals.</param>
    /// <returns>The map, sorted by item id.</returns>
    private static SortedDictionary<string, long> ToAmounts(IReadOnlyDictionary<ItemId, long> quantities)
    {
        var amounts = new SortedDictionary<string, long>(StringComparer.Ordinal);
        foreach (KeyValuePair<ItemId, long> quantity in quantities)
        {
            amounts.Add(quantity.Key.Value, quantity.Value);
        }

        return amounts;
    }
}
