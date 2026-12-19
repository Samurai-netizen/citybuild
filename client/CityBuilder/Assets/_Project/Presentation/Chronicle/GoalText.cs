#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Presentation.Localization;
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
                    return Loc.Get("goal.town_named");
                case GoalConditionKind.BuildingCount:
                    return BuildingSentence(content, condition.Building, condition.MinLevel, count);
                case GoalConditionKind.Produced:
                    return Loc.Format("goal.produced", Number(count), condition.Item == null ? string.Empty : ItemText.ItemName(content, condition.Item.Value));
                case GoalConditionKind.ResearchDone:
                    return Loc.Format("goal.research_done", ResearchName(content, condition.Research));
                case GoalConditionKind.RoadTiles:
                    return condition.Bridges
                        ? Loc.Plural("goal.bridge", count)
                        : Loc.Plural("goal.road", count);
                case GoalConditionKind.RoutesSet:
                    return Loc.Plural("goal.route", count);
                case GoalConditionKind.OrdersFulfilled:
                    return Loc.Plural("goal.order", count);
                case GoalConditionKind.CaravansFulfilled:
                    return Loc.Plural("goal.caravan", count);
                case GoalConditionKind.EveryTypeAtLevel:
                    return Loc.Format("goal.every_type_at_level", level);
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
                decoration = Loc.DecorationName(content, goal.Decoration.Value);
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
                return Loc.Plural("goal.any_building_level", count, level);
            }

            string name = Loc.BuildingName(content, type.Value);
            if (minLevel > 1)
            {
                return count == 1
                    ? Loc.Format("goal.building_level_one", name, level)
                    : Loc.Format("goal.building_level_many", Number(count), name, level);
            }

            if (count == 1)
            {
                return Loc.Format(ArticleKey(name), name);
            }

            return Loc.Format("goal.build_many", Number(count), name);
        }

        /// <summary>The research's localized name, or empty when null.</summary>
        private static string ResearchName(GameContent content, ResearchId? research)
        {
            return research == null ? string.Empty : Loc.ResearchName(content, research.Value);
        }

        /// <summary><c>goal.build_one_an</c> before a name starting with an English vowel, else <c>goal.build_one_a</c>.</summary>
        private static string ArticleKey(string name)
        {
            return name.Length > 0 && "AEIOUaeiou".IndexOf(name[0]) >= 0 ? "goal.build_one_an" : "goal.build_one_a";
        }

        /// <summary>A whole number without separators, as the rest of the UI writes counts.</summary>
        private static string Number(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
