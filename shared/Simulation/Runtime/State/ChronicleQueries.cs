#nullable enable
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

        /// <summary>
        /// How far the city is towards the goal now: buildings, items made since the open chapter opened (0 for a goal of another chapter),
        /// road tiles, routes, orders, caravans or types at the level; 1 or 0 for a name or a research node.
        /// </summary>
        public static long Current(CityState city, GameContent content, GoalDefinition goal)
        {
            GoalCondition condition = goal.Condition;
            ChronicleState chronicle = city.Chronicle;
            switch (condition.Kind)
            {
                case GoalConditionKind.TownNamed:
                    return chronicle.TownNamed ? 1 : 0;
                case GoalConditionKind.BuildingCount:
                    return CountBuilt(city, condition.Building, condition.MinLevel);
                case GoalConditionKind.Produced:
                    return goal.Chapter == chronicle.OpenChapter ? chronicle.ProducedInChapter(condition.Item!.Value) : 0;
                case GoalConditionKind.ResearchDone:
                    return city.HasCompletedResearch(condition.Research!.Value) ? 1 : 0;
                case GoalConditionKind.RoadTiles:
                    return CountRoads(city, condition.Bridges);
                case GoalConditionKind.RoutesSet:
                    return city.Routes.Count;
                case GoalConditionKind.OrdersFulfilled:
                    return chronicle.OrdersFulfilled;
                case GoalConditionKind.CaravansFulfilled:
                    return chronicle.CaravansFulfilled;
                default:
                    return CountTypesAtLevel(city, content, condition.MinLevel, countMet: true);
            }
        }

        /// <summary>
        /// How far the city must get for the goal: the condition's count; for every type at a level, the number of building types of the
        /// city's era or earlier that can reach it.
        /// </summary>
        public static long Target(CityState city, GameContent content, GoalDefinition goal) =>
            goal.Condition.Kind == GoalConditionKind.EveryTypeAtLevel
                ? CountTypesAtLevel(city, content, goal.Condition.MinLevel, countMet: false)
                : goal.Condition.Count;

        /// <summary>Whether the city meets the goal now (a goal with nothing to reach never is).</summary>
        public static bool IsMet(CityState city, GameContent content, GoalDefinition goal)
        {
            long target = Target(city, content, goal);
            return target > 0 && Current(city, content, goal) >= target;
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
