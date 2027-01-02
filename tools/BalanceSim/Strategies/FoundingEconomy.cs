using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Strategies;

/// <summary>Expands trade, staffs research and opens each supply chain after the founding opening.</summary>
internal static class FoundingEconomy
{
    /// <summary>Working capacity targets for the simulator town, ordered by when the strategy prefers to add them.</summary>
    private static readonly (string Type, int Count)[] _buildTargets =
    [
        ("courier_station", 1), ("house", 2), ("quarry", 1), ("house", 3), ("woodcutter", 2),
        ("sawmill", 2), ("stonemason", 1), ("courier_station", 2), ("trading_post", 2),
        ("survey_station", 1), ("farm", 2), ("windmill", 1), ("bakery", 1),
        ("courier_station", 3), ("woodcutter", 3), ("sawmill", 3), ("house", int.MaxValue),
    ];

    /// <summary>Trades stocked offers, orders one project and prepares the next suitable research.</summary>
    internal static void Act(Turn turn, FoundingDefinition founding, StrategyKind strategy)
    {
        Orders.Fulfil(turn);
        Bridge(turn);
        EraTown.Survey(turn);
        Build(turn, founding);
        Research(turn, strategy);
        Workforce.Assign(turn with { ReserveWaitingScribe = true });
        Logistics.Run(turn);
    }

    /// <summary>Starts research whose materials have a source and prepares one successor when the catalog permits.</summary>
    private static void Research(Turn turn, StrategyKind strategy)
    {
        bool prepare = turn.City.ActiveResearch is not null;
        if ((prepare && (!turn.Content.Rules.AllowPreparedResearch || turn.DisablePreparedResearch || turn.City.PreparedResearch is not null))
            || CityQueries.ScienceBuilding(turn.City, turn.Content) is null)
        {
            return;
        }

        long stationReserve = turn.Chain.Station is { } station && Construction.Count(turn, station) == 0
            ? turn.CoinsOf(station.Cost) : 0;
        IEnumerable<ResearchDefinition> available = turn.AvailableResearch(allowPreparation: prepare)
            .Where(node => turn.City.Purse - stationReserve >= turn.CoinsOfResearch(node) && EraTown.CanSupply(turn, node.Cost));
        ResearchDefinition? next = strategy == StrategyKind.GreedyCoins && turn.City.HasCompletedResearch(new ResearchId("sharp_axes"))
            ? available.FirstOrDefault(node => node.Id.Value == "stone_cutting") ?? EraTown.ChooseResearch(turn, available, strategy)
            : EraTown.ChooseResearch(turn, available, strategy);
        if (next is not null)
        {
            turn.Actions.StartResearch(next.Id);
        }
    }

    /// <summary>Orders a reachable bridge when it opens, so the survey station can reach farm land.</summary>
    private static void Bridge(Turn turn)
    {
        if (turn.Content.Bridge is { } bridge && CityQueries.IsBridgeUnlocked(turn.City, turn.Content)
            && !turn.City.Roads.Any(road => road.IsBridge) && turn.City.Purse >= turn.CoinsOf(bridge.Cost))
        {
            foreach ((int x, int y) in EraTown.RoadSites(turn, bridge: true).Take(1))
            {
                turn.Actions.PlaceRoad(x, y);
            }
        }
    }

    /// <summary>Expands unlocked production, transport and housing, or improves an existing building when no placement is ready.</summary>
    private static void Build(Turn turn, FoundingDefinition founding)
    {
        if (turn.City.Buildings.Any(building => building.ConstructionWorkRemaining > 0))
        {
            return;
        }

        Building hall = turn.City.Buildings.First(building => building.TypeId == founding.Hall);
        foreach ((string id, int target) in _buildTargets)
        {
            if (!turn.Content.TryGetBuilding(new BuildingTypeId(id), out BuildingDefinition? type))
            {
                continue;
            }

            int count = CityQueries.CountOfType(turn.City, type.Id);
            int limit = type.Id == founding.Cottage ? founding.CottageLimits[hall.Level - 1] : type.MaxPerCity ?? int.MaxValue;
            if (count < Math.Min(limit, target) && CityQueries.IsUnlocked(turn.City, turn.Content, type.Id)
                && turn.City.Purse >= turn.CoinsOf(type.Cost) && EraTown.CanSupply(turn, type.Cost)
                && Construction.FindBestTile(turn.City, turn.Content, type) is { } site)
            {
                turn.Actions.Place(type.Id, site.X, site.Y);
                return;
            }
        }

        // Self-fed housing frees labor without creating communal bread demand before the bakery opens.
        IEnumerable<Building> candidates = turn.City.Buildings
            .Where(building => building.Level < 2 || (building.TypeId == founding.Hall && building.Level < 3))
            .OrderBy(building => building.TypeId == founding.Cottage ? 0 : building.TypeId == founding.Hall ? 1 : 2);
        foreach (Building building in candidates)
        {
            if (Construction.CanUpgrade(turn, building) && turn.City.Purse >= turn.CoinsOf(turn.DefinitionOf(building).GetLevel(building.Level + 1).UpgradeCost))
            {
                turn.Actions.Upgrade(building.Id);
                return;
            }
        }
    }
}
