#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Chronicle
{
    /// <summary>
    /// The words of a Chronicle goal (M1-04): what to do, from its condition and the content's names (<c>Build a Cottage</c>, <c>Produce 10
    /// Logs</c>), and what it pays (<c>200 Coins · Banner</c>). Plain English until M1-07 brings the advisors' lines and the localized strings
    /// (M1-04 decision 26). Pure code.
    /// </summary>
    public static class GoalText
    {
        /// <summary>The joint between the coins and the decoration of a reward.</summary>
        private const string RewardJoint = " · ";

        /// <summary>What the player does to complete <paramref name="goal"/>.</summary>
        /// <param name="content">The content the names come from.</param>
        /// <param name="goal">The goal.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string Of(GameContent content, GoalDefinition goal)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            GoalCondition condition = (goal ?? throw new ArgumentNullException(nameof(goal))).Condition;
            long count = condition.Count;
            string level = condition.MinLevel.ToString(CultureInfo.InvariantCulture);
            switch (condition.Kind)
            {
                case GoalConditionKind.TownNamed:
                    return "Name the town";
                case GoalConditionKind.BuildingCount:
                    return BuildingSentence(content, condition.Building, condition.MinLevel, count);
                case GoalConditionKind.Produced:
                    return "Produce " + Number(count) + " " + (condition.Item == null ? string.Empty : ItemText.ItemName(content, condition.Item.Value));
                case GoalConditionKind.ResearchDone:
                    return "Research " + ResearchName(content, condition.Research);
                case GoalConditionKind.RoadTiles:
                    return condition.Bridges
                        ? count == 1 ? "Build a bridge" : "Build " + Number(count) + " bridge tiles"
                        : count == 1 ? "Lay a road tile" : "Lay " + Number(count) + " road tiles";
                case GoalConditionKind.RoutesSet:
                    return count == 1 ? "Set a courier route" : "Set " + Number(count) + " courier routes";
                case GoalConditionKind.OrdersFulfilled:
                    return count == 1 ? "Fulfil a merchant order" : "Fulfil " + Number(count) + " merchant orders";
                case GoalConditionKind.CaravansFulfilled:
                    return count == 1 ? "Fulfil a caravan" : "Fulfil " + Number(count) + " caravans";
                case GoalConditionKind.EveryTypeAtLevel:
                    return "Every building type at level " + level;
                default:
                    return goal.Id.Value;
            }
        }

        /// <summary>What <paramref name="goal"/> pays: its coins in the currency's name, its decoration's name, or both; empty for neither.</summary>
        /// <param name="content">The content the names come from.</param>
        /// <param name="goal">The goal.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static string Reward(GameContent content, GoalDefinition goal)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (goal == null)
            {
                throw new ArgumentNullException(nameof(goal));
            }

            string coins = goal.Coins > 0 ? Number(goal.Coins) + " " + ItemText.ItemName(content, content.Currency) : string.Empty;
            string decoration = string.Empty;
            if (goal.Decoration != null)
            {
                decoration = content.TryGetDecoration(goal.Decoration.Value, out DecorationDefinition? definition) ? definition.Name : goal.Decoration.Value.Value;
            }

            return coins.Length > 0 && decoration.Length > 0 ? coins + RewardJoint + decoration : coins + decoration;
        }

        /// <summary>
        /// <c>Build a Cottage</c>, <c>Build 2 × Farm</c>, <c>Woodcutter's Hut at level 2</c>, <c>Any building at level 3</c>: the sentence of a
        /// building count, by whether it names a type, asks for more than level 1 and more than one.
        /// </summary>
        private static string BuildingSentence(GameContent content, BuildingTypeId? type, int minLevel, long count)
        {
            string level = minLevel.ToString(CultureInfo.InvariantCulture);
            if (type == null)
            {
                return count == 1 ? "Any building at level " + level : Number(count) + " buildings at level " + level;
            }

            string name = content.TryGetBuilding(type.Value, out BuildingDefinition? definition) ? definition.Name : type.Value.Value;
            if (minLevel > 1)
            {
                return (count == 1 ? name : Number(count) + " × " + name) + " at level " + level;
            }

            return count == 1 ? "Build " + Article(name) + " " + name : "Build " + Number(count) + " × " + name;
        }

        /// <summary>The research's name, or its id when the content does not know it.</summary>
        private static string ResearchName(GameContent content, ResearchId? research)
        {
            if (research == null)
            {
                return string.Empty;
            }

            return content.TryGetResearch(research.Value, out ResearchDefinition? definition) ? definition.Name : research.Value.Value;
        }

        /// <summary><c>an</c> before a name that starts with a vowel, else <c>a</c>.</summary>
        private static string Article(string name)
        {
            return name.Length > 0 && "AEIOUaeiou".IndexOf(name[0]) >= 0 ? "an" : "a";
        }

        /// <summary>A whole number without separators, as the rest of the UI writes counts.</summary>
        private static string Number(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
