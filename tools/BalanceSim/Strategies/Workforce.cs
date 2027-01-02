using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Strategies;

/// <summary>
/// Worker assignment, the same for every strategy (docs/modules/BalanceSim.md → Strategies): courier stations are filled first (each worker is
/// a courier), then the producers get one worker at a time in chain order (raw first, then by id) until the workers or the slots run out.
/// A supplied research gets a researcher before producers and extra workers from any remaining headroom. The first
/// research takes priority over producers to open the economy. The staffing control can reserve one scribe before
/// materials arrive. One resident stays free for hand deliveries. Under crew rules, ready projects get the first share of the remaining pool.
/// </summary>
public static class Workforce
{
    /// <summary>One resident stays free to dispatch a manual delivery.</summary>
    public const long HandDeliveryReserve = 1;

    /// <summary>Works out the assignment and applies it in one transfer under crew rules or decreases first under legacy rules.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="researchLimit">An optional staffing target for a scripted scenario.</param>
    public static void Assign(Turn turn, int researchLimit = int.MaxValue)
    {
        CityState city = turn.City;
        long reserveForDelivery = turn.DisableHandDeliveryReserve ? 0 : HandDeliveryReserve;
        long pool = CityQueries.WorkersProvided(city, turn.Content) - city.Trips.Count - reserveForDelivery;
        bool foundingTrade = turn.Content.Founding is not null && turn.Actions.HasMadeSale;
        Dictionary<int, int> retainedCouriers = foundingTrade
            ? city.Couriers.Where(courier => courier.Loads.Count > 0 || city.CountLines(courier.StationId, courier.Slot) > 0)
                .GroupBy(courier => courier.StationId)
                .ToDictionary(group => group.Key, group => group.Max(courier => courier.Slot))
            : [];
        pool -= retainedCouriers.Values.Sum();
        var crews = new List<(int BuildingId, int Workers)>();
        if (turn.Content.ConstructionCrews is not null)
        {
            pool -= city.Buildings.Where(building => turn.DefinitionOf(building).Kind == BuildingKind.SurveyStation)
                .Sum(building => building.AssignedWorkers);
            int limit = CityQueries.ConstructionCrewLimit(city, turn.Content);
            foreach (Building project in city.Buildings.Where(building => building.ConstructionWorkRemaining > 0))
            {
                int workers = project.Needs.Count == 0 ? (int)Math.Clamp(pool, 0, limit) : 0;
                pool -= workers;
                if (workers != project.ConstructionWorkers)
                {
                    crews.Add((project.Id, workers));
                }
            }
        }

        var desired = new SortedDictionary<int, int>();
        var producers = new List<(Building Building, int Max, int Order)>();
        Building? orderPost = EraTown.OrderPost(turn);
        Building? science = CityQueries.ScienceBuilding(city, turn.Content);
        int researchCapacity = 0;
        if (science is not null)
        {
            desired[science.Id] = 0;
            if (city.ActiveResearch is { } research && (!research.IsWaiting || turn.ReserveWaitingScribe))
            {
                int limit = research.IsWaiting ? Math.Min(researchLimit, 1) : researchLimit;
                researchCapacity = Math.Min(limit, turn.DefinitionOf(science).GetLevel(science.Level).MaxWorkers);
            }
        }
        int productionReserve = foundingTrade
            ? city.Buildings.Count(building => building.IsBuilt && building.Phase != BuildingPhase.Upgrading
                && building != orderPost && turn.DefinitionOf(building).Kind == BuildingKind.Producer)
            : 0;
        foreach (Building building in city.Buildings)
        {
            BuildingDefinition definition = turn.DefinitionOf(building);
            if (definition.Kind is not (BuildingKind.Producer or BuildingKind.CourierStation) || building.Phase == BuildingPhase.Constructing)
            {
                continue;
            }

            desired[building.Id] = 0;
            int max = building.Phase == BuildingPhase.Upgrading || building == orderPost ? 0 : definition.GetLevel(building.Level).MaxWorkers;
            if (definition.Kind == BuildingKind.CourierStation)
            {
                int retain = retainedCouriers.GetValueOrDefault(building.Id);
                long available = foundingTrade ? pool - productionReserve - researchCapacity : pool;
                int give = (int)Math.Clamp(available, 0, Math.Max(0, max - retain));
                desired[building.Id] = retain + give;
                pool -= give;
            }
            else
            {
                producers.Add((building, max, turn.Chain.IndexOf(building.TypeId)));
            }
        }

        if (science is not null && researchCapacity > 0)
        {
            int reserve = city.CompletedResearch.Count == 0 || turn.Content.Founding is not null ? researchCapacity : 1;
            int give = (int)Math.Clamp(pool, 0, reserve);
            desired[science.Id] = give;
            pool -= give;
        }

        (Building Building, int Max, int Order)[] ordered = [.. producers.OrderBy(entry => entry.Order).ThenBy(entry => entry.Building.Id)];
        bool gave = true;
        while (pool > 0 && gave)
        {
            gave = false;
            foreach ((Building building, int max, _) in ordered)
            {
                if (pool > 0 && desired[building.Id] < max)
                {
                    desired[building.Id]++;
                    pool--;
                    gave = true;
                }
            }
        }

        if (science is not null && researchCapacity > 0)
        {
            desired[science.Id] += (int)Math.Clamp(pool, 0, researchCapacity - desired[science.Id]);
        }

        if (turn.Content.ConstructionCrews is not null)
        {
            (int BuildingId, int Workers)[] staff = [.. desired
                .Where(entry => city.TryGetBuilding(entry.Key, out Building? building) && building.AssignedWorkers != entry.Value)
                .Select(entry => (entry.Key, entry.Value))];
            if (staff.Length != 0 || crews.Count != 0)
            {
                turn.Actions.TransferWorkers(staff, crews);
            }

            return;
        }

        foreach (bool decreases in new[] { true, false })
        {
            foreach ((int id, int workers) in desired)
            {
                if (city.TryGetBuilding(id, out Building? building) && building.AssignedWorkers != workers
                    && (workers < building.AssignedWorkers) == decreases)
                {
                    turn.Actions.AssignWorkers(id, workers);
                }
            }
        }
    }

}
