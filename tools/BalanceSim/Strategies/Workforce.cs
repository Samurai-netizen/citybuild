using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Strategies;

/// <summary>
/// Worker assignment, the same for every strategy (docs/modules/BalanceSim.md → Strategies): courier stations are filled first (each worker is
/// a courier), then the producers get one worker at a time in chain order (raw first, then by id) until the workers or the slots run out.
/// A supplied research gets a researcher before producers and extra workers from any remaining headroom. The first
/// research takes priority over producers to open the economy. The staffing control can reserve one scribe before
/// materials arrive. One resident stays free for hand deliveries.
/// </summary>
public static class Workforce
{
    /// <summary>One resident stays free to dispatch a manual delivery.</summary>
    public const long HandDeliveryReserve = 1;

    /// <summary>Works out the assignment and applies it: decreases first, so every increase fits the free workers.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="researchLimit">An optional staffing target for a scripted scenario.</param>
    public static void Assign(Turn turn, int researchLimit = int.MaxValue)
    {
        CityState city = turn.City;
        long pool = CityQueries.WorkersProvided(city, turn.Content) - city.Trips.Count - HandDeliveryReserve;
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
                int give = (int)Math.Clamp(pool, 0, max);
                desired[building.Id] = give;
                pool -= give;
            }
            else
            {
                producers.Add((building, max, turn.Chain.IndexOf(building.TypeId)));
            }
        }

        if (science is not null && researchCapacity > 0)
        {
            int reserve = city.CompletedResearch.Count == 0 ? researchCapacity : 1;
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
