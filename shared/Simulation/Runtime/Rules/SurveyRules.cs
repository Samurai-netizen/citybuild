#nullable enable
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>Validates changes to a city's survey queue and determines which frontier tiles can be reached.</summary>
    public static class SurveyRules
    {
        /// <summary>Moves to a neighboring tile across a shared edge.</summary>
        private static readonly (int X, int Y)[] _steps = { (-1, 0), (1, 0), (0, -1), (0, 1) };

        /// <summary>Replaces the station's pending tiles in the player's chosen order.</summary>
        public static MutationResult SetQueue(CityState city, GameContent content, int buildingId, IReadOnlyList<SurveyTile> tiles)
        {
            if (!city.TryGetBuilding(buildingId, out Building? building))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingNotFound);
            }

            SurveyDefinition? survey = content.Map?.Survey;
            if (survey is null || CityQueries.DefinitionOf(content, building.TypeId).Kind != BuildingKind.SurveyStation)
            {
                return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
            }

            if (!building.IsBuilt)
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingBusy);
            }

            MutationResult result = ValidateQueue(city, content, building.Level, tiles);
            if (result.IsOk)
            {
                city.Survey.SetQueue(tiles);
            }

            return result;
        }

        /// <summary>Checks an ordered survey plan without modifying the city.</summary>
        public static MutationResult ValidateQueue(CityState city, GameContent content, int level, IReadOnlyList<SurveyTile> tiles)
        {
            MapDefinition? map = content.Map;
            SurveyDefinition? survey = map?.Survey;
            if (survey is null || level < 1 || level > survey.QueueLimits.Count || tiles.Count > survey.QueueLimits[level - 1])
            {
                return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
            }

            var preceding = new HashSet<SurveyTile>();
            foreach (SurveyTile tile in tiles)
            {
                if (tile.X < 0 || tile.X >= map!.Width || tile.Y < 0 || tile.Y >= survey.SurveyableRows)
                {
                    return MutationResult.Rejected(MutationErrorCode.OutOfBounds);
                }

                if (map.TerrainAt(tile.X, tile.Y) == Terrain.Water)
                {
                    return MutationResult.Rejected(MutationErrorCode.TerrainBlocked);
                }

                if (preceding.Contains(tile) || CityQueries.IsLandOpen(city, content, tile.X, tile.Y))
                {
                    return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
                }

                if (!HasFrontier(city, content, tile, preceding, allowBridge: true))
                {
                    return MutationResult.Rejected(MutationErrorCode.LandClosed);
                }

                preceding.Add(tile);
            }

            return MutationResult.Ok;
        }

        /// <summary>Whether a bridge can start from open land next to its water tile.</summary>
        public static bool CanReachBridgeTile(CityState city, GameContent content, int x, int y) =>
            content.Map?.Survey is SurveyDefinition survey && y < survey.SurveyableRows
                && content.TerrainAt(x, y) == Terrain.Water
                && HasFrontier(city, content, new SurveyTile(x, y), null, allowBridge: false);

        /// <summary>Whether the active tile borders usable land or an actual bridge right now.</summary>
        internal static bool CanWorkTile(CityState city, GameContent content, SurveyTile tile) =>
            HasFrontier(city, content, tile, null, allowBridge: true);

        /// <summary>Checks the four adjoining tiles, including earlier queue entries during planning.</summary>
        private static bool HasFrontier(CityState city, GameContent content, SurveyTile tile, HashSet<SurveyTile>? preceding, bool allowBridge)
        {
            foreach ((int dx, int dy) in _steps)
            {
                int x = tile.X + dx;
                int y = tile.Y + dy;
                if (x < 0 || y < 0 || x >= content.Rules.GridWidth || y >= content.Rules.GridHeight)
                {
                    continue;
                }

                if (content.TerrainAt(x, y) == Terrain.Water)
                {
                    if (allowBridge && city.TryGetRoad(x, y, out RoadTile road) && road.IsBridge)
                    {
                        return true;
                    }
                }
                else if (CityQueries.IsLandOpen(city, content, x, y) || preceding?.Contains(new SurveyTile(x, y)) == true)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
