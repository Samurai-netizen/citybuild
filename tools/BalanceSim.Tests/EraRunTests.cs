using CityBuilder.BalanceSim.Output;
using CityBuilder.BalanceSim.Strategies;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Tests;

/// <summary>Full Era I strategy behaviour and accounting, independent of the tuning targets.</summary>
public sealed class EraRunTests
{
    /// <summary>Every player can cross the river, supply the late projects and claim the Chronicle.</summary>
    [Theory]
    [InlineData(StrategyKind.Balanced)]
    [InlineData(StrategyKind.ResearchRush)]
    [InlineData(StrategyKind.GreedyCoins)]
    public void Play_FrequentVisits_CompletesEra(StrategyKind strategy)
    {
        RunResult run = SimulationRun.Play(TestContent.Era1, SimulationRunTests.Options(strategy, "every 4h", 240));
        RunRecorder recorder = run.Recorder;
        Assert.Empty(recorder.Rejections);
        Assert.NotNull(recorder.CharterAt);
        Assert.Equal(recorder.CharterAt, recorder.ResearchTime.Intervals.Sum(interval => interval.End - interval.Start));
        Assert.Equal(6, run.City.Chronicle.OpenChapter);
        Assert.Equal(Enumerable.Range(1, 6), recorder.ChapterStarts.Keys);
        Assert.Equal(run.City.Chronicle.Goals.Where(g => g.ClaimedAt.HasValue)
            .Sum(g => run.Content.TryGetGoal(g.Id, out GoalDefinition? goal) ? goal.Coins : 0), recorder.CoinsFromGoals);
        Assert.True(recorder.CoinsProduced > 0 && recorder.CoinsFromOrders > 0);
        Assert.Equal(run.City.Purse, CityFactory.CreateStarterCity(run.Content).Purse + recorder.CoinsProduced
            + recorder.CoinsFromGoals + recorder.CoinsFromOrders - Enum.GetValues<SpendCategory>().Sum(recorder.SpentOn));
    }

    /// <summary>The opening and ledger repeat with identical input, including the first sale and reward.</summary>
    [Fact]
    public void Play_FirstDay_Repeats()
    {
        RunOptions options = SimulationRunTests.Options(StrategyKind.Balanced, "08:00,13:00,20:00 daily", 24);
        RunResult first = SimulationRun.Play(TestContent.Era1, options);
        Assert.Equal(0, first.Recorder.ChapterStarts[1]);
        Assert.InRange(first.Recorder.ChapterStarts[2], 1, options.FirstSessionSeconds);
        Assert.Empty(first.Recorder.EmptyVisits);
        string summary = SummaryMarkdown.Write(first);
        Assert.Contains("Town Charter", summary);
        Assert.Contains("Nothing affordable", summary);
        RunResult repeat = SimulationRun.Play(TestContent.Era1, options);
        Assert.Equal(summary, SummaryMarkdown.Write(repeat));
        Assert.Equal(first.Recorder.ResearchTime.Intervals.ToArray(), repeat.Recorder.ResearchTime.Intervals.ToArray());
    }

    /// <summary>Separate a single goal reward from sales and use the exact end time across a long step.</summary>
    [Fact]
    public void Advance_CrossesCharter_RecordsTimeAndOneReward()
    {
        GameContent content = TestContent.Era1;
        var charter = content.Research.Single(node => node.Effects.OfType<GrantCharterEffect>().Any());
        var city = new CityState(0, 1, 1, 0, [], [], new ActiveResearch(charter.Id, 0, 25));
        var recorder = new RunRecorder(content);
        var actions = new CityActions(city, content, recorder);
        recorder.Advance(city, 0);
        Assert.True(actions.RenameTown("Oakford"));
        GoalDefinition goal = content.Chapters[0].Goals.Single(g => g.Condition.Kind == GoalConditionKind.TownNamed);
        Assert.True(actions.ClaimGoalReward(goal.Id));
        recorder.Advance(city, 60);
        Assert.Equal(25, recorder.CharterAt);
        Assert.Equal(goal.Coins, recorder.CoinsFromGoals);
        Assert.Equal(0, recorder.CoinsProduced + recorder.CoinsFromOrders);
    }

    /// <summary>A penniless town with a cottage and unstaffed hut has idle workers and cannot buy a project.</summary>
    [Fact]
    public void Measure_NoCoins_CountsIdleTimeAndStall()
    {
        GameContent content = TestContent.Era1;
        var house = new Building(1, new BuildingTypeId("house"), 6, 6, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var hut = new Building(2, new BuildingTypeId("woodcutter"), 4, 5, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var city = new CityState(0, 1, 3, 0, [house, hut], [], null);
        var recorder = new RunRecorder(content);
        recorder.Measure(city, 90);
        recorder.Measure(CityFactory.CreateStarterCity(content), 30);
        Assert.Equal(90, recorder.NothingAffordableSeconds);
        Assert.Equal(90 * CityQueries.WorkersProvided(city, content), recorder.IdleWorkerSeconds);
        Assert.Equal(90, recorder.ProducerSeconds["woodcutter"]["NoWorkers"]);
    }
}
