using CityBuilder.BalanceSim.Strategies;
using CityBuilder.Infrastructure.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Tests;

/// <summary>Checks that the founding strategy can open trade from an empty city on the opt-in catalog.</summary>
public sealed class FoundingRunTests
{
    /// <summary>The starter purse and labor pool cover the first sale without Chronicle rewards.</summary>
    [Fact]
    public void Play_EmptyFoundingField_EarnsFirstSaleWithoutRewards()
    {
        var content = ContentFileLoader.Load(Path.Combine(TestContent.Root, "server", "content", "era1-founding-content.json"));
        Assert.Empty(CityFactory.CreateStarterCity(content).Buildings);

        RunResult run = SimulationRun.Play(content, SimulationRunTests.Options(StrategyKind.Balanced, "week1-standard", 1));

        Assert.NotNull(run.Recorder.FirstCoinsAt);
        Assert.InRange(run.Recorder.FirstCoinsAt.Value, 1, 15 * 60);
        Assert.Empty(run.Recorder.Rejections);
        Assert.Equal(0, run.Recorder.CoinsFromGoals);
        Assert.All(run.City.Chronicle.Goals, goal => Assert.Null(goal.ClaimedAt));
    }
}
