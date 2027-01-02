using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Strategies;

/// <summary>
/// Moving goods, the same for every strategy (docs/modules/BalanceSim.md → Strategies; core-instructions/04-simulation-model.md §16–§19):
/// <list type="number">
/// <item>Routes (<see cref="Routes"/>): once a courier station is built and routes are unlocked, the couriers run one loop per good.</item>
/// <item>Project deliveries: every construction site, waiting upgrade and waiting research that no route serves gets what it still needs
/// from the buildings that hold the good and don't consume it, largest stock first.</item>
/// <item>Input deliveries: a producer no route serves that holds less than two cycles of an input gets one delivery of it.</item>
/// </list>
/// Deliveries go by courier with a built station, else by hand (a free worker). No roads are built.
/// </summary>
public static class Logistics
{
    /// <summary>Re-energizes the couriers (at the start of a check-in), sets the routes, and sends the deliveries.</summary>
    /// <param name="turn">The turn.</param>
    public static void Run(Turn turn)
    {
        if (turn.IsSessionStart && turn.City.Couriers.Count > 0)
        {
            turn.Actions.ReenergizeCouriers();
        }

        HashSet<(int Building, ItemId Item)> served = Routes.Set(turn);
        bool foundingTrade = turn.Content.Founding is not null && turn.Actions.HasMadeSale;
        foreach ((Building target, ItemId item, long need) in ProjectNeeds(turn))
        {
            long missing = need - Pending(turn.City, target.Id, item);
            bool waitingResearch = foundingTrade && CityQueries.ResearchNeedAt(turn.City, turn.Content, target, item) > 0;
            if ((waitingResearch || !served.Contains((target.Id, item))) && missing > 0 && !TrySend(turn, target, item, missing))
            {
                return;
            }
        }

        foreach (Building consumer in turn.City.Buildings)
        {
            if (consumer.Phase is not (BuildingPhase.Idle or BuildingPhase.Producing)
                || turn.DefinitionOf(consumer).GetLevel(consumer.Level).Recipe is not { } recipe)
            {
                continue;
            }

            foreach (ItemQuantity input in recipe.Inputs)
            {
                bool urgent = foundingTrade && consumer.GetStock(input.Item) < input.Quantity;
                if ((urgent || !served.Contains((consumer.Id, input.Item))) && consumer.GetStock(input.Item) < input.Quantity * 2
                    && Pending(turn.City, consumer.Id, input.Item) == 0)
                {
                    long room = CityQueries.Room(turn.City, turn.Content, consumer, input.Item);
                    if (room > 0 && !TrySend(turn, consumer, input.Item, room))
                    {
                        return;
                    }
                }
            }
        }

        foreach ((Building hall, ItemId item, long room) in PantryNeeds(turn))
        {
            long missing = room - Pending(turn.City, hall.Id, item);
            if (!served.Contains((hall.Id, item)) && missing > 0 && !TrySend(turn, hall, item, missing))
            {
                return;
            }
        }
    }

    /// <summary>Supply destinations and remaining capacity in the Hall's separate pantry.</summary>
    internal static IEnumerable<(Building Hall, ItemId Item, long Room)> PantryNeeds(Turn turn)
    {
        if (turn.Content.Upkeep is not { } upkeep
            || turn.City.Buildings.FirstOrDefault(building => building.IsBuilt && building.TypeId == turn.Content.Founding?.Hall) is not { } hall)
        {
            yield break;
        }

        if (CityQueries.TryGetSupplyLimit(turn.Content, hall, upkeep.Timber, out long timberLimit))
        {
            yield return (hall, upkeep.Timber, timberLimit - turn.City.Supplies.TimberStock);
        }

        if (CityQueries.TryGetSupplyLimit(turn.Content, hall, upkeep.Bread, out long breadLimit))
        {
            yield return (hall, upkeep.Bread, breadLimit - turn.City.Supplies.BreadStock);
        }
    }

    /// <summary>What every waiting project still needs: construction sites and waiting upgrades (by id), then outstanding goods for both research orders at the science building.</summary>
    /// <param name="turn">The turn.</param>
    /// <returns>The target, the good and the quantity it still needs, in that order.</returns>
    internal static List<(Building Target, ItemId Item, long Need)> ProjectNeeds(Turn turn)
    {
        var needs = new List<(Building Target, ItemId Item, long Need)>();
        foreach (Building building in turn.City.Buildings)
        {
            needs.AddRange(building.Needs.OrderBy(need => need.Key.Value, StringComparer.Ordinal).Select(need => (building, need.Key, need.Value)));
        }

        if (CityQueries.ScienceBuilding(turn.City, turn.Content) is { } science)
        {
            IEnumerable<ItemId> items = turn.City.ActiveResearch?.Needs.Keys ?? Enumerable.Empty<ItemId>();
            if (turn.City.PreparedResearch is { } prepared)
            {
                items = items.Union(prepared.Needs.Keys);
            }

            needs.AddRange(items.OrderBy(item => item.Value, StringComparer.Ordinal)
                .Select(item => (science, item, CityQueries.ResearchNeedAt(turn.City, turn.Content, science, item)))
                .Where(need => need.Item3 > 0));
        }

        return needs;
    }

    /// <summary>
    /// Sends one delivery of up to <paramref name="wanted"/> of a good to a target from the building that holds most of it (and doesn't use
    /// it as a recipe input), when a carrier is free.
    /// </summary>
    /// <param name="turn">The turn.</param>
    /// <param name="target">The building the goods go to.</param>
    /// <param name="item">The good.</param>
    /// <param name="wanted">How many it should get, above 0.</param>
    /// <returns>False when no carrier is free (the caller stops sending this step), else true (sent or nothing to send).</returns>
    private static bool TrySend(Turn turn, Building target, ItemId item, long wanted)
    {
        if (CityQueries.FreeWorkers(turn.City, turn.Content) < 1)
        {
            return false;
        }

        Building? source = turn.City.Buildings
            .Where(building => building.Id != target.Id && building.GetStock(item) > 0
                && !ContentChain.Inputs(turn.DefinitionOf(building)).Contains(item))
            .OrderByDescending(building => building.GetStock(item)).ThenBy(building => building.Id)
            .FirstOrDefault();
        if (source is null || DeliveryAmount.Choose(turn, source.GetStock(item), wanted) is not { } amount)
        {
            return true;
        }

        turn.Actions.SendDelivery(source.Id, target.Id, item, amount);
        return true;
    }

    /// <summary>The goods already on their way to a building: trips (this load and the rest) and courier delivery lines.</summary>
    /// <param name="city">The city.</param>
    /// <param name="targetId">The building.</param>
    /// <param name="item">The good.</param>
    /// <returns>The quantity.</returns>
    private static long Pending(CityState city, int targetId, ItemId item) =>
        city.Trips.Where(trip => trip.TargetId == targetId && trip.Item == item).Sum(trip => trip.Quantity + trip.Remaining)
        + city.DeliveryLines.Where(line => line.TargetId == targetId && line.Item == item && !IsReturning(city, line))
            .Sum(line => line.Quantity);

    /// <summary>Excess is heading back to a source, so no remaining units are promised to this line's target.</summary>
    private static bool IsReturning(CityState city, DeliveryLine line) =>
        city.TryGetFirstLine(line.StationId, line.Slot, out DeliveryLine? first) && first.Id == line.Id
        && city.Couriers.Any(courier => courier.StationId == line.StationId && courier.Slot == line.Slot
            && courier.ToStop == DeliveryLine.ReturnLoadStop);
}
