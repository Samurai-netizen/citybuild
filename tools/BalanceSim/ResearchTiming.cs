using CityBuilder.Simulation;
using CityBuilder.Simulation.State;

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

    /// <summary>Consecutive intervals coalesced when the reason, project and staffing are identical.</summary>
    private readonly List<Interval> _intervals = [];

    /// <summary>The intervals in city-clock order.</summary>
    public IReadOnlyList<Interval> Intervals => _intervals;

    /// <summary>The time spent in a phase, in city-clock seconds.</summary>
    /// <param name="phase">The reason to count.</param>
    public long SecondsIn(Phase phase) => _intervals.Where(interval => interval.State == phase).Sum(interval => interval.End - interval.Start);

    /// <summary>The worker-seconds spent doing research, using the actual staffing count in each working interval.</summary>
    public long WorkerSeconds => _intervals.Sum(interval => checked((interval.End - interval.Start) * interval.Workers));

    /// <summary>Accounts for an advance using the settled state of the research that was active when the advance began.</summary>
    /// <param name="from">The starting city-clock second.</param>
    /// <param name="to">The final city-clock second to count, bounded by the Charter.</param>
    /// <param name="research">The research instance, which retains its timer after completion.</param>
    /// <param name="hasEarlierOrder">Whether research has already been ordered if the slot is empty.</param>
    internal void RecordAdvance(long from, long to, ActiveResearch? research, bool hasEarlierOrder)
    {
        if (to <= from)
        {
            return;
        }

        if (research is null)
        {
            Append(new Interval(from, to, hasEarlierOrder ? Phase.BetweenOrders : Phase.BeforeFirstOrder, null, 0));
            return;
        }

        long suppliedAt = Math.Clamp(research.StartedAt ?? to, from, to);
        long stoppedAt = Math.Clamp(research.EndsAt ?? to, suppliedAt, to);
        Append(new Interval(from, suppliedAt, Phase.WaitingForDelivery, research.Id, 0));

        // A staffed segment that starts after supply can only come from the engine's legacy timer cutoff.
        ResearchWork? work = research.Work;
        long staffedAt = Math.Clamp(work?.SegmentStartedAt ?? stoppedAt, suppliedAt, stoppedAt);
        Append(new Interval(suppliedAt, staffedAt, Phase.Working, research.Id, 0));
        if (work is not null)
        {
            Phase phase = work.Workers == 0 ? Phase.WaitingForScribes : Phase.Working;
            Append(new Interval(staffedAt, stoppedAt, phase, research.Id, work.Workers));
        }

        Append(new Interval(stoppedAt, to, Phase.BetweenOrders, null, 0));
    }

    /// <summary>Keeps only positive intervals and merges matching runs of time across simulator steps.</summary>
    /// <param name="interval">The interval to record.</param>
    private void Append(Interval interval)
    {
        if (interval.Start == interval.End)
        {
            return;
        }

        if (_intervals.Count > 0)
        {
            Interval previous = _intervals[^1];
            if (previous.End == interval.Start && previous.State == interval.State
                && previous.Research == interval.Research && previous.Workers == interval.Workers)
            {
                _intervals[^1] = previous with { End = interval.End };
                return;
            }
        }

        _intervals.Add(interval);
    }
}
