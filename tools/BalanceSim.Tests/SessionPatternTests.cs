namespace CityBuilder.BalanceSim.Tests;

/// <summary>The check-in patterns: the three forms, their start times, their folder names and the errors.</summary>
public sealed class SessionPatternTests
{
    /// <summary>A daily pattern starts at its first time (clock 0) and repeats every 24 h, times sorted.</summary>
    [Fact]
    public void Daily_StartsAtTheFirstTime_AndRepeatsEveryDay()
    {
        SessionPattern pattern = SessionPattern.Parse("20:00, 08:00,13:00 daily");

        Assert.Equal([0L, 5 * 3_600, 12 * 3_600, 24 * 3_600, 29 * 3_600, 36 * 3_600], pattern.Starts(2 * 86_400));
        Assert.Equal("daily-0800-1300-2000", pattern.Slug);
    }

    /// <summary>An interval pattern starts at 0 and repeats by its interval, in hours or minutes, with or without a space.</summary>
    [Fact]
    public void Every_RepeatsByItsInterval()
    {
        Assert.Equal([0L, 14_400, 28_800], SessionPattern.Parse("every 4h").Starts(30_000));
        Assert.Equal([0L, 14_400], SessionPattern.Parse("every 4 h").Starts(28_800));
        Assert.Equal([0L, 5_400], SessionPattern.Parse("every 90min").Starts(10_000));
        Assert.Equal("every-90min", SessionPattern.Parse("every 90 min").Slug);
    }

    /// <summary>"once a day" is one check-in per day.</summary>
    [Fact]
    public void OnceADay_IsOneCheckInPerDay()
    {
        SessionPattern pattern = SessionPattern.Parse("Once a day");

        Assert.Equal([0L, 86_400, 172_800], pattern.Starts(3 * 86_400));
        Assert.Equal("Once a day", pattern.Text);
    }

    /// <summary>The standard week has 31 visits, with fewer visits and shorter sessions after the first two days.</summary>
    [Fact]
    public void StandardWeek_MatchesTheApprovedStartsAndLengths()
    {
        RunOptions options = StandardWeek(168 * 3_600);
        int[] hours = [0, 2, 4, 7, 10, 12, 24, 27, 30, 33, 36, 48, 52, 56, 60, 72, 76, 80, 84,
            96, 100, 104, 108, 120, 124, 128, 132, 144, 148, 152, 156];
        int[] minutes = [40, 15, 15, 15, 15, 15, 12, 12, 12, 12, 12, 10, 10, 10, 10, 10, 10, 10, 10,
            10, 10, 10, 10, 8, 8, 8, 8, 8, 8, 8, 8];

        Assert.Equal(hours.Select(hour => hour * 3_600L), options.Sessions.Starts(options.RunSeconds));
        Assert.Equal(minutes.Select(length => length * 60L), SimulationRun.Sessions(options).Select(visit => visit.End - visit.Start));
    }

    /// <summary>After the first week, visits repeat day seven, excluding starts at the horizon and clipping the last visit.</summary>
    [Fact]
    public void StandardWeek_RepeatsDaySeven_AndClipsAtTheHorizon()
    {
        const long dayEight = 168 * 3_600;
        const long secondVisit = dayEight + (4 * 3_600);

        Assert.Equal(31, SimulationRun.Sessions(StandardWeek(dayEight)).Count);
        Assert.Equal((dayEight, dayEight + (8 * 60)), SimulationRun.Sessions(StandardWeek(secondVisit))[^1]);
        Assert.Equal((secondVisit, secondVisit + 1), SimulationRun.Sessions(StandardWeek(secondVisit + 1))[^1]);
    }

    /// <summary>The other presets use their own visit hours, with the third day's hours repeated throughout the rest of the week.</summary>
    /// <param name="preset">The canonical preset name.</param>
    /// <param name="first">The first day's hours, measured from the first check-in.</param>
    /// <param name="second">The second day's hours, measured from that day's first check-in.</param>
    /// <param name="later">The later days' hours, measured from each day's first check-in.</param>
    [Theory]
    [InlineData("week1-calm", new[] { 0, 2, 5, 9, 12 }, new[] { 0, 4, 8, 12 }, new[] { 0, 5, 12 })]
    [InlineData("week1-engaged", new[] { 0, 2, 4, 6, 8, 10, 12 }, new[] { 0, 2, 4, 7, 10, 12 }, new[] { 0, 3, 6, 9, 12 })]
    public void FirstWeekPresets_MatchTheirVisitHours(string preset, int[] first, int[] second, int[] later)
    {
        SessionPattern pattern = SessionPattern.Parse(preset);
        int[][] dayHours = [first, second, later, later, later, later, later];

        Assert.Equal(dayHours.SelectMany((hours, day) => hours.Select(hour => ((24 * day) + hour) * 3_600L)),
            pattern.Starts(168 * 3_600));
        Assert.Equal(preset, pattern.Slug);
    }

    /// <summary>Creates a standard-week run using the legacy default lengths for the other patterns.</summary>
    /// <param name="seconds">The horizon on the city clock.</param>
    private static RunOptions StandardWeek(long seconds) =>
        new(Strategies.StrategyKind.Balanced, SessionPattern.Parse("week1-standard"), seconds, 1_800, 300, 900, 300);

    /// <summary>Text that is none of the forms, a bad time or a bad interval is a format error.</summary>
    /// <param name="text">The bad pattern.</param>
    [Theory]
    [InlineData("twice a day")]
    [InlineData("24:00 daily")]
    [InlineData("8:5 daily")]
    [InlineData(" daily")]
    [InlineData("every 0h")]
    [InlineData("every 4")]
    [InlineData("every -1h")]
    public void Parse_RejectsBadPatterns(string text) => Assert.Throws<FormatException>(() => SessionPattern.Parse(text));
}
