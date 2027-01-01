using CityBuilder.BalanceSim.Strategies;

namespace CityBuilder.BalanceSim.Tests;

/// <summary>The command line: options, errors, the files it writes, and that the same arguments write the same bytes.</summary>
public sealed class CommandLineTests
{
    /// <summary>The same arguments write byte-identical files, including runs with both controls.</summary>
    /// <param name="controls">Whether to use the staffing and cadence controls.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SameArguments_WriteTheSameFiles(bool controls)
    {
        using var first = new TemporaryFolder();
        using var second = new TemporaryFolder();
        string[] args = ["--hours", "24", "--sessions", "every 4h", "--sessions", "08:00,13:00,20:00 daily"];
        if (controls)
        {
            args = [.. args, "--content", "server/content/era1-content.json", "--reserve-waiting-scribe", "--decision-seconds", "60"];
        }

        Assert.Equal(CommandLine.Success, CommandLine.Run([.. args, "--out", first.Path], TextWriter.Null, TextWriter.Null));
        Assert.Equal(CommandLine.Success, CommandLine.Run([.. args, "--out", second.Path], TextWriter.Null, TextWriter.Null));

        string[] files = [.. Directory.GetFiles(first.Path, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(first.Path, path)).Order(StringComparer.Ordinal)];
        Assert.Equal(1 + (3 * 2 * 2), files.Length);
        Assert.Equal(files, Directory.GetFiles(second.Path, "*", SearchOption.AllDirectories).Select(path => Path.GetRelativePath(second.Path, path)).Order(StringComparer.Ordinal));
        Assert.All(files, file => Assert.Equal(File.ReadAllBytes(Path.Combine(first.Path, file)), File.ReadAllBytes(Path.Combine(second.Path, file))));
    }

    /// <summary>A run's folder holds a summary with every section and a CSV whose lines all have the header's column count.</summary>
    [Fact]
    public void Run_WritesSummaryTimelineAndIndex()
    {
        using var folder = new TemporaryFolder();

        int exit = CommandLine.Run(["--strategy", "greedycoins", "--sessions", "every 4h", "--hours", "12", "--out", folder.Path], TextWriter.Null, TextWriter.Null);

        Assert.Equal(CommandLine.Success, exit);
        string run = Path.Combine(folder.Path, "GreedyCoins-every-4h");
        string summary = File.ReadAllText(Path.Combine(run, "summary.md"));
        foreach (string section in new[] { "## Milestones", "## Coins", "## Goods", "## Workers", "## Producer time by state", "## Logistics", "## City at the end", "## Rejected actions" })
        {
            Assert.Contains(section, summary, StringComparison.Ordinal);
        }

        string[] lines = File.ReadAllLines(Path.Combine(run, "timeline.csv"));
        int columns = lines[0].Split(',').Length;
        Assert.All(lines, line => Assert.Equal(columns, line.Split(',').Length));
        Assert.Contains("GreedyCoins-every-4h/summary.md", File.ReadAllText(Path.Combine(folder.Path, "index.md")), StringComparison.Ordinal);
    }

    /// <summary>Without options every strategy runs with every default pattern for 72 h on the real content.</summary>
    [Fact]
    public void Parse_Defaults_AreEveryStrategyAndPatternFor72Hours()
    {
        CommandLine.Settings settings = CommandLine.Parse([], TestContent.Root);

        Assert.Equal(Enum.GetValues<StrategyKind>().Length * CommandLine.DefaultPatterns.Count, settings.Runs.Count);
        Assert.All(settings.Runs, run => Assert.Equal(72 * 3_600, run.RunSeconds));
        Assert.Equal(["08:00,13:00,20:00 daily", "every 4h", "once a day"], settings.Runs.Select(run => run.Sessions.Text).Distinct());
        Assert.All(settings.Runs, run => Assert.Equal((30 * 60L, 5 * 60L), (run.FirstSessionSeconds, run.SessionSeconds)));
        Assert.All(settings.Runs, run => Assert.False(run.ReserveWaitingScribe));
        Assert.All(settings.Runs, run => Assert.Equal(10, run.DecisionSeconds));
        Assert.Equal(Path.Combine(TestContent.Root, "server", "content", "mvp-content.json"), settings.ContentPath);
    }

