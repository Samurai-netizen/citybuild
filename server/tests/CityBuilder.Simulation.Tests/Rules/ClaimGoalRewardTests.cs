using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// <c>GoalRules.ClaimGoalReward</c> (<c>04</c> sections 8 and 20, M1-04) on <see cref="ChronicleContent"/>: chapter 1 has g_hut (10 gold),
/// g_wood (5 gold) and g_carpentry (the lamp); chapter 2 g_paths (7 gold), g_route and g_camp2 (20 gold). A completed goal's reward is
/// paid once, at the clock: its coins into the purse (named as refunded, the ledger's <c>REWARD_GOAL</c>), its decoration into the owned
/// decorations. A refused claim changes nothing.
/// </summary>
public sealed class ClaimGoalRewardTests
{
    /// <summary>A completed goal's coins go into the purse, named as refunded gold, and the goal is claimed at the clock.</summary>
    [Fact]
    public void ClaimGoalReward_CompletedGoal_PaysItsCoinsAndMarksItClaimed()
    {
        CityState city = ChronicleCity(purse: 3, completed: ["g_hut"]);

        RulesAssert.Moved(Claim(city, "g_hut"), spent: "", refunded: "gold=10");

        Assert.True(city.Chronicle.TryGetGoal(new GoalId("g_hut"), out GoalRecord? record));
        Assert.Equal((13L, 500L, (long?)1000), (city.Purse, record.CompletedAt, record.ClaimedAt));
    }

    /// <summary>A goal with a decoration and no coins gives one of the decoration, moves no item and leaves the purse alone.</summary>
    [Fact]
    public void ClaimGoalReward_GoalWithDecoration_GivesTheDecoration()
    {
        CityState city = ChronicleCity(purse: 3, completed: ["g_carpentry"]);

        RulesAssert.Moved(Claim(city, "g_carpentry"), spent: "", refunded: "");

        Assert.Equal([("lamp", 1L)], city.OwnedDecorations.Select(pair => (pair.Key.Value, pair.Value)));
        Assert.Equal(3, city.Purse);
    }

    /// <summary>A decoration the city already owns is counted up, not replaced (M1-05's caravans give more of one).</summary>
    [Fact]
    public void ClaimGoalReward_DecorationAlreadyOwned_CountsItUp()
    {
        CityState city = ChronicleCity(completed: ["g_carpentry"], decorations: [("flag", 1), ("lamp", 2)]);

        RulesAssert.Ok(Claim(city, "g_carpentry"));

        Assert.Equal([("flag", 1L), ("lamp", 3L)], city.OwnedDecorations.Select(pair => (pair.Key.Value, pair.Value)));
    }

    /// <summary>A goal of an earlier chapter can still be claimed after the next chapter opened (a chapter opens on completion, decision 3).</summary>
    [Fact]
    public void ClaimGoalReward_GoalOfAFinishedChapter_IsPaid()
    {
        CityState city = ChronicleCity(chapter: 2, completed: ["g_hut", "g_wood", "g_carpentry"]);

        RulesAssert.Moved(Claim(city, "g_wood"), spent: "", refunded: "gold=5");

        Assert.Equal(5, city.Purse);
    }

    /// <summary>The second claim of a goal is refused with <c>GOAL_ALREADY_CLAIMED</c> and pays nothing again.</summary>
    [Fact]
    public void ClaimGoalReward_SecondClaim_IsRefusedAsAlreadyClaimed()
    {
        CityState city = ChronicleCity(completed: ["g_hut"]);
        RulesAssert.Ok(Claim(city, "g_hut"));

        RulesAssert.Rejected(MutationErrorCode.GoalAlreadyClaimed, city, target => Claim(target, "g_hut"));
        Assert.Equal(10, city.Purse);
    }

    /// <summary>A goal of the open chapter that is not completed yet is refused with <c>GOAL_NOT_COMPLETED</c>.</summary>
    [Fact]
    public void ClaimGoalReward_OpenGoal_IsRefusedAsNotCompleted()
    {
        CityState city = ChronicleCity(completed: ["g_hut"]);

        RulesAssert.Rejected(MutationErrorCode.GoalNotCompleted, city, target => Claim(target, "g_wood"));
    }

    /// <summary>A goal of a chapter not opened yet is refused with <c>GOAL_NOT_COMPLETED</c>, like any goal not completed.</summary>
    [Fact]
    public void ClaimGoalReward_GoalOfAChapterNotOpened_IsRefusedAsNotCompleted()
    {
        CityState city = ChronicleCity(completed: ["g_hut"]);

        RulesAssert.Rejected(MutationErrorCode.GoalNotCompleted, city, target => Claim(target, "g_paths"));
    }

    /// <summary>A goal id the content's Chronicle doesn't have is refused with <c>UNKNOWN_GOAL</c>.</summary>
    [Fact]
    public void ClaimGoalReward_UnknownGoal_IsRefusedAsUnknown()
    {
        CityState city = ChronicleCity(completed: ["g_hut"]);

        RulesAssert.Rejected(MutationErrorCode.UnknownGoal, city, target => Claim(target, "g_castle"));
    }

    /// <summary>On content without a Chronicle every goal is unknown.</summary>
    [Fact]
    public void ClaimGoalReward_ContentWithoutChronicle_IsRefusedAsUnknown()
    {
        CityState city = City();

        RulesAssert.Rejected(MutationErrorCode.UnknownGoal, city, target => GoalRules.ClaimGoalReward(target, TestContent, new GoalId("g_hut")));
    }

    /// <summary>The claim's coins are no production: the closing advance after it completes no goal and counts nothing (<c>04</c> section 20).</summary>
    [Fact]
    public void ClaimGoalReward_ThenClosingAdvance_CountsNoProductionAndCompletesNothing()
    {
        CityState city = ChronicleCity(completed: ["g_hut"]);
        RulesAssert.Ok(Claim(city, "g_hut"));

        SettlementReport report = Simulator.Advance(city, ChronicleContent, 0);

        Assert.Empty(report.CompletedGoals);
        Assert.Empty(city.Chronicle.Produced);
        Assert.Equal(["g_hut"], city.Chronicle.Goals.Select(goal => goal.Id.Value));
    }

    /// <summary>The city refuses an owned decoration with a count below 1, or one listed twice, when it is restored.</summary>
    [Fact]
    public void CityState_OwnedDecorationBelowOneOrTwice_Throws()
    {
        Assert.Throws<ArgumentException>(() => City(decorations: [("lamp", 0)]));
        Assert.Throws<ArgumentException>(() => City(decorations: [("lamp", 1), ("lamp", 2)]));
    }

    /// <summary>Claims a goal of <see cref="ChronicleContent"/> by its id text.</summary>
    private static MutationResult Claim(CityState city, string goalId) => GoalRules.ClaimGoalReward(city, ChronicleContent, new GoalId(goalId));

    /// <summary>
    /// A city at clock 1000 with nothing built, its Chronicle at <paramref name="chapter"/> with <paramref name="completed"/> completed at 500
    /// and none claimed, and the given purse and owned decorations.
    /// </summary>
    private static CityState ChronicleCity(
        long purse = 0, int chapter = 1, string[]? completed = null, (string Id, long Count)[]? decorations = null) =>
        City(
            purse: purse,
            chronicle: new ChronicleState(
                chapter, (completed ?? []).Select(id => new GoalRecord(new GoalId(id), 500)), null, null, 0, 0, townNamed: false),
            decorations: decorations);
}
