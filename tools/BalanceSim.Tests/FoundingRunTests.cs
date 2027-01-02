using CityBuilder.BalanceSim.Strategies;
using CityBuilder.Infrastructure.Content;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Tests;

/// <summary>Checks that the founding strategy can open trade from an empty city on the opt-in catalog.</summary>
public sealed class FoundingRunTests
{
    /// <summary>The founding content with the real construction, supply and trade rules.</summary>
    private static readonly GameContent _content =
        ContentFileLoader.Load(Path.Combine(TestContent.Root, "server", "content", "era1-founding-content.json"));

    /// <summary>The starter purse and labor pool cover the first sale without Chronicle rewards.</summary>
    [Fact]
    public void Play_EmptyFoundingField_EarnsFirstSaleWithoutRewards()
    {
        Assert.Empty(CityFactory.CreateStarterCity(_content).Buildings);

        RunResult run = SimulationRun.Play(_content, SimulationRunTests.Options(StrategyKind.Balanced, "week1-standard", 1));

        Assert.NotNull(run.Recorder.FirstCoinsAt);
        Assert.InRange(run.Recorder.FirstCoinsAt.Value, 1, 15 * 60);
        Assert.Empty(run.Recorder.Rejections);
        Assert.Equal(0, run.Recorder.CoinsFromGoals);
        Assert.All(run.City.Chronicle.Goals, goal => Assert.Null(goal.ClaimedAt));
    }

    /// <summary>The first-session scenario plays the same founding opening and records a sale without reward income.</summary>
    [Fact]
    public void FirstSession_FoundingCatalog_ReachesFirstSale()
    {
        FirstSessionResult result = FirstSessionScenario.Run(_content);
        long firstSale = Assert.IsType<long>(result.FirstCoinsAt);
        Assert.InRange(firstSale, 1, 15 * 60);
        Assert.Contains((firstSale, "sale"), result.Events);
        Assert.Null(result.FirstRewardAt);
        Assert.Empty(result.Recorder.Rejections);
    }

    /// <summary>After two days of shortage, the policy refills the pantry and stalled research and sales recover.</summary>
    [Fact]
    public void Play_AfterTwoDaysAway_RefillsPantryAndResumesWork()
    {
        RunOptions options = SimulationRunTests.Options(StrategyKind.Balanced, "week1-standard", 1);
        long firstSale = Assert.IsType<long>(SimulationRun.Play(_content, options).Recorder.FirstCoinsAt);
        CityState opening = SimulationRun.Play(_content, options with { RunSeconds = firstSale }).City;
        var city = new CityState(opening.Clock, opening.Era, opening.NextBuildingId, opening.Purse, opening.Buildings,
            opening.CompletedResearch, activeResearch: null, trips: opening.Trips, nextTripId: opening.NextTripId,
            supplies: new SupplyState(graceSecondsUsed: _content.Upkeep!.FoundingGraceSeconds));
        var research = new ResearchId("sharp_axes");
        Assert.True(CityRules.StartResearch(city, _content, research).IsOk);

        var recorder = new RunRecorder(_content);
        recorder.Advance(city, 48 * 60 * 60, absentFrom: city.Clock);
        Assert.Equal(0, city.Supplies.TimberStock);
        Assert.False(city.HasCompletedResearch(research));
        long coinsBefore = recorder.CoinsProduced;

        var actions = new CityActions(city, _content, recorder);
        var strategy = Strategy.Create(StrategyKind.Balanced);
        var turn = new Turn(city, _content, ContentChain.Of(_content), actions, IsSessionStart: true);
        for (int step = 0; step < 15 * 60 / RunOptions.PresentTickSeconds; step++)
        {
            strategy.Act(turn with { IsSessionStart = step == 0 });
            recorder.Advance(city, RunOptions.PresentTickSeconds);
        }

        Assert.True(city.Supplies.TimberStock > 0);
        Assert.True(recorder.CoinsProduced > coinsBefore);
        if (!city.HasCompletedResearch(research))
        {
            long finishes = Assert.IsType<long>(city.ActiveResearch?.EndsAt);
            recorder.Advance(city, finishes - city.Clock, absentFrom: city.Clock);
        }

        Assert.True(city.HasCompletedResearch(research));
        Assert.Empty(recorder.Rejections);
    }

    /// <summary>Each first-week policy uses preparation and grows past the opening sale through the stone chain.</summary>
    [Theory]
    [InlineData(StrategyKind.Balanced, "sturdy_boots")]
    [InlineData(StrategyKind.ResearchRush, "tally_sticks")]
    [InlineData(StrategyKind.GreedyCoins, "sharp_axes")]
    public void Play_RegularCheckIns_PreparesResearchAndOpensStone(StrategyKind kind, string firstAfterTrade)
    {
        RunResult run = SimulationRun.Play(_content, SimulationRunTests.Options(kind, "week1-standard", 24));
        Assert.Contains(new ResearchId("stone_cutting"), run.City.CompletedResearch);
        Assert.True(run.Recorder.BuildingMilestones.ContainsKey("quarry"));
        Assert.Equal(firstAfterTrade, run.Recorder.ResearchStarts[1].Research.Value);
        Assert.Contains(run.Recorder.ResearchStarts, order =>
            run.Recorder.ResearchDone.Any(done => done.Research != order.Research && done.At > order.At
                && run.Recorder.ResearchStarts.Any(active => active.Research == done.Research && active.At <= order.At)));
        Assert.Empty(run.Recorder.Rejections);
    }

    /// <summary>On standard and calm weeks the town carries staff and grain into the bread chain without failed labor transfers.</summary>
    [Theory]
    [InlineData(StrategyKind.Balanced, "week1-standard")]
    [InlineData(StrategyKind.ResearchRush, "week1-standard")]
    [InlineData(StrategyKind.ResearchRush, "week1-calm")]
    [InlineData(StrategyKind.GreedyCoins, "week1-standard")]
    [InlineData(StrategyKind.GreedyCoins, "week1-calm")]
    public void Play_FirstWeek_ProducesBreadAndKeepsTrading(StrategyKind kind, string schedule)
    {
        RunResult run = SimulationRun.Play(_content, SimulationRunTests.Options(kind, schedule, 168));
        Assert.True(run.Recorder.Produced.GetValueOrDefault("bread") > 0,
            "The town did not produce bread. Waiting projects: " + string.Join(", ", run.City.Buildings
                .Where(building => building.ConstructionWorkRemaining > 0)
                .Select(building => $"{building.TypeId} ({string.Join(", ", building.Needs)})")));
        Assert.True(run.Recorder.CoinsPerDay.GetValueOrDefault(6) > 0);
        Assert.Empty(run.Recorder.Rejections);
    }
}
