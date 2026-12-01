#nullable enable

using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Chronicle
{
    /// <summary>
    /// <see cref="GoalText"/> (M1-04): the sentence of each condition kind, made from the content's names, and the reward line. Plain words
    /// until M1-07 brings the advisors' lines and the localized strings (M1-04 decision 26).
    /// </summary>
    public sealed class GoalTextTests
    {
        /// <summary>The real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>Before each test: the content.</summary>
        [SetUp]
        public void LoadContent()
        {
            _content = ChronicleTestData.Content();
        }

        /// <summary>Each condition kind of the Era I Chronicle says what to do, with the content's names and counts.</summary>
        /// <param name="goalId">The goal.</param>
        /// <param name="expected">Its sentence.</param>
        [TestCase("c1_name_town", "Name the town")]
        [TestCase("c1_cottage", "Build a Cottage")]
        [TestCase("c1_woodcutter", "Build a Woodcutter's Hut")]
        [TestCase("c4_farms", "Build 2 × Farm")]
        [TestCase("c2_woodcutter_l2", "Woodcutter's Hut at level 2")]
        [TestCase("c4_level_3", "Any building at level 3")]
        [TestCase("c1_logs", "Produce 10 Logs")]
        [TestCase("c1_first_coins", "Produce 20 Coins")]
        [TestCase("c1_trade_charter", "Research Trade Charter")]
        [TestCase("c2_roads", "Lay 8 road tiles")]
        [TestCase("c3_bridge", "Build a bridge")]
        [TestCase("c2_route", "Set a courier route")]
        [TestCase("c2_orders", "Fulfil 2 merchant orders")]
        [TestCase("c2_caravan", "Fulfil a caravan")]
        [TestCase("c5_caravans", "Fulfil 3 caravans")]
        [TestCase("c6_every_type_l3", "Every building type at level 3")]
        public void Of_EachConditionKind_SaysWhatToDo(string goalId, string expected)
        {
            Assert.That(GoalText.Of(_content, Goal(goalId)), Is.EqualTo(expected));
        }

        /// <summary>The reward line: the coins in the currency's name, the decoration's name, or both joined by a dot.</summary>
        /// <param name="goalId">The goal.</param>
        /// <param name="expected">Its reward line.</param>
        [TestCase("c1_cottage", "50 Coins")]
        [TestCase("c1_first_coins", "Well")]
        [TestCase("c2_caravan", "200 Coins · Banner")]
        [TestCase("c5_town_charter", "Duke's Statue")]
        public void Reward_IsTheCoinsAndTheDecoration(string goalId, string expected)
        {
            Assert.That(GoalText.Reward(_content, Goal(goalId)), Is.EqualTo(expected));
        }

        /// <summary>The goal of the content with the id; it must exist.</summary>
        private GoalDefinition Goal(string id)
        {
            Assert.That(_content.TryGetGoal(new GoalId(id), out GoalDefinition? goal), Is.True, id);
            return goal!;
        }
    }
}
