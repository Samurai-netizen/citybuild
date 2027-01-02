namespace CityBuilder.BalanceSim;

/// <summary>
/// The settings of one simulated run: which strategy plays, when the player checks in, and how long and how finely the run is recorded.
/// These are tool settings, not game numbers: every game number comes from the content (core-instructions/02-principles.md, rule 8).
/// </summary>
/// <param name="Strategy">The strategy that plays.</param>
/// <param name="Sessions">When the player checks in.</param>
/// <param name="RunSeconds">The length of the run on the city clock, above 0.</param>
/// <param name="FirstSessionSeconds">The first check-in length, above 0, for patterns without preset lengths.</param>
/// <param name="SessionSeconds">The later check-in length, above 0, for patterns without preset lengths.</param>
/// <param name="SampleSeconds">The spacing of the timeline rows, above 0; a row is also written at every check-in and at the end.</param>
/// <param name="GraceSeconds">
/// The seconds after a check-in ends until the player counts as absent: the server's <c>Simulation:PresenceGraceSeconds</c> (300) at
/// <c>DevTimeScale</c> 1 (core-instructions/04-simulation-model.md §2).
/// </param>
public sealed record RunOptions(
    Strategies.StrategyKind Strategy,
    SessionPattern Sessions,
    long RunSeconds,
    long FirstSessionSeconds,
    long SessionSeconds,
    long SampleSeconds,
    long GraceSeconds)
{
    /// <summary>Whether to reserve one scribe for a research order that is still waiting for goods.</summary>
    public bool ReserveWaitingScribe { get; init; }

    /// <summary>Whether to keep the prepared research slot empty in this stress run.</summary>
    public bool DisablePreparedResearch { get; init; }

    /// <summary>Whether the workforce can allocate the resident otherwise reserved for hand delivery.</summary>
    public bool DisableHandDeliveryReserve { get; init; }

    /// <summary>The spacing of strategy decision opportunities within each visit, in seconds.</summary>
    public long DecisionSeconds { get; init; } = PresentTickSeconds;

    /// <summary>The longest settlement step while the player is present and the default decision spacing.</summary>
    public const long PresentTickSeconds = 10;

    /// <summary>The longest step of the run while the player is away; stall and idle-worker shares are measured at this resolution.</summary>
    public const long AbsentTickSeconds = 60;
}
