#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// What a Chronicle goal's condition reads from a city (<c>04</c> section 20, M1-04): how far the city is and how far it must get. The
    /// engine completes a goal of the open chapter when <see cref="Current"/> reaches <see cref="Target"/>; the snapshot shows both as the
    /// goal's progress. Built buildings count, not ones constructing or queued; an upgrading building counts at its current level.
    /// </summary>
    public static class ChronicleQueries
    {
        /// <summary>Whether the chapter is accessible to the player, including the Charter epilogue and past regular chapters.</summary>
        public static bool IsChapterOpen(CityState city, GameContent content, int chapter) =>
            chapter > 0 && chapter <= content.Chapters.Count
            && (content.Chapters[chapter - 1].OpensWithCharter ? city.CharteredAt.HasValue : city.Chronicle.OpenChapter >= chapter);

        /// <summary>The counter for a single condition, or how many conditions are met for a combined goal.</summary>
        public static long Current(CityState city, GameContent content, GoalDefinition goal)
        {
            if (goal.Conditions.Count == 1)
            {
                return CurrentOf(city, content, goal.Chapter, goal.Condition);
            }

            return CountMet(city, content, goal);
        }

        /// <summary>The required counter for a single condition, or the number of conditions in a combined goal.</summary>
        public static long Target(CityState city, GameContent content, GoalDefinition goal) =>
            goal.Conditions.Count == 1 ? TargetOf(city, content, goal.Condition) : goal.Conditions.Count;

        /// <summary>Whether the city meets every condition of the goal at the same time.</summary>
        public static bool IsMet(CityState city, GameContent content, GoalDefinition goal) =>
            CountMet(city, content, goal) == goal.Conditions.Count;

        /// <summary>Counts the conditions met now, allowing a zero survey target when there was no land left at the Charter.</summary>
        private static int CountMet(CityState city, GameContent content, GoalDefinition goal)
        {
            int met = 0;
            for (int index = 0; index < goal.Conditions.Count; index++)
            {
                GoalCondition condition = goal.Conditions[index];
                if (condition.Scope == GoalCounterScope.Charter && city.Chronicle.CharterBaseline is null)
                {
                    continue;
                }

                long target = TargetOf(city, content, condition);
                if ((target > 0 || condition.Kind == GoalConditionKind.TilesDiscovered)
                    && CurrentOf(city, content, goal.Chapter, condition) >= target)
                {
                    met++;
                }
            }

            return met;
        }

        /// <summary>Reads the current value for one condition using its declared counting window.</summary>
        private static long CurrentOf(CityState city, GameContent content, int chapter, GoalCondition condition)
        {
            ChronicleState chronicle = city.Chronicle;
            if (condition.Scope == GoalCounterScope.Charter && chronicle.CharterBaseline is null)
            {
                return 0;
            }

            switch (condition.Kind)
            {
                case GoalConditionKind.TownNamed:
                    return chronicle.TownNamed ? 1 : 0;
                case GoalConditionKind.BuildingCount:
                    return CountBuilt(city, condition.Building, condition.MinLevel);
                case GoalConditionKind.Produced:
                    // The content reader requires an item for every production or supply condition.
                    ItemId item = condition.Item!.Value;
                    if (condition.Scope == GoalCounterScope.City)
                    {
                        return chronicle.ProducedOf(item);
                    }

                    return chapter == chronicle.OpenChapter ? chronicle.ProducedInChapter(item) : 0;
                case GoalConditionKind.ResearchDone:
                    return city.HasCompletedResearch(condition.Research!.Value) ? 1 : 0;
                case GoalConditionKind.RoadTiles:
                    return CountRoads(city, condition.Bridges);
                case GoalConditionKind.RoutesSet:
                    return city.Routes.Count;
                case GoalConditionKind.OrdersFulfilled:
                    return condition.Scope == GoalCounterScope.Charter
                        ? chronicle.OrdersFulfilled - chronicle.CharterBaseline!.OrdersFulfilled : chronicle.OrdersFulfilled;
                case GoalConditionKind.CaravansFulfilled:
                    return chronicle.CaravansFulfilled;
                case GoalConditionKind.SuppliesDelivered:
                    return chronicle.SupplyDeliveredOf(condition.Item!.Value);
                case GoalConditionKind.UpkeepConsumed:
                    return chronicle.UpkeepConsumedOf(condition.Item!.Value, condition.Scope);
                case GoalConditionKind.TilesDiscovered:
                    // Validation requires a survey map and an area with land for this condition.
                    char area = condition.Area!.Value;
                    int discovered = CountDiscovered(city.Survey, content.Map!, area);
                    return condition.Scope == GoalCounterScope.Charter ? discovered - chronicle.CharterBaseline!.DiscoveriesIn(area) : discovered;
                default:
                    return CountTypesAtLevel(city, content, condition.MinLevel, countMet: true);
            }
        }

        /// <summary>Computes a condition's fixed or city-dependent target.</summary>
        private static long TargetOf(CityState city, GameContent content, GoalCondition condition)
        {
            if (condition.Kind == GoalConditionKind.EveryTypeAtLevel)
            {
                return CountTypesAtLevel(city, content, condition.MinLevel, countMet: false);
            }

            if (condition.Kind == GoalConditionKind.TilesDiscovered && condition.Scope == GoalCounterScope.Charter
                && city.Chronicle.CharterBaseline is CharterGoalBaseline baseline)
            {
                // Both the area and the survey map were validated for the condition.
                char area = condition.Area!.Value;
                return Math.Min(condition.Count, content.Map!.SurveyableTilesIn(area) - baseline.DiscoveriesIn(area));
            }

            return condition.Count;
        }

        /// <summary>Counts surveyed tiles belonging to the requested area, excluding water and start land.</summary>
        private static int CountDiscovered(SurveyState survey, MapDefinition map, char area)
        {
            int count = 0;
            for (int index = 0; index < survey.Discovered.Count; index++)
            {
                SurveyTile tile = survey.Discovered[index];
                if (map.IsSurveyableLand(tile.X, tile.Y) && map.AreaAt(tile.X, tile.Y) == area)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>The built buildings of the type (any type when null) at the level or above.</summary>
        private static long CountBuilt(CityState city, BuildingTypeId? type, int minLevel)
        {
            long count = 0;
            IReadOnlyList<Building> buildings = city.Buildings;
            for (int index = 0; index < buildings.Count; index++)
            {
                Building building = buildings[index];
                if (IsBuilt(building) && building.Level >= minLevel && (!type.HasValue || building.TypeId == type.Value))
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Whether a building stands built: not a construction (site or timer) and not a queued construction.</summary>
        private static bool IsBuilt(Building building) => building.Phase != BuildingPhase.Constructing && building.Phase != BuildingPhase.Queued;

        /// <summary>The road tiles of one kind: bridges, or roads on land.</summary>
        private static long CountRoads(CityState city, bool bridges)
        {
            long count = 0;
            IReadOnlyList<RoadTile> roads = city.Roads;
            for (int index = 0; index < roads.Count; index++)
            {
                if (roads[index].IsBridge == bridges)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// The building types of the city's era or earlier that can reach the level: all of them, or (with <paramref name="countMet"/>) those
        /// with a built building at the level or above.
        /// </summary>
        private static long CountTypesAtLevel(CityState city, GameContent content, int minLevel, bool countMet)
        {
            long count = 0;
            IReadOnlyList<BuildingDefinition> types = content.Buildings;
            for (int index = 0; index < types.Count; index++)
            {
                BuildingDefinition type = types[index];
                if (type.Era <= city.Era && type.MaxLevel >= minLevel && (!countMet || CountBuilt(city, type.Id, minLevel) > 0))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
