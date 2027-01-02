using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Strategies;

/// <summary>Plays the founding catalog from an empty field without claiming Chronicle rewards.</summary>
internal static class FoundingTown
{
    /// <summary>Opens the wood chain and trade, then maintains staffing and deliveries.</summary>
    internal static void Act(Turn turn, FoundingDefinition founding, StrategyKind strategy)
    {
        if (turn.Actions.HasMadeSale)
        {
            FoundingEconomy.Act(turn, founding, strategy);
            return;
        }

        if (CityQueries.ScienceBuilding(turn.City, turn.Content) is not null && turn.City.ActiveResearch is null
            && turn.AvailableResearch().FirstOrDefault(node => node.Id.Value == "trade_charter") is { } trade
            && turn.City.Purse >= turn.CoinsOfResearch(trade))
        {
            turn.Actions.StartResearch(trade.Id);
        }

        PlaceOpeningBuilding(turn, founding);
        Workforce.Assign(turn);
        Logistics.Run(turn);
    }

    /// <summary>Builds the Hall, cottage, wood supply, Scriptorium, and Trading Post in order.</summary>
    private static void PlaceOpeningBuilding(Turn turn, FoundingDefinition founding)
    {
        if (turn.City.Buildings.Any(building => !building.IsBuilt))
        {
            return;
        }

        IEnumerable<BuildingTypeId> types = new[] { founding.Hall, founding.Cottage }
            .Concat(turn.Chain.ChainTypes.Where(type => !ContentChain.Outputs(type).Contains(turn.Content.Currency)).Select(type => type.Id))
            .Concat(turn.Content.Buildings.Where(type => type.Kind == BuildingKind.Science).Select(type => type.Id))
            .Concat(turn.Chain.ChainTypes.Where(type => ContentChain.Outputs(type).Contains(turn.Content.Currency)).Select(type => type.Id));
        foreach (BuildingTypeId id in types)
        {
            if (CityQueries.CountOfType(turn.City, id) > 0)
            {
                continue;
            }

            if (turn.Content.TryGetBuilding(id, out BuildingDefinition? type) && CityQueries.IsUnlocked(turn.City, turn.Content, id)
                && turn.City.Purse >= turn.CoinsOf(type.Cost)
                && Construction.FindBestTile(turn.City, turn.Content, type) is { } site)
            {
                turn.Actions.Place(id, site.X, site.Y);
            }

            return;
        }
    }
}
