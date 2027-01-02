using CityBuilder.BalanceSim.Strategies;
using CityBuilder.Infrastructure.Content;
using CityBuilder.Simulation.Content;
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

    /// <summary>After the pantry runs dry during an absence, the policy brings in timber and makes sales on return.</summary>
    [Fact]
    public void Play_AfterTwoDaysAway_RefillsPantryAndResumesSales()
    {
        RunOptions options = SimulationRunTests.Options(StrategyKind.Balanced, "every 48h", 48)
            with { FirstSessionSeconds = 40 * 60, SessionSeconds = 15 * 60 };
        RunResult before = SimulationRun.Play(_content, options);
        Assert.Equal(0, before.City.Supplies.TimberStock + before.City.Supplies.TimberCoverage);

        RunResult after = SimulationRun.Play(_content, options with { RunSeconds = options.RunSeconds + options.SessionSeconds });
        Assert.True(after.City.Supplies.TimberStock + after.City.Supplies.TimberCoverage > 0);
        Assert.True(after.Recorder.CoinsProduced > before.Recorder.CoinsProduced);
        Assert.Empty(after.Recorder.Rejections);
    }
}