    /// <summary>The staffing control applies to each requested run when explicitly enabled.</summary>
    [Fact]
    public void Parse_ReserveWaitingScribe_AppliesToEveryRequestedRun()
    {
        CommandLine.Settings settings = CommandLine.Parse(["--sessions", "once a day", "--reserve-waiting-scribe"], TestContent.Root);

        Assert.All(settings.Runs, run => Assert.True(run.ReserveWaitingScribe));
    }

    /// <summary>Decision cadence is configurable independently of the schedule and sample spacing.</summary>
    [Fact]
    public void Parse_DecisionCadence_AppliesToEveryRequestedRun()
    {
        CommandLine.Settings settings = CommandLine.Parse(["--sessions", "once a day", "--decision-seconds", "60"], TestContent.Root);

        Assert.All(settings.Runs, run => Assert.Equal((60L, 900L), (run.DecisionSeconds, run.SampleSeconds)));
    }

    /// <summary>A mixed run uses changing preset lengths and still applies explicit lengths to the legacy pattern.</summary>
    [Fact]
    public void Run_MixesWeekPresetAndExplicitLegacyLengths()
    {
        using var folder = new TemporaryFolder();
        string[] args = ["--strategy", "balanced", "--hours", "26", "--sessions", " Week1-CALM ", "--sessions", "every 12h",
            "--first-session-minutes", "22", "--session-minutes", "7", "--out", folder.Path];
        IReadOnlyList<RunOptions> runs = CommandLine.Parse(args, TestContent.Root).Runs;

        Assert.Equal([40 * 60L, 15 * 60L, 15 * 60L, 15 * 60L, 15 * 60L, 12 * 60L],
            SimulationRun.Sessions(runs[0]).Select(visit => visit.End - visit.Start));
        Assert.Equal([22 * 60L, 7 * 60L, 7 * 60L], SimulationRun.Sessions(runs[1]).Select(visit => visit.End - visit.Start));
        Assert.Equal(CommandLine.Success, CommandLine.Run(args, TextWriter.Null, TextWriter.Null));
        Assert.Contains("Set by the first-week preset", File.ReadAllText(Path.Combine(folder.Path, "Balanced-week1-calm", "summary.md")),
            StringComparison.Ordinal);
        Assert.Contains("22 min / 7 min", File.ReadAllText(Path.Combine(folder.Path, "Balanced-every-12h", "summary.md")),
            StringComparison.Ordinal);
    }

    /// <summary>An unknown option, a missing value, a bad number or an unknown strategy is a usage error (exit 2).</summary>
    /// <param name="args">The bad command line, joined by "|".</param>
    [Theory]
    [InlineData("--bogus|1")]
    [InlineData("--hours")]
    [InlineData("--hours|0")]
    [InlineData("--hours|x")]
    [InlineData("--strategy|Lazy")]
    [InlineData("--sessions|twice a day")]
    [InlineData("--decision-seconds|0")]
    public void BadArguments_AreUsageErrors(string args)
    {
        using var error = new StringWriter();

        int exit = CommandLine.Run(args.Split('|'), TextWriter.Null, error);

        Assert.Equal(CommandLine.Usage, exit);
        Assert.Contains("Usage:", error.ToString(), StringComparison.Ordinal);
    }

    /// <summary>A content file that can't be loaded is exit 1 with the loader's message.</summary>
    [Fact]
    public void MissingContent_IsAContentError()
    {
        using var folder = new TemporaryFolder();
        using var error = new StringWriter();

        int exit = CommandLine.Run(["--content", Path.Combine(folder.Path, "none.json"), "--out", folder.Path], TextWriter.Null, error);

        Assert.Equal(CommandLine.ContentError, exit);
        Assert.Contains("none.json", error.ToString(), StringComparison.Ordinal);
    }

    /// <summary><c>--help</c> prints the usage and succeeds.</summary>
    [Fact]
    public void Help_PrintsUsage()
    {
        using var output = new StringWriter();

        Assert.Equal(CommandLine.Success, CommandLine.Run(["--help"], output, TextWriter.Null));
        Assert.Contains("--sessions", output.ToString(), StringComparison.Ordinal);
    }
}
