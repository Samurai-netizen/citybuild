#nullable enable
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// What happened during one <see cref="Simulator.Advance"/> (<c>core-instructions/04-simulation-model.md</c>, section 11). It comes with
    /// every settled snapshot and is persisted as aggregated ledger entries. Every list is sorted, so two equal settlements give equal reports.
    /// </summary>
    public sealed class SettlementReport
    {
        /// <summary>The empty consumption map shared by settlements with no upkeep expense.</summary>
        private static readonly IReadOnlyDictionary<ItemId, long> _noUpkeepConsumed =
            new ReadOnlyDictionary<ItemId, long>(new Dictionary<ItemId, long>());

        /// <summary>The shared empty map for advances that complete no research.</summary>
        private static readonly IReadOnlyDictionary<ResearchId, long> _noResearchCompletedAt =
            new ReadOnlyDictionary<ResearchId, long>(new SortedDictionary<ResearchId, long>());

        /// <summary>Creates the report; only <see cref="SettlementReportBuilder.Build"/> does, with sorted lists. Each value is described on its property.</summary>
        internal SettlementReport(
            long elapsedSeconds,
            IReadOnlyDictionary<ItemId, long> produced,
            IReadOnlyDictionary<ItemId, long> consumed,
            IReadOnlyDictionary<ItemId, long> delivered,
            IReadOnlyDictionary<ItemId, long> moved,
            IReadOnlyDictionary<ItemId, long> refunded,
            IReadOnlyList<int> completedBuildings,
            IReadOnlyList<ResearchId> completedResearch,
            bool eraChanged,
            long courierSeconds,
            IReadOnlyList<TiredCourier> tiredCouriers,
            IReadOnlyList<GoalId> completedGoals,
            IReadOnlyDictionary<ItemId, long>? upkeepConsumed,
            SortedDictionary<ResearchId, long>? researchCompletedAt)
        {
            CompletedGoals = completedGoals;
            ElapsedSeconds = elapsedSeconds;
            Produced = produced;
            Consumed = consumed;
            UpkeepConsumed = upkeepConsumed ?? _noUpkeepConsumed;
            Delivered = delivered;
            Moved = moved;
            Refunded = refunded;
            CompletedBuildings = completedBuildings;
            CompletedResearch = completedResearch;
            ResearchCompletedAt = researchCompletedAt is null
                ? _noResearchCompletedAt
                : new ReadOnlyDictionary<ResearchId, long>(researchCompletedAt);
            EraChanged = eraChanged;
            CourierSeconds = courierSeconds;
            TiredCouriers = tiredCouriers;
        }

        /// <summary>The Chronicle goals that completed during the window, sorted by id (M1-04: the welcome-back line); their seconds are in the city's Chronicle.</summary>
        public IReadOnlyList<GoalId> CompletedGoals { get; }

        /// <summary>The seconds the city clock moved: the elapsed time asked for, or 0 when that was below 0.</summary>
        public long ElapsedSeconds { get; }

        /// <summary>The outputs of the cycles that completed, per item in ordinal order; only items above 0.</summary>
        public IReadOnlyDictionary<ItemId, long> Produced { get; }

        /// <summary>The inputs of the cycles that started, per item in ordinal order; only items above 0.</summary>
        public IReadOnlyDictionary<ItemId, long> Consumed { get; }

        /// <summary>Whole pantry units opened for city upkeep, per item in ordinal order.</summary>
        public IReadOnlyDictionary<ItemId, long> UpkeepConsumed { get; }

        /// <summary>The goods walkers handed to projects, used up there (<c>04</c> section 16), per item in ordinal order; only items above 0.</summary>
        public IReadOnlyDictionary<ItemId, long> Delivered { get; }

        /// <summary>The goods walkers put into stores or a pantry, per item in ordinal order; only items above 0. A returned load is not counted: it only goes back.</summary>
        public IReadOnlyDictionary<ItemId, long> Moved { get; }

        /// <summary>
        /// The inputs of the cycles that an upgrade ended when its last good arrived during the advance (<c>04</c> section 8), per item in ordinal
        /// order; only items above 0. An upgrade started by a mutation names its refund in the mutation's result instead.
        /// </summary>
        public IReadOnlyDictionary<ItemId, long> Refunded { get; }

        /// <summary>The buildings whose construction or upgrade completed, by ascending id, each once.</summary>
        public IReadOnlyList<int> CompletedBuildings { get; }

        /// <summary>The research nodes that completed, in ordinal id order.</summary>
        public IReadOnlyList<ResearchId> CompletedResearch { get; }

        /// <summary>The actual city-clock second each node completed, including a project promoted mid-advance.</summary>
        public IReadOnlyDictionary<ResearchId, long> ResearchCompletedAt { get; }

        /// <summary>Whether the city entered a new era. Always false until the era transition exists (M2, <c>25</c>).</summary>
        public bool EraChanged { get; }

        /// <summary>
        /// The most stamina one courier spent during the advance, in seconds (<c>04</c> sections 2 and 11): 0 when none did, so always 0 while
        /// the player is present. A walk spends at its arrival.
        /// </summary>
        public long CourierSeconds { get; }

        /// <summary>The couriers whose stamina ran out during the advance, by (station, slot), each with the second it did.</summary>
        public IReadOnlyList<TiredCourier> TiredCouriers { get; }
    }
}
