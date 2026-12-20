namespace CityBuilder.BalanceSim.Tests;

/// <summary>
/// Red-first pacing assertions for the Era I first session (M1-10 part A, core-instructions/24-economy-design.md → Goals 1–4):
/// first reward within 60 s, a completion every 30–90 s for the first 10 minutes, first coins and Chapter 1 inside 10–15 minutes,
/// first courier station right after Chapter 2 opens, and a research longer than a short break underway at session end.
/// </summary>
public sealed class FirstSessionScenarioTests
{
    /// <summary>A new player claims their first Chronicle reward within the first minute.</summary>
    [Fact]
    public void FirstSession_ClaimsFirstRewardWithinFirstMinute()
    {
        FirstSessionResult result = FirstSessionScenario.Run(TestContent.Era1);

        Assert.NotNull(result.FirstRewardAt);
        Assert.InRange(result.FirstRewardAt!.Value, 0, 60);
    }

    /// <summary>Something finishes (a build, a goal, or a research) at least every 90 seconds throughout the first 10 minutes.</summary>
    [Fact]
    public void FirstSession_FinishesSomethingEvery30To90SecondsInFirstTenMinutes()
    {
        FirstSessionResult result = FirstSessionScenario.Run(TestContent.Era1);

        Assert.True(
            result.MaxGapInFirstTenMinutes <= 90,
            $"Expected no gap > 90 s in the first 10 minutes, but max gap was {result.MaxGapInFirstTenMinutes} s. Events: {FormatEvents(result.Events)}");
    }

    /// <summary>First coins from production and Chapter 1 completion land within the 10–15 minute first-session window without running dry.</summary>
    [Fact]
    public void FirstSession_CompletesChapter1AndProducesFirstCoinsWithin15Minutes()
    {
        FirstSessionResult result = FirstSessionScenario.Run(TestContent.Era1);

        Assert.NotNull(result.FirstCoinsAt);
        Assert.True(result.FirstCoinsAt!.Value <= 900, $"Expected first coins <= 900 s, got {result.FirstCoinsAt} s.");
        Assert.NotNull(result.Chapter1CompletedAt);
        Assert.InRange(result.Chapter1CompletedAt!.Value, 300, 900);
        Assert.True(result.City.Chronicle.OpenChapter >= 2, $"Expected Chapter 2 open after Chapter 1, got chapter {result.City.Chronicle.OpenChapter}.");
        Assert.True(result.MinPurse >= 0, $"Expected purse never negative, got {result.MinPurse}.");
    }

    /// <summary>Early Chapter 2 builds the first Courier Station inside the extended first session (20 minutes).</summary>
    [Fact]
    public void FirstSession_BuildsFirstCourierStationShortlyAfterChapter2Opens()
    {
        FirstSessionResult result = FirstSessionScenario.Run(TestContent.Era1);

        Assert.NotNull(result.FirstCourierAt);
        Assert.True(result.FirstCourierAt!.Value <= 1200, $"Expected first courier station <= 1200 s, got {result.FirstCourierAt} s.");
    }

    /// <summary>The player leaves the first session with a research underway that takes longer than a short break (> 15 minutes).</summary>
    [Fact]
    public void FirstSession_EndsWithLongResearchUnderway()
    {
        FirstSessionResult result = FirstSessionScenario.Run(TestContent.Era1);

        Assert.NotNull(result.EndingResearchRemainingSeconds);
        Assert.True(
            result.EndingResearchRemainingSeconds!.Value > 900,
            $"Expected ending research remaining > 900 s, got {result.EndingResearchRemainingSeconds} s.");
    }

    /// <summary>Formats event timestamps for assertion failure diagnostics.</summary>
    private static string FormatEvents(IReadOnlyList<(long At, string Kind)> events) =>
        string.Join(", ", events.Select(e => $"{e.At}s:{e.Kind}"));
}
