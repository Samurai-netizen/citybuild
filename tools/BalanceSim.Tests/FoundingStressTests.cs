using CityBuilder.Infrastructure.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Tests;

/// <summary>Checks that the first-week stress controls change the intended schedule or research rule in the simulator.</summary>
public sealed class FoundingStressTests
{
    /// <summary>The named visits preserve the opening length and begin again after the intended gap.</summary>
    [Theory]
    [InlineData("week1-evening", 12)]
    [InlineData("week1-skip-day2", 48)]
    [InlineData("week1-away-48h", 49)]
    public void Sessions_StressPreset_ReturnsAtExpectedHour(string preset, int hour)
    {
        RunOptions options = CommandLine.Parse(["--strategy", "balanced", "--sessions", preset], TestContent.Root).Runs.Single();
        IReadOnlyList<(long Start, long End)> visits = SimulationRun.Sessions(options);

        Assert.Equal((0, 40 * 60L), visits[0]);
        Assert.Contains(visits, visit => visit.Start == hour * 3600L);
        long after = preset == "week1-skip-day2" ? 24 * 3600L : 0;
        Assert.DoesNotContain(visits, visit => visit.Start > after && visit.Start < hour * 3600L);
    }

    /// <summary>The no-preparation run starts the next research only after its predecessor completed.</summary>
    [Fact]
    public void Play_NoPreparedResearch_DoesNotOrderBeforeTheSlotClears()
    {
        RunOptions options = CommandLine.Parse(["--strategy", "balanced", "--sessions", "week1-standard",
            "--hours", "24", "--no-prepared-research"], TestContent.Root).Runs.Single();
        var content = ContentFileLoader.Load(Path.Combine(TestContent.Root, "server", "content", "era1-founding-content.json"));
        RunResult run = SimulationRun.Play(content, options);

        Assert.True(run.Recorder.ResearchStarts.Count > 1);
        for (int index = 1; index < run.Recorder.ResearchStarts.Count; index++)
        {
            var previous = run.Recorder.ResearchStarts[index - 1].Research;
            Assert.True(run.Recorder.ResearchDone.Single(done => done.Research == previous).At <= run.Recorder.ResearchStarts[index].At);
        }
    }

    /// <summary>The no-reserve control releases the founding Hall's carrier to its construction crew.</summary>
    [Fact]
    public void Play_NoHandDeliveryReserve_UsesAllFoundersForHall()
    {
        string[] args = ["--strategy", "balanced", "--sessions", "week1-standard"];
        RunOptions standard = CommandLine.Parse(args, TestContent.Root).Runs.Single() with { RunSeconds = 1 };
        RunOptions noReserve = CommandLine.Parse([.. args, "--no-hand-delivery-reserve"], TestContent.Root).Runs.Single() with
        {
            RunSeconds = 1,
        };
        var content = ContentFileLoader.Load(Path.Combine(TestContent.Root, "server", "content", "era1-founding-content.json"));

        Assert.Equal(1, CityQueries.FreeWorkers(SimulationRun.Play(content, standard).City, content));
        Assert.Equal(0, CityQueries.FreeWorkers(SimulationRun.Play(content, noReserve).City, content));
    }
}
