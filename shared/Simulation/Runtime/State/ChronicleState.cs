#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// A city's progress through the Chronicle (<c>04</c> section 20, M1-04): the open chapter, the completed goals, and the counters the
    /// goals read. The counters never go down: they live in the city, not in a building, so an upgrade (and later a move or a demolition,
    /// M1-06) never touches them. Only the engine changes it, through <see cref="Settlement.Simulator"/> and <see cref="Rules.CityRules"/>.
    /// </summary>
    public sealed class ChronicleState
    {
        /// <summary>The completed goals, sorted by id, each once.</summary>
        private readonly List<GoalRecord> _goals;

        /// <summary>Every item made by recipes since the city began, by item.</summary>
        private readonly ItemTotals _produced = new ItemTotals();

        /// <summary>The produced counters at the second the open chapter opened: a chapter's <c>Produced</c> goals count from there.</summary>
        private readonly ItemTotals _baseline = new ItemTotals();

        /// <summary>Supply units received into the town pantry since founding, tallied by item.</summary>
        private readonly ItemTotals _suppliesDelivered = new ItemTotals();

        /// <summary>Whole supply units used for upkeep since founding, tallied by item.</summary>
        private readonly ItemTotals _upkeepConsumed = new ItemTotals();

        /// <summary>A Chronicle no chapter of which has opened yet: what a new city starts with.</summary>
        public ChronicleState()
            : this(0, null, null, null, 0, 0, false)
        {
        }

        /// <summary>Restores a Chronicle with every value, for example from the database.</summary>
        /// <param name="openChapter">The number of the open chapter, or 0 before the first opens (the first advance opens chapter 1).</param>
        /// <param name="goals">The completed goals, in any order, each once; null for none.</param>
        /// <param name="produced">The produced counters, each item once, every quantity at least 0; null for none.</param>
        /// <param name="baseline">The counters when the open chapter opened, each at most its produced counter; null for none.</param>
        /// <param name="ordersFulfilled">The merchant orders fulfilled since the city began, at least 0 (M1-05 raises it).</param>
        /// <param name="caravansFulfilled">The caravans fulfilled since the city began, at least 0 (M1-05 raises it).</param>
        /// <param name="townNamed">Whether the town has a name (M1-06 sets it).</param>
        /// <param name="suppliesDelivered">Cumulative accepted pantry deliveries, or null before the first delivery.</param>
        /// <param name="upkeepConsumed">Cumulative upkeep units used, or null before the first consumption.</param>
        /// <param name="charterBaseline">The counters when a Charter epilogue opened, or null before opening.</param>
        /// <exception cref="ArgumentException">The values don't form a valid Chronicle; the message says which rule they break.</exception>
        public ChronicleState(
            int openChapter,
            IEnumerable<GoalRecord>? goals,
            IEnumerable<KeyValuePair<ItemId, long>>? produced,
            IEnumerable<KeyValuePair<ItemId, long>>? baseline,
            long ordersFulfilled,
            long caravansFulfilled,
            bool townNamed,
            IEnumerable<KeyValuePair<ItemId, long>>? suppliesDelivered = null,
            IEnumerable<KeyValuePair<ItemId, long>>? upkeepConsumed = null,
            CharterGoalBaseline? charterBaseline = null)
        {
            if (openChapter < 0 || ordersFulfilled < 0 || caravansFulfilled < 0)
            {
                throw new ArgumentException("The open chapter and the fulfilled counters must not be negative.");
            }

            OpenChapter = openChapter;
            OrdersFulfilled = ordersFulfilled;
            CaravansFulfilled = caravansFulfilled;
            TownNamed = townNamed;
            _goals = new List<GoalRecord>(goals ?? Array.Empty<GoalRecord>());
            _goals.Sort((left, right) => left.Id.CompareTo(right.Id));
            for (int index = 1; index < _goals.Count; index++)
            {
                if (_goals[index].Id == _goals[index - 1].Id)
                {
                    throw new ArgumentException(FormattableString.Invariant($"Goal {_goals[index].Id} is listed twice."), nameof(goals));
                }
            }

            Fill(_produced, produced, nameof(produced));
            Fill(_baseline, baseline, nameof(baseline));
            Fill(_suppliesDelivered, suppliesDelivered, nameof(suppliesDelivered));
            Fill(_upkeepConsumed, upkeepConsumed, nameof(upkeepConsumed));
            if (charterBaseline is not null)
            {
                if (charterBaseline.OrdersFulfilled > ordersFulfilled)
                {
                    throw new ArgumentException("The Charter baseline cannot exceed the fulfilled order counter.", nameof(charterBaseline));
                }

                foreach (KeyValuePair<ItemId, long> entry in charterBaseline.UpkeepConsumed)
                {
                    if (entry.Value > _upkeepConsumed.Get(entry.Key))
                    {
                        throw new ArgumentException("The Charter baseline cannot exceed an upkeep counter.", nameof(charterBaseline));
                    }
                }
            }

            CharterBaseline = charterBaseline;
            foreach (KeyValuePair<ItemId, long> pair in _baseline)
            {
                if (pair.Value > _produced.Get(pair.Key))
                {
                    throw new ArgumentException(FormattableString.Invariant($"The baseline of {pair.Key} is above its produced counter."), nameof(baseline));
                }
            }

            Goals = _goals.AsReadOnly();
        }

        /// <summary>The number of the open chapter: 0 before the first opens, then 1, 2, … (the last stays open once done).</summary>
        public int OpenChapter { get; private set; }

        /// <summary>The completed goals, sorted by id.</summary>
        public IReadOnlyList<GoalRecord> Goals { get; }

        /// <summary>The produced counters, sorted by item id; an item never made is not listed.</summary>
        public IReadOnlyDictionary<ItemId, long> Produced => _produced;

        /// <summary>The produced counters at the second the open chapter opened, sorted by item id.</summary>
        public IReadOnlyDictionary<ItemId, long> Baseline => _baseline;

        /// <summary>The merchant orders fulfilled since the city began (M1-05 raises it).</summary>
        public long OrdersFulfilled { get; private set; }

        /// <summary>The caravans fulfilled since the city began (M1-05 raises it).</summary>
        public long CaravansFulfilled { get; private set; }

        /// <summary>Total supplies delivered into the town pantry, by item.</summary>
        public IReadOnlyDictionary<ItemId, long> SuppliesDelivered => _suppliesDelivered;

        /// <summary>Total whole supply units used for upkeep, by item.</summary>
        public IReadOnlyDictionary<ItemId, long> UpkeepConsumed => _upkeepConsumed;

        /// <summary>The epilogue's counting baseline, absent until the Charter is earned.</summary>
        public CharterGoalBaseline? CharterBaseline { get; private set; }

        /// <summary>Whether the town has a name (M1-06 sets it).</summary>
        public bool TownNamed { get; private set; }

        /// <summary>Marks the town named (M1-06): the player gave it a name; it stays named.</summary>
        internal void NameTown() => TownNamed = true;

        /// <summary>How much of an item recipes have made since the city began.</summary>
        public long ProducedOf(ItemId item) => _produced.Get(item);

        /// <summary>How much of an item recipes have made since the open chapter opened.</summary>
        public long ProducedInChapter(ItemId item) => checked(_produced.Get(item) - _baseline.Get(item));

        /// <summary>Looks up a completed goal.</summary>
        /// <param name="id">The goal's id.</param>
        /// <param name="record">The goal's record, when it is completed.</param>
        /// <returns>True when the goal is completed.</returns>
        public bool TryGetGoal(GoalId id, [NotNullWhen(true)] out GoalRecord? record)
        {
            int index = IndexOf(id);
            record = index >= 0 ? _goals[index] : null;
            return index >= 0;
        }

        /// <summary>Adds a cycle's outputs to the produced counters (the currency too: only a recipe makes it count).</summary>
        internal void AddProduced(IReadOnlyList<ItemQuantity> outputs)
        {
            for (int index = 0; index < outputs.Count; index++)
            {
                ItemQuantity output = outputs[index];
                _produced.Set(output.Item, checked(_produced.Get(output.Item) + output.Quantity));
            }
        }

        /// <summary>Records goods that actually entered the town pantry.</summary>
        internal void CountSupplyDelivery(ItemId item, long quantity) =>
            _suppliesDelivered.Set(item, checked(_suppliesDelivered.Get(item) + quantity));

        /// <summary>Records units opened for actual upkeep, without counting covered seconds twice.</summary>
        internal void CountUpkeepConsumption(ItemId item, long quantity) =>
            _upkeepConsumed.Set(item, checked(_upkeepConsumed.Get(item) + quantity));

        /// <summary>The quantity actually delivered into the pantry since founding.</summary>
        internal long SupplyDeliveredOf(ItemId item) => _suppliesDelivered.Get(item);

        /// <summary>The quantity consumed by upkeep in the requested counting window.</summary>
        internal long UpkeepConsumedOf(ItemId item, GoalCounterScope scope) =>
            scope == GoalCounterScope.Charter
                ? CharterBaseline is CharterGoalBaseline baseline ? _upkeepConsumed.Get(item) - baseline.UpkeepOf(item) : 0
                : _upkeepConsumed.Get(item);

        /// <summary>Copies the counters at the Charter before subsequent events can change them.</summary>
        internal void RecordCharter(SurveyState survey, MapDefinition? map)
        {
            var explored = new SortedDictionary<char, int>();
            if (map?.Survey is not null)
            {
                for (int index = 0; index < survey.Discovered.Count; index++)
                {
                    SurveyTile tile = survey.Discovered[index];
                    if (map.IsSurveyableLand(tile.X, tile.Y))
                    {
                        char area = map.AreaAt(tile.X, tile.Y);
                        explored.TryGetValue(area, out int count);
                        explored[area] = count + 1;
                    }
                }
            }

            CharterBaseline = new CharterGoalBaseline(OrdersFulfilled, _upkeepConsumed, explored);
        }

        /// <summary>Counts one more board order fulfilled (<see cref="Rules.MerchantRules.FulfilOrder"/>); the counter never goes down.</summary>
        internal void CountOrderFulfilled() => OrdersFulfilled = checked(OrdersFulfilled + 1);

        /// <summary>Counts one more caravan fulfilled (<see cref="Rules.MerchantRules.FulfilCaravan"/>); the counter never goes down.</summary>
        internal void CountCaravanFulfilled() => CaravansFulfilled = checked(CaravansFulfilled + 1);

        /// <summary>Opens a chapter: its <c>Produced</c> goals count from the counters of now.</summary>
        internal void OpenChapterNumber(int number)
        {
            OpenChapter = number;
            foreach (KeyValuePair<ItemId, long> pair in _produced)
            {
                _baseline.Set(pair.Key, pair.Value);
            }
        }

        /// <summary>Records a goal as completed at <paramref name="time"/>; the caller has checked that it is not completed yet.</summary>
        internal void Complete(GoalId id, long time)
        {
            int index = IndexOf(id);
            if (index >= 0)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Goal {id} is completed already."));
            }

            _goals.Insert(~index, new GoalRecord(id, time));
        }

        /// <summary>The index of a goal in the sorted list, or the bitwise complement of where it belongs.</summary>
        private int IndexOf(GoalId id)
        {
            int low = 0;
            int high = _goals.Count - 1;
            while (low <= high)
            {
                int middle = low + ((high - low) / 2);
                int order = _goals[middle].Id.CompareTo(id);
                if (order == 0)
                {
                    return middle;
                }

                if (order < 0)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle - 1;
                }
            }

            return ~low;
        }

        /// <summary>Fills counters from restored quantities: each item once, none negative.</summary>
        private static void Fill(ItemTotals totals, IEnumerable<KeyValuePair<ItemId, long>>? quantities, string name)
        {
            foreach (KeyValuePair<ItemId, long> quantity in quantities ?? Array.Empty<KeyValuePair<ItemId, long>>())
            {
                if (totals.ContainsKey(quantity.Key) || quantity.Value < 0)
                {
                    throw new ArgumentException(FormattableString.Invariant($"{quantity.Key} is listed twice or below 0."), name);
                }

                totals.Set(quantity.Key, quantity.Value);
            }
        }
    }
}
