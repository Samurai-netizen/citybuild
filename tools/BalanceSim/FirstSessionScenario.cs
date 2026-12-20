using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim;

/// <summary>
/// Measurements of the scripted first-session scenario (M1-10 part A, core-instructions/24-economy-design.md → Goals 1–4):
/// timings of the first reward, completion cadence during the first 10 minutes, first coins from production, Chapter 1 completion,
/// first courier station (early Chapter 2), and the long research left running at the end of the session.
/// </summary>
/// <param name="City">The city at the end of the first session.</param>
/// <param name="Recorder">The underlying run recorder.</param>
/// <param name="FirstRewardAt">The second the first Chronicle goal reward was claimed, or null if none.</param>
/// <param name="Chapter1CompletedAt">The second all Chapter 1 goals were completed and claimed, or null if not finished.</param>
/// <param name="FirstCoinsAt">The second the first coins were produced at the Trading Post, or null if none.</param>
/// <param name="FirstCourierAt">The second the first Courier Station finished building (early Chapter 2), or null if not built.</param>
/// <param name="Events">Completion events (building, goal, research) in chronological order.</param>
/// <param name="MaxGapInFirstTenMinutes">The longest gap in seconds without a completion event during the first 10 minutes.</param>
/// <param name="EndingResearchRemainingSeconds">Remaining seconds on the research running when the session ends, or null if none.</param>
/// <param name="MinPurse">Lowest coin purse balance observed during the session.</param>
public sealed record FirstSessionResult(
    CityState City,
    RunRecorder Recorder,
    long? FirstRewardAt,
    long? Chapter1CompletedAt,
    long? FirstCoinsAt,
    long? FirstCourierAt,
    IReadOnlyList<(long At, string Kind)> Events,
    long MaxGapInFirstTenMinutes,
    long? EndingResearchRemainingSeconds,
    long MinPurse);

/// <summary>
/// Plays a scripted new player through Chapter 1 (and into the opening of Chapter 2) to verify the first-session pacing targets of
/// core-instructions/24-economy-design.md (M1-10 part A). Deterministic: no clock, no randomness.
/// </summary>
public static class FirstSessionScenario
{
    /// <summary>Runs the scripted first-session player against <paramref name="content"/>.</summary>
    /// <param name="content">The game content (typically Era I).</param>
    /// <param name="maxSeconds">Upper bound on simulated session length in seconds (default 20 minutes).</param>
    /// <returns>The measured first-session timings and final state.</returns>
    public static FirstSessionResult Run(GameContent content, long maxSeconds = 1200)
    {
        ArgumentNullException.ThrowIfNull(content);
        throw new NotImplementedException("M1-10 part A: first-session scenario not implemented yet.");
    }
}
