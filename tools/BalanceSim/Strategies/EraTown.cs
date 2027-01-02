using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Strategies;

/// <summary>One town layout and supply plan for comparing research orders on Chronicle content.</summary>
internal static class EraTown
{
    /// <summary>Policy targets. Two wood lines keep supplying planks while one mill or hut upgrades.</summary>
    private static readonly string[] _buildOrder =
    [
        "scriptorium", "woodcutter", "sawmill", "trading_post", "courier_station",
        "courier_station", "woodcutter", "sawmill", "trading_post", "warehouse",
        "quarry", "stonemason", "survey_station", "farm", "farm", "windmill", "bakery", "town_hall",
    ];

    /// <summary>Balanced opens the stone and bread chains early and improves transport between unlocks.</summary>
    private static readonly string[] _priorities =
    [
        "trade_charter", "stone_cutting", "storehouses", "sturdy_boots", "land_survey", "bridge_building",
        "open_fields", "milling", "sharp_axes", "frame_saw", "timber_framing", "masonry",
    ];

    /// <summary>Play one decision tick. Claim before spending, then collect any rewards just earned.</summary>
    internal static void Act(Turn turn, StrategyKind strategy)
    {
        if (!turn.City.Chronicle.TownNamed)
        {
            turn.Actions.RenameTown("Oakford");
        }

        Claim(turn);
        Orders.Fulfil(turn);
        Research(turn, strategy);
        Roads(turn);
        Survey(turn);
        while (turn.HasFreeBuilder() && Build(turn))
        {
            // A second builder can start in the same decision tick.
        }

        Workforce.Assign(turn);
        Logistics.Run(turn);
        Claim(turn);
    }

    /// <summary>Keep one post selling and use the next as an order store where planks accumulate.</summary>
    internal static Building? OrderPost(Turn turn) => turn.Content.Orders is { } orders
        ? turn.City.Buildings.Where(building => building.IsBuilt && building.TypeId == orders.Building).Skip(1).FirstOrDefault()
        : null;

    /// <summary>Collect a completed goal exactly once, including any from earlier chapters.</summary>
    private static void Claim(Turn turn)
    {
        foreach (GoalRecord goal in turn.City.Chronicle.Goals.Where(goal => !goal.ClaimedAt.HasValue).ToArray())
        {
            turn.Actions.ClaimGoalReward(goal.Id);
        }
    }

    /// <summary>Skip nodes whose goods have no producer yet. Always leave enough to open the coin chain.</summary>
    private static void Research(Turn turn, StrategyKind strategy)
    {
        if (turn.City.ActiveResearch is not null || CityQueries.ScienceBuilding(turn.City, turn.Content) is null)
        {
            return;
        }

        if (turn.City.Chronicle.OpenChapter == 1)
        {
            // The Chronicle gate and first sales both require Trade Charter even when another node has the same price.
            ResearchDefinition? charter = turn.AvailableResearch().FirstOrDefault(node => node.Id.Value == "trade_charter");
            if (charter is not null && turn.City.Purse >= turn.CoinsOfResearch(charter))
            {
                turn.Actions.StartResearch(charter.Id);
            }

            return;
        }

        var available = turn.AvailableResearch().Where(node => CanSupply(turn, node.Cost));
        ResearchDefinition? next = ChooseResearch(turn, available, strategy);
        if (next is null)
        {
            return;
        }

        long reserve = turn.City.CompletedResearch.Count == 0 ? 0 : Construction.BasicReserve(turn);
        if (turn.City.Purse >= turn.CoinsOfResearch(next) + reserve)
        {
            turn.Actions.StartResearch(next.Id);
        }
    }

    /// <summary>Ranks eligible Era I research according to the policy, with cheapest-first ties.</summary>
    internal static ResearchDefinition? ChooseResearch(Turn turn, IEnumerable<ResearchDefinition> available, StrategyKind strategy) =>
        strategy switch
        {
            StrategyKind.GreedyCoins => available.OrderByDescending(turn.Chain.HelpsCoins).FirstOrDefault(),
            StrategyKind.Balanced => available.OrderBy(Priority).FirstOrDefault(),
            _ => available.FirstOrDefault(),
        };

    /// <summary>Unlisted nodes follow the main branches in cheapest-first order.</summary>
    private static int Priority(ResearchDefinition node)
    {
        int index = Array.IndexOf(_priorities, node.Id.Value);
        return index < 0 ? _priorities.Length : index;
    }

    /// <summary>Goods for a project must have a source in the town.</summary>
    internal static bool CanSupply(Turn turn, IReadOnlyList<ItemQuantity> cost) =>
        cost.All(part => part.Item == turn.Content.Currency || turn.City.Buildings.Any(building =>
            building.IsBuilt && ContentChain.Outputs(turn.DefinitionOf(building)).Contains(part.Item)));

