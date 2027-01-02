using System.Globalization;
using System.Text;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Tests.State;

/// <summary>
/// Writes every stored value of a city as text, one line per part, so a test can check that a city did not change at all, or show exactly
/// what did. It reads only public members, the way the server will.
/// </summary>
internal static class CityDump
{
    /// <summary>
    /// The city as text: a line with clock, era, next id and the purse, one per building (every stored field, its store and its needs), the
    /// completed research, the active research (with its needs), one per road and, once the city had a trip, the next trip id and one line per
    /// trip under way (a city that never had one has next trip id 1; likewise the next queued order and a building's queued order, CR-0013), then one line per route and per courier (CR-0008-T1 part F), then the owned decorations when there are any, the order board once it is open (M1-05: seed, origin, slots, caravan, numbers) and the Chronicle once a chapter opened (M1-04; content without chapters never opens one). Two cities
    /// with the same text have the same stored values.
    /// </summary>
    public static string Describe(CityState city)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"clock={city.Clock} era={city.Era} next={city.NextBuildingId} purse={city.Purse}\n");
        SupplyState supplies = city.Supplies;
        if (supplies.TimberStock != 0 || supplies.BreadStock != 0 || supplies.TimberCoverage != 0 || supplies.BreadCoverage != 0
            || supplies.GraceSecondsUsed != 0)
        {
            text.Append(CultureInfo.InvariantCulture,
                $"supplies: {supplies.TimberStock}/{supplies.TimberCoverage} {supplies.BreadStock}/{supplies.BreadCoverage} grace={supplies.GraceSecondsUsed}\n");
        }

        foreach (Building building in city.Buildings)
        {
            text.Append(CultureInfo.InvariantCulture, $"building {building.Id} {building.TypeId} ({building.X},{building.Y}) L{building.Level} ");
            text.Append(CultureInfo.InvariantCulture, $"w={building.AssignedWorkers} {building.Phase} {building.PhaseStartedAt}..{Time(building.PhaseEndsAt)} ");
            text.Append(CultureInfo.InvariantCulture, $"target={building.TargetLevel} labor={building.CycleLabor}/{building.LaborRemaining}@{building.SegmentStartedAt}{(building.Paused ? " paused" : string.Empty)}");
            if (building.QueuedOrder > 0)
            {
                text.Append(CultureInfo.InvariantCulture, $" queued={building.QueuedOrder}");
            }

            if (building.ConstructionWorkRemaining > 0)
            {
                text.Append(CultureInfo.InvariantCulture,
                    $" crew={building.ConstructionWorkers} work={building.ConstructionWorkRemaining}@{building.ConstructionSegmentStartedAt}");
            }

            text.Append(" store:").Append(Amounts(building.Store)).Append(" needs:").Append(Amounts(building.Needs)).Append('\n');
        }

        text.Append("completed:").Append(string.Concat(city.CompletedResearch.Select(id => " " + id))).Append('\n');
        ActiveResearch? active = city.ActiveResearch;
        text.Append(active is null
            ? "active: none"
            : string.Create(CultureInfo.InvariantCulture, $"active: {active.Id} {Time(active.StartedAt)}..{Time(active.EndsAt)} needs:{Amounts(active.Needs)}"));
        if (city.PreparedResearch is { } prepared)
        {
            text.Append(CultureInfo.InvariantCulture, $"\nprepared: {prepared.Id} needs:{Amounts(prepared.Needs)}");
        }

        foreach (RoadTile road in city.Roads)
        {
            text.Append(CultureInfo.InvariantCulture, $"\nroad ({road.X},{road.Y}) L{road.Level}");
        }

        if (city.NextQueuedOrder > 1)
        {
            text.Append(CultureInfo.InvariantCulture, $"\nnext queued={city.NextQueuedOrder}");
        }

        if (city.NextTripId > 1)
        {
            text.Append(CultureInfo.InvariantCulture, $"\nnext trip={city.NextTripId}");
        }

        foreach (Trip trip in city.Trips)
        {
            text.Append(CultureInfo.InvariantCulture, $"\ntrip {trip.Id} {trip.SourceId}->{trip.TargetId} {trip.Item}={trip.Quantity} {trip.DepartedAt}..{trip.ArrivesAt}");
        }

        foreach (Route route in city.Routes)
        {
            text.Append(CultureInfo.InvariantCulture, $"\nroute {route.StationId}/{route.Slot}:");
            text.Append(string.Concat(route.Stops.Select(stop => " " + stop.BuildingId.ToString(CultureInfo.InvariantCulture)
                + "[" + string.Join("; ", stop.Actions.Select(action => $"{action.Kind} {action.Item} {action.Amount}")) + "]")));
        }

        foreach (Courier courier in city.Couriers)
        {
            text.Append(CourierLine(courier));
        }

        if (city.OwnedDecorations.Count > 0)
        {
            text.Append("\ndecorations:").Append(string.Concat(city.OwnedDecorations.Select(pair => string.Create(CultureInfo.InvariantCulture, $" {pair.Key}={pair.Value}"))));
        }

        if (city.PlacedDecorations.Count > 0)
        {
            text.Append("\nplaced:").Append(string.Concat(city.PlacedDecorations.Select(placed => string.Create(CultureInfo.InvariantCulture, $" {placed.Id}@({placed.X},{placed.Y})"))));
        }

        if (city.TownName is not null)
        {
            text.Append("\ntown: ").Append(city.TownName);
        }

        if (city.Orders.IsOpen)
        {
            text.Append('\n').Append(OrdersLine(city.Orders));
        }

        ChronicleState chronicle = city.Chronicle;
        if (chronicle.OpenChapter == 0 && chronicle.Produced.Count == 0)
        {
            return text.ToString();
        }

        text.Append('\n').Append(CultureInfo.InvariantCulture, $"chronicle chapter={chronicle.OpenChapter} orders={chronicle.OrdersFulfilled} caravans={chronicle.CaravansFulfilled} named={chronicle.TownNamed}");
        text.Append(string.Concat(chronicle.Goals.Select(goal => string.Create(CultureInfo.InvariantCulture, $" {goal.Id}@{goal.CompletedAt}/{Time(goal.ClaimedAt)}"))));
        text.Append(" produced:").Append(Amounts(chronicle.Produced)).Append(" baseline:").Append(Amounts(chronicle.Baseline)).Append('\n');
        return text.ToString();
    }

    /// <summary>
    /// The order board as <see cref="Describe"/> writes it: seed, clock origin, each slot (an order's card or the refill second), the next
    /// order number, the caravan's card, its next second and how many arrived.
    /// </summary>
    public static string OrdersLine(OrderBoard board)
    {
        string slots = string.Concat(board.Slots.Select(slot => slot.Order is null ? string.Create(CultureInfo.InvariantCulture, $" [empty@{slot.RefillAt}]") : " [" + OrderCard(slot.Order) + "]"));
        string caravan = board.Caravan is null ? "none" : OrderCard(board.Caravan);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"orders seed={board.Seed} origin={board.ClockOriginUnixSec}{slots} next={board.NextOrderNumber} caravan=[{caravan}] next@{Time(board.NextCaravanAt)} arrived={board.CaravansArrived}");
    }

    /// <summary>One order as <see cref="OrdersLine"/> writes it: <c>#3 steward@950 boards=5 wood=10 60g flag</c>.</summary>
    private static string OrderCard(MerchantOrder order) =>
        string.Create(CultureInfo.InvariantCulture, $"#{order.Number} {order.Merchant}@{order.CreatedAt}")
        + string.Concat(order.Goods.Select(good => string.Create(CultureInfo.InvariantCulture, $" {good.Item}={good.Quantity}")))
        + string.Create(CultureInfo.InvariantCulture, $" {order.Price}g")
        + (order.Decoration.HasValue ? " " + order.Decoration.Value : string.Empty);

    /// <summary>
    /// One courier as <see cref="Describe"/> writes it: <c>courier 4/1 Walking to=2 1000..1012 stamina=600 load: wood@2=3</c> (the stop only
    /// while walking, times only on a walk, load parts by good, then origin).
    /// </summary>
    public static string CourierLine(Courier courier)
    {
        string walk = courier.State == CourierState.Walking ? string.Create(CultureInfo.InvariantCulture, $" to={courier.ToStop}") : string.Empty;
        string times = courier.DepartedAt.HasValue ? $" {Time(courier.DepartedAt)}..{Time(courier.ArrivesAt)}" : string.Empty;
        string loads = string.Concat(courier.Loads.Select(part => string.Create(CultureInfo.InvariantCulture, $" {part.Item}@{part.FromId}={part.Quantity}")));
        return string.Create(CultureInfo.InvariantCulture, $"\ncourier {courier.StationId}/{courier.Slot} {courier.State}{walk}{times} stamina={courier.Stamina} load:{loads}");
    }

    /// <summary>Quantities as <c> logs=3 planks=1</c> in their (ordinal item) order; empty for none.</summary>
    private static string Amounts(IReadOnlyDictionary<ItemId, long> amounts) =>
        string.Concat(amounts.Select(amount => string.Create(CultureInfo.InvariantCulture, $" {amount.Key}={amount.Value}")));

    /// <summary>
    /// The line of <see cref="Describe"/> for one building without its store and needs: its phase, workers and labor, what the phase and
    /// labor tests compare. <see cref="StoreLine"/> gives the rest.
    /// </summary>
    public static string BuildingLine(CityState city, int buildingId)
    {
        string line = FullLine(city, buildingId);
        return line[..line.IndexOf(" store:", StringComparison.Ordinal)];
    }

    /// <summary>One building's store and needs as <see cref="Describe"/> writes them, for example <c>store: wood=3 needs: boards=2</c>.</summary>
    public static string StoreLine(CityState city, int buildingId)
    {
        string line = FullLine(city, buildingId);
        return line[(line.IndexOf(" store:", StringComparison.Ordinal) + 1)..];
    }

    /// <summary>The whole line of <see cref="Describe"/> for one building.</summary>
    private static string FullLine(CityState city, int buildingId) =>
        Describe(city).Split('\n').Single(line => line.StartsWith($"building {buildingId} ", StringComparison.Ordinal));

    /// <summary>A nullable time as text, <c>null</c> for none.</summary>
    private static string Time(long? time) => time.HasValue ? time.Value.ToString(CultureInfo.InvariantCulture) : "null";
}
