#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// The research a city runs in its one research slot (<c>core-instructions/04-simulation-model.md</c>, sections 5 and 16). Its coins were paid
    /// when it was started; while goods it needs are missing it <b>waits</b> (no start, no end) for deliveries to the science building, and its
    /// work begins once its goods arrive and continues at the assigned rate. Only the engine changes it.
    /// </summary>
    public sealed class ActiveResearch
    {
        /// <summary>The goods the research still needs, only quantities above 0, sorted by item id; empty once its timer runs.</summary>
        private readonly ItemTotals _needs = new ItemTotals();

        /// <summary>Creates a research whose timer runs, for example when restoring a city from the database.</summary>
        /// <param name="id">The research node.</param>
        /// <param name="startedAt">When its timer started, in city-clock seconds, at least 0.</param>
        /// <param name="endsAt">When it completes, in city-clock seconds, not before <paramref name="startedAt"/>.</param>
        /// <exception cref="ArgumentException">The start is negative or the end is before it.</exception>
        public ActiveResearch(ResearchId id, long startedAt, long endsAt)
            : this(id, startedAt, endsAt, null)
        {
        }

        /// <summary>
        /// Restores research that is waiting for goods, has a fixed timer, or has a staffed labor segment.
        /// </summary>
        /// <param name="id">The research node.</param>
        /// <param name="startedAt">When its timer started, at least 0; null while it waits.</param>
        /// <param name="endsAt">When it completes, not before the start; null while it waits.</param>
        /// <param name="needs">The goods it still needs, each at most once, none below 0 (0 is left out); null or empty when its timer runs.</param>
        /// <param name="work">The current labor segment, or null for a fixed timer or a research awaiting goods.</param>
        /// <param name="legacyUntil">The city-clock cutoff for a pre-staffing save, or null.</param>
        /// <exception cref="ArgumentException">The values do not form a valid research state.</exception>
        public ActiveResearch(
            ResearchId id, long? startedAt, long? endsAt, IEnumerable<KeyValuePair<ItemId, long>>? needs,
            ResearchWork? work = null, long? legacyUntil = null)
        {
            Id = id;
            var seen = new HashSet<ItemId>();
            foreach (KeyValuePair<ItemId, long> need in needs ?? Array.Empty<KeyValuePair<ItemId, long>>())
            {
                if (need.Value < 0 || !seen.Add(need.Key))
                {
                    throw new ArgumentException(FormattableString.Invariant($"Research {id}: its needs list {need.Key} twice or below 0."));
                }

                _needs.Set(need.Key, need.Value);
            }

            bool running = startedAt >= 0 && _needs.Count == 0
                && (work is null ? endsAt >= startedAt : work.SegmentStartedAt >= startedAt && work.EndsAt == endsAt);
            bool waiting = !startedAt.HasValue && !endsAt.HasValue && _needs.Count > 0 && work is null;
            if ((!running && !waiting) || legacyUntil < 0 || (legacyUntil.HasValue && work is not null))
            {
                throw new ArgumentException(FormattableString.Invariant(
                    $"Research {id}: the start, end, needs and labor must agree with the research state."));
            }

            StartedAt = startedAt;
            EndsAt = endsAt;
            Needs = _needs;
            Work = work;
            LegacyUntil = legacyUntil;
        }

        /// <summary>The research node.</summary>
        public ResearchId Id { get; }

        /// <summary>When its timer started, in city-clock seconds; null while it waits for goods.</summary>
        public long? StartedAt { get; private set; }

        /// <summary>Projected completion in city-clock seconds, or null while waiting for goods, staffing or working supplies.</summary>
        public long? EndsAt { get; private set; }

        /// <summary>The labor segment, or null for fixed timers and research awaiting goods.</summary>
        public ResearchWork? Work { get; private set; }

        /// <summary>The settlement event that switches a saved research to staffed work.</summary>
        public long? LegacyUntil { get; private set; }

        /// <summary>Whether the goods are in and staffing is needed to continue.</summary>
        public bool IsPaused => Work is { Workers: 0 };

        /// <summary>The goods it still needs at the science building, by item id; empty once its timer runs.</summary>
        public IReadOnlyDictionary<ItemId, long> Needs { get; }

        /// <summary>Whether it waits for goods (its timer doesn't run yet).</summary>
        public bool IsWaiting => _needs.Count > 0;

        /// <summary>A research that waits for <paramref name="needs"/> (at least one good above 0) after its coins were paid.</summary>
        internal static ActiveResearch Waiting(ResearchId id, IReadOnlyList<ItemQuantity> needs)
        {
            var pairs = new List<KeyValuePair<ItemId, long>>(needs.Count);
            for (int index = 0; index < needs.Count; index++)
            {
                pairs.Add(new KeyValuePair<ItemId, long>(needs[index].Item, needs[index].Quantity));
            }

            return new ActiveResearch(id, null, null, pairs);
        }

        /// <summary>Hands up to <paramref name="quantity"/> of a good to the research: at most what it still needs. Returns what it took.</summary>
        internal long FillNeed(ItemId item, long quantity)
        {
            long taken = Math.Min(Math.Max(quantity, 0), _needs.Get(item));
            _needs.Set(item, checked(_needs.Get(item) - taken));
            return taken;
        }

        /// <summary>Its needs are in: the timer runs from <paramref name="startedAt"/> to <paramref name="endsAt"/>.</summary>
        internal void StartTimer(long startedAt, long endsAt)
        {
            if (_needs.Count > 0 || StartedAt.HasValue || endsAt < startedAt)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Research {Id}: only a research whose goods are in starts its timer."));
            }

            StartedAt = startedAt;
            EndsAt = endsAt;
        }
        /// <summary>Starts the research once the last delivery arrives, at the science building's current staffing.</summary>
        internal void Begin(long time, long duration, int baselineWorkers, int workers)
        {
            StartTimer(time, checked(time + duration));
            if (baselineWorkers > 0 && !LegacyUntil.HasValue)
            {
                long total = checked(duration * baselineWorkers);
                SetWork(new ResearchWork(time, total, total, workers));
            }
        }

        /// <summary>Changes a pre-staffing research to labor, preserving elapsed progress at the baseline rate.</summary>
        internal void EndLegacyTimer(long time, int baselineWorkers, int workers)
        {
            LegacyUntil = null;
            if (StartedAt is long start && EndsAt is long end && baselineWorkers > 0)
            {
                long total = checked((end - start) * baselineWorkers);
                long remaining = checked((end - time) * baselineWorkers);
                SetWork(new ResearchWork(time, total, remaining, workers));
            }
        }

        /// <summary>Changes the number of assigned workers while preserving the supply speed and earned labor.</summary>
        internal void AssignWorkers(long time, int workers)
        {
            if (Work is { } work && work.Workers != workers)
            {
                SetWork(work.WithRate(time, workers, work.SpeedPermille));
            }
        }

        /// <summary>Changes the supply speed after completions and deliveries at this second.</summary>
        internal void ChangeSpeed(long time, int speedPermille)
        {
            if (Work is { } work)
            {
                if (work.SpeedPermille != speedPermille)
                {
                    SetWork(work.WithRate(time, work.Workers, speedPermille));
                }
            }
            else if (speedPermille != IntegerMath.PermilleScale && !LegacyUntil.HasValue && StartedAt is long start && EndsAt is long end)
            {
                // A fixed timer earns one worker-second per second; retain that base rate when it resumes.
                SetWork(new ResearchWork(time, end - start, end - time, 1, speedPermille));
            }
        }

        /// <summary>Keeps the next event in sync with the current labor segment.</summary>
        private void SetWork(ResearchWork work)
        {
            Work = work;
            EndsAt = work.EndsAt;
        }
    }

    /// <summary>The work remaining at a rate change, which can include a fraction of a worker-second.</summary>
    public sealed class ResearchWork
    {
        /// <summary>Restores a labor segment from a snapshot or save.</summary>
        /// <param name="segmentStartedAt">City-clock second when the rate took effect.</param>
        /// <param name="total">Total work required in worker-seconds.</param>
        /// <param name="remaining">Whole worker-seconds outstanding when the segment started.</param>
        /// <param name="workers">Staff assigned to the research, or one for a converted fixed timer.</param>
        /// <param name="speedPermille">Share of normal work speed, from 0 to 1000.</param>
        /// <param name="remainingFraction">Fractional worker-second still outstanding, in thousandths.</param>
        public ResearchWork(long segmentStartedAt, long total, long remaining, int workers,
            int speedPermille = IntegerMath.PermilleScale, int remainingFraction = 0)
        {
            if (segmentStartedAt < 0 || total < 1 || total > long.MaxValue / IntegerMath.PermilleScale
                || remaining < 0 || remaining > total || workers < 0 || speedPermille < 0 || speedPermille > IntegerMath.PermilleScale
                || remainingFraction < 0 || remainingFraction >= IntegerMath.PermilleScale
                || (remainingFraction == 0 && remaining == 0) || (remainingFraction > 0 && remaining == total))
            {
                throw new ArgumentOutOfRangeException(nameof(remaining), "Invalid research labor segment.");
            }

            SegmentStartedAt = segmentStartedAt;
            Total = total;
            Remaining = remaining;
            RemainingFraction = remainingFraction;
            Workers = workers;
            SpeedPermille = speedPermille;
        }

        /// <summary>The city-clock second at which the current work rate took effect.</summary>
        public long SegmentStartedAt { get; }

        /// <summary>The node's full work requirement in worker-seconds.</summary>
        public long Total { get; }

        /// <summary>The whole worker-seconds still required at the segment's start.</summary>
        public long Remaining { get; }

        /// <summary>The additional fraction of a worker-second still required at the segment's start, in thousandths.</summary>
        public int RemainingFraction { get; }

        /// <summary>Assigned workers before applying the supply speed.</summary>
        public int Workers { get; }

        /// <summary>The rate from this segment's start, in permille of the normal rate.</summary>
        public int SpeedPermille { get; }

        /// <summary>Work outstanding at the segment's start, in thousandths of a worker-second.</summary>
        private long RemainingMilli => checked(Remaining * IntegerMath.PermilleScale + RemainingFraction);

        /// <summary>Work earned each second, in thousandths of a worker-second.</summary>
        private long Rate => (long)Workers * SpeedPermille;

        /// <summary>The first second at which work reaches its requirement, or null when the work rate is zero.</summary>
        public long? EndsAt => Rate == 0 ? (long?)null : checked(SegmentStartedAt + IntegerMath.CeilDiv(RemainingMilli, Rate));

        /// <summary>The work outstanding at the given clock, rounded up to whole worker-seconds.</summary>
        public long RemainingAt(long time) => IntegerMath.CeilDiv(RemainingMilliAt(time), IntegerMath.PermilleScale);

        /// <summary>The exact work outstanding at the given clock, in thousandths of a worker-second.</summary>
        internal long RemainingMilliAt(long time)
        {
            long elapsed = time > SegmentStartedAt ? time - SegmentStartedAt : 0;
            return EndsAt <= time ? 0 : checked(RemainingMilli - elapsed * Rate);
        }

        /// <summary>Starts a segment at the new rate after crediting all work that has already elapsed.</summary>
        internal ResearchWork WithRate(long time, int workers, int speedPermille)
        {
            long remaining = Math.DivRem(RemainingMilliAt(time), IntegerMath.PermilleScale, out long fraction);
            return new ResearchWork(time, Total, remaining, workers, speedPermille, (int)fraction);
        }
    }
}