    /// <summary>Grow each unlocked chain, provide housing, then pursue the Chronicle upgrades.</summary>
    private static bool Build(Turn turn)
    {
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (string id in _buildOrder)
        {
            if (id == "courier_station" && turn.City.Chronicle.OpenChapter == 1)
            {
                return false;
            }

            counts[id] = counts.GetValueOrDefault(id) + 1;
            if (!turn.Content.TryGetBuilding(new BuildingTypeId(id), out BuildingDefinition? type)
                || Construction.Count(turn, type) >= counts[id] || !Construction.IsUnlocked(turn, type)
                || !CanSupply(turn, type.Cost))
            {
                continue;
            }

            if (type.Site == BuildingSite.FertileSoil && !turn.City.Roads.Any(road => road.IsBridge))
            {
                continue;
            }

            if (turn.City.Chronicle.OpenChapter > 1 && turn.Chain.Station is { } station
                && NeedsStation(turn, type, station))
            {
                type = station;
            }

            return Construction.TryPlace(turn, Construction.WithHouseIfShort(turn, type), 0);
        }

        foreach (string id in new[] { "woodcutter", "sawmill", "house", "town_hall" })
        {
            Building? building = turn.City.Buildings.FirstOrDefault(candidate => candidate.TypeId.Value == id);
            if (building is null || !Construction.CanUpgrade(turn, building))
            {
                continue;
            }

            if (id is "woodcutter" or "sawmill" && building.Level > 1)
            {
                continue;
            }

            return Construction.TryUpgrade(turn, building, 0);
        }

        return false;
    }

    /// <summary>Reserve one courier per distinct good and one for trips before adding producers.</summary>
    private static bool NeedsStation(Turn turn, BuildingDefinition next, BuildingDefinition station)
    {
        if (next.Kind != BuildingKind.Producer)
        {
            return false;
        }

        int goods = turn.City.Buildings.Select(turn.DefinitionOf).Append(next).SelectMany(ContentChain.Outputs)
            .Where(item => item != turn.Content.Currency).Distinct().Count();
        return Construction.Count(turn, station) * station.GetLevel(1).MaxWorkers <= goods;
    }

    /// <summary>Lay goal roads near town and a bridge once research permits a crossing.</summary>
    private static void Roads(Turn turn)
    {
        ChapterDefinition chapter = turn.Content.Chapters[turn.City.Chronicle.OpenChapter - 1];
        foreach (GoalDefinition goal in chapter.Goals.Where(goal => goal.Condition.Kind == GoalConditionKind.RoadTiles))
        {
            if (ChronicleQueries.IsMet(turn.City, turn.Content, goal))
            {
                continue;
            }

            bool bridge = goal.Condition.Bridges;
            if (bridge && !CityQueries.IsBridgeUnlocked(turn.City, turn.Content))
            {
                continue;
            }

            // An unlocked bridge always has a content definition.
            long coins = turn.CoinsOf(bridge ? turn.Content.Bridge!.Cost : turn.Content.GetRoadLevel(1).Cost);
            foreach ((int x, int y) in RoadSites(turn, bridge))
            {
                if (turn.City.Purse < coins || ChronicleQueries.IsMet(turn.City, turn.Content, goal) || !turn.Actions.PlaceRoad(x, y))
                {
                    break;
                }
            }
        }
    }

    /// <summary>Opens a small approach and grows toward arable land from the existing bridge.</summary>
    internal static void Survey(Turn turn)
    {
        if (turn.Content.Map?.Survey is not SurveyDefinition survey || turn.City.Survey.Queue.Count != 0
            || turn.City.Buildings.FirstOrDefault(building => building.IsBuilt && turn.DefinitionOf(building).Kind == BuildingKind.SurveyStation) is not { } office
            || turn.City.Roads.FirstOrDefault(road => road.IsBridge) is not { IsBridge: true } bridge)
        {
            return;
        }

        if (turn.City.Survey.Discovered.Count(tile => turn.Content.TerrainAt(tile.X, tile.Y) == Terrain.Soil)
            >= _buildOrder.Count(type => type == "farm"))
        {
            if (office.AssignedWorkers > 0)
            {
                turn.Actions.AssignWorkers(office.Id, 0);
            }

            return;
        }

        int desired = survey.MinimumWorkers;
        if (office.AssignedWorkers < desired)
        {
            if (CityQueries.FreeWorkers(turn.City, turn.Content) < desired - office.AssignedWorkers)
            {
                return;
            }

            turn.Actions.AssignWorkers(office.Id, desired);
        }

        var next = from y in Enumerable.Range(0, survey.SurveyableRows)
                   from x in Enumerable.Range(bridge.X + 1, turn.Content.Rules.GridWidth - bridge.X - 1)
                   where !CityQueries.IsLandOpen(turn.City, turn.Content, x, y)
                   let tile = new SurveyTile(x, y)
                   where SurveyRules.CanWorkTile(turn.City, turn.Content, tile)
                   orderby turn.Content.TerrainAt(x, y) != Terrain.Soil, Math.Abs(x - bridge.X) + Math.Abs(y - bridge.Y)
                   select (SurveyTile?)tile;
        if (next.FirstOrDefault() is SurveyTile target)
        {
            turn.Actions.Survey(office.Id, target);
        }
    }

    /// <summary>Choose empty tiles on open land in distance order, breaking ties by row and column.</summary>
    internal static IEnumerable<(int X, int Y)> RoadSites(Turn turn, bool bridge)
    {
        Building anchor = turn.City.Buildings[0];
        return from y in Enumerable.Range(0, turn.Content.Rules.GridHeight)
               from x in Enumerable.Range(0, turn.Content.Rules.GridWidth)
               let terrain = turn.Content.TerrainAt(x, y)
               where (bridge ? terrain == Terrain.Water : terrain is Terrain.Grass or Terrain.Soil)
                   && (CityQueries.IsLandOpen(turn.City, turn.Content, x, y)
                       || (bridge && SurveyRules.CanReachBridgeTile(turn.City, turn.Content, x, y)))
                   && CityQueries.TileAt(turn.City, x, y) == TileContent.Ground
               orderby Math.Abs(x - anchor.X) + Math.Abs(y - anchor.Y)
               select (x, y);
    }
}
