using CityBuilder.Simulation;

namespace CityBuilder.BalanceSim;

/// <summary>Accounts for the time from the first check-in to the Charter or the simulation horizon.</summary>
public sealed class ResearchTiming
{
    /// <summary>The mutually exclusive reasons that account for elapsed city time.</summary>
    public enum Phase
    {
        /// <summary>The player has yet to order the first research.</summary>
        BeforeFirstOrder,

        /// <summary>The slot is empty after an earlier research order.</summary>
        BetweenOrders,

        /// <summary>The current order needs goods from deliveries.</summary>
        WaitingForDelivery,

        /// <summary>The order has its goods but no scribes are assigned.</summary>
        WaitingForScribes,

        /// <summary>The research progresses under a timed or staffed rule.</summary>
        Working,
    }

    /// <summary>A contiguous stretch of the run with one reason, research order and staffing rate.</summary>
    /// <param name="Start">The inclusive start in city-clock seconds.</param>
    /// <param name="End">The exclusive end in city-clock seconds.</param>
    /// <param name="State">The single reason for the interval.</param>
    /// <param name="Research">The active research id, if any.</param>
    /// <param name="Workers">The number of scribes doing research. Fixed timers record zero actual workers.</param>
    public readonly record struct Interval(long Start, long End, Phase State, ResearchId? Research, int Workers);

    /// <summary>The intervals in city-clock order.</summary>
    public IReadOnlyList<Interval> Intervals { get; } = [];
}
