using CityBuilder.BalanceSim.Output;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim;

/// <summary>Where a coin spent by an action counts in the summary (core-instructions/24-economy-design.md → Metrics we track).</summary>
public enum SpendCategory
{
    /// <summary>Placing a building.</summary>
    Placement,

    /// <summary>Upgrading a building.</summary>
    Upgrade,

    /// <summary>Starting a research node.</summary>
    Research,

    /// <summary>Road tiles and bridges.</summary>
    Roads,
}

/// <summary>
/// Everything one run measures: it advances the city (so it sees the exact completion times), adds up the settlement reports, measures stall
/// and idle-worker time per step, keeps the milestones and the timeline rows. All sums are integers in ordinal key order, so the same run
/// always records the same values.
/// </summary>
public sealed class RunRecorder
{
    /// <summary>Seconds from the start when each Chronicle chapter opened.</summary>
    public IReadOnlyDictionary<int, long> ChapterStarts => _chapterStarts;

    /// <summary>Ordered by chapter number for stable reports.</summary>
    private readonly SortedDictionary<int, long> _chapterStarts = [];

    /// <summary>Time of the research effect that grants the Charter, if reached.</summary>
    public long? CharterAt { get; private set; }

    /// <summary>The exact research intervals up to the Charter or the end of the run.</summary>
    public ResearchTiming ResearchTime { get; } = new();

    /// <summary>One-time coins claimed from goals.</summary>
    public long CoinsFromGoals { get; private set; }

    /// <summary>Seconds without an affordable project.</summary>
    public long NothingAffordableSeconds { get; private set; }

    /// <summary>Start times of visits with no productive decision.</summary>
    public IReadOnlyList<long> EmptyVisits => _emptyVisits;

    /// <summary>The number of times a strategy had the opportunity to act during a visit.</summary>
    public long DecisionSteps { get; private set; }

    /// <summary>Counts one scheduled opportunity for the strategy to act.</summary>
    internal void DecisionStep() => DecisionSteps++;

    /// <summary>Visits that ended without a decision, in run order.</summary>
    private readonly List<long> _emptyVisits = [];

    /// <summary>Records a whole visit without a useful action.</summary>
    internal void EmptyVisit(long start) => _emptyVisits.Add(start);

    /// <summary>Counts only the purse increase of a successful claim.</summary>
    internal void GoalPaid(long coins) => CoinsFromGoals = checked(CoinsFromGoals + coins);

    /// <summary>The game content.</summary>
    private readonly GameContent _content;

    /// <summary>The timeline's column layout.</summary>
    private readonly Timeline _timeline;

    /// <summary>The coins spent per category.</summary>
    private readonly long[] _spent = new long[Enum.GetValues<SpendCategory>().Length];

    /// <summary>The rejected actions, by "action: error code".</summary>
    private readonly SortedDictionary<string, int> _rejections = new(StringComparer.Ordinal);

    /// <summary>The goods produced, per item id.</summary>
    private readonly SortedDictionary<string, long> _produced = new(StringComparer.Ordinal);

    /// <summary>The goods consumed by recipes, per item id.</summary>
    private readonly SortedDictionary<string, long> _consumed = new(StringComparer.Ordinal);

    /// <summary>The goods walkers handed to projects, per item id.</summary>
    private readonly SortedDictionary<string, long> _delivered = new(StringComparer.Ordinal);

    /// <summary>The goods walkers put into stores, per item id.</summary>
    private readonly SortedDictionary<string, long> _moved = new(StringComparer.Ordinal);

    /// <summary>The producer-seconds per building type and state (<c>Running</c>, <c>Upgrading</c> or a stall reason's API text).</summary>
    private readonly SortedDictionary<string, SortedDictionary<string, long>> _producerSeconds = new(StringComparer.Ordinal);

    /// <summary>The research starts in order, with their clock seconds.</summary>
    private readonly List<(ResearchId Research, long At)> _researchStarts = [];

    /// <summary>The research completions in order, with their clock seconds.</summary>
    private readonly List<(ResearchId Research, long At)> _researchDone = [];

    /// <summary>Per building type, the second its first building completed, and the second one first reached the type's max level.</summary>
    private readonly SortedDictionary<string, (long? FirstBuilt, long? FirstMax)> _buildingMilestones = new(StringComparer.Ordinal);

    /// <summary>The coins produced per day of the run (day 0 is the first 24 hours), at the step resolution.</summary>
    private readonly SortedDictionary<long, long> _coinsPerDay = [];

    /// <summary>The timeline rows written so far.</summary>
    private readonly List<string[]> _rows = [];

    /// <summary>The coins produced up to the last timeline row.</summary>
    private long _coinsAtLastRow;

    /// <summary>The clock second of the last timeline row.</summary>
    private long _lastRowAt;

    /// <summary>Creates the recorder of one run.</summary>
    /// <param name="content">The game content.</param>
    public RunRecorder(GameContent content)
    {
        _content = content;
        _timeline = new Timeline(content);
    }

    /// <summary>The coins produced so far (the Trading Post's output: the only coin faucet).</summary>
    public long CoinsProduced { get; private set; }

    /// <summary>How many board orders the strategy fulfilled (M1-05).</summary>
    public int OrdersFulfilled { get; private set; }

    /// <summary>How many caravans the strategy fulfilled (M1-05).</summary>
    public int CaravansFulfilled { get; private set; }

    /// <summary>The coins board orders and caravans paid into the purse (M1-05): a faucet beside the Trading Post's own output.</summary>
    public long CoinsFromOrders { get; private set; }

    /// <summary>The second the first coins arrived, at the run's step resolution; null before.</summary>
    public long? FirstCoinsAt { get; private set; }

    /// <summary>
    /// The stamina every courier spent, summed: the seconds couriers walked while the player was absent (04 §2). Measured per advance as each
    /// courier's stamina drop, because <see cref="SettlementReport.CourierSeconds"/> is only the most one courier spent.
    /// </summary>
    public long StaminaSpent { get; private set; }

    /// <summary>How many times a courier ran out of stamina.</summary>
    public int TiredCouriers { get; private set; }

    /// <summary>The seconds measured for the shares below.</summary>
    public long MeasuredSeconds { get; private set; }

    /// <summary>The free workers summed over every measured second.</summary>
    public long IdleWorkerSeconds { get; private set; }

    /// <summary>The provided workers summed over every measured second.</summary>
    public long ProvidedWorkerSeconds { get; private set; }

    /// <summary>The measured seconds in which at least one worker was free.</summary>
    public long SecondsWithIdleWorkers { get; private set; }

    /// <summary>The timeline's header.</summary>
    public IReadOnlyList<string> TimelineHeader => _timeline.Header;

    /// <summary>The timeline rows.</summary>
    public IReadOnlyList<string[]> TimelineRows => _rows;

    /// <summary>The coins spent in one category.</summary>
    /// <param name="category">The category.</param>
    /// <returns>The coins.</returns>
    public long SpentOn(SpendCategory category) => _spent[(int)category];

    /// <summary>The rejected actions, by "action: error code", in ordinal order.</summary>
    public IReadOnlyDictionary<string, int> Rejections => _rejections;

    /// <summary>The goods produced, per item id.</summary>
    public IReadOnlyDictionary<string, long> Produced => _produced;

    /// <summary>The coins produced per day of the run (day 0 is the first 24 hours).</summary>
    public IReadOnlyDictionary<long, long> CoinsPerDay => _coinsPerDay;

    /// <summary>The goods consumed by recipes, per item id.</summary>
    public IReadOnlyDictionary<string, long> Consumed => _consumed;

    /// <summary>The goods handed to projects, per item id.</summary>
    public IReadOnlyDictionary<string, long> Delivered => _delivered;

    /// <summary>The goods put into stores by walkers, per item id.</summary>
    public IReadOnlyDictionary<string, long> Moved => _moved;

    /// <summary>The producer-seconds per building type and state.</summary>
    public IReadOnlyDictionary<string, SortedDictionary<string, long>> ProducerSeconds => _producerSeconds;

    /// <summary>The research starts in order.</summary>
    public IReadOnlyList<(ResearchId Research, long At)> ResearchStarts => _researchStarts;

    /// <summary>The research completions in order.</summary>
    public IReadOnlyList<(ResearchId Research, long At)> ResearchDone => _researchDone;

    /// <summary>The building milestones per type id.</summary>
    public IReadOnlyDictionary<string, (long? FirstBuilt, long? FirstMax)> BuildingMilestones => _buildingMilestones;

    /// <summary>Notes coins an action spent.</summary>
    /// <param name="category">Where they count.</param>
    /// <param name="coins">How many.</param>
    public void Spent(SpendCategory category, long coins) => _spent[(int)category] = checked(_spent[(int)category] + coins);

    /// <summary>Notes a fulfilled board order or caravan and the coins it paid (M1-05).</summary>
    /// <param name="caravan">Whether it was the caravan.</param>
    /// <param name="coins">The price paid.</param>
    public void OrderPaid(bool caravan, long coins)
    {
        if (caravan)
        {
            CaravansFulfilled++;
        }
        else
        {
            OrdersFulfilled++;
        }

        CoinsFromOrders = checked(CoinsFromOrders + coins);
    }

    /// <summary>Notes an action the engine rejected.</summary>
    /// <param name="action">The rule's name.</param>
    /// <param name="code">The error code.</param>
    public void Rejected(string action, MutationErrorCode code)
    {
        string key = action + ": " + code;
        _rejections[key] = _rejections.GetValueOrDefault(key) + 1;
    }

    /// <summary>Notes a research start.</summary>
    /// <param name="research">The node.</param>
    /// <param name="at">The clock second.</param>
    public void ResearchStarted(ResearchId research, long at) => _researchStarts.Add((research, at));

    /// <summary>
    /// Advances the city and records the settlement sums, first coins, and the exact research milestones and intervals. Building completions
    /// use their existing timer when known, or the end of the advance for a building timer started during the step.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <param name="elapsedSeconds">The seconds to advance, at least 0.</param>
    /// <param name="absentFrom">The second the player is absent from, or null when present (04 §2).</param>
    public void Advance(CityState city, long elapsedSeconds, long? absentFrom = null)
    {
        long start = city.Clock;
        ActiveResearch? research = city.ActiveResearch;
        var buildingEnds = new Dictionary<int, long>();
        foreach (Building building in city.Buildings)
        {
            if (building.PhaseEndsAt is long endsAt && building.Phase is BuildingPhase.Constructing or BuildingPhase.Upgrading)
            {
                buildingEnds[building.Id] = endsAt;
            }
        }

        var stamina = city.Couriers.ToDictionary(courier => (courier.StationId, courier.Slot), courier => courier.Stamina);
        SettlementReport report = Simulator.Advance(city, _content, elapsedSeconds, absentFrom);
        Settled(report, city.Clock);
        while (_chapterStarts.Count < city.Chronicle.OpenChapter)
        {
            int chapter = _chapterStarts.Count + 1;
            _chapterStarts[chapter] = chapter == 1 ? 0 : _content.Chapters[chapter - 2].Goals.Max(goal =>
                city.Chronicle.TryGetGoal(goal.Id, out GoalRecord? record) ? record.CompletedAt : city.Clock);
        }
        foreach (Courier courier in city.Couriers)
        {
            if (stamina.TryGetValue((courier.StationId, courier.Slot), out long before) && before > courier.Stamina)
            {
                StaminaSpent = checked(StaminaSpent + (before - courier.Stamina));
            }
        }

        foreach (ResearchId done in report.CompletedResearch)
        {
            // The engine updates this instance on deliveries and keeps the timer when removing it from the slot.
            long at = research is not null && research.Id == done && research.EndsAt is long endsAt ? endsAt : city.Clock;
            _researchDone.Add((done, at));
            if (_content.TryGetResearch(done, out ResearchDefinition? node) && node.Effects.OfType<GrantCharterEffect>().Any())
            {
                CharterAt ??= at;
            }
        }

        ResearchTime.RecordAdvance(start, CharterAt ?? city.Clock, research, _researchStarts.Count > 0 || city.CompletedResearch.Count > 0);

        foreach (int id in report.CompletedBuildings)
        {
            if (city.TryGetBuilding(id, out Building? building) && _content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition))
            {
                long at = buildingEnds.TryGetValue(id, out long endsAt) ? endsAt : city.Clock;
                (long? firstBuilt, long? firstMax) = _buildingMilestones.GetValueOrDefault(building.TypeId.Value);
                firstBuilt ??= at;
                if (building.Level >= definition.MaxLevel)
                {
                    firstMax ??= at;
                }

                _buildingMilestones[building.TypeId.Value] = (firstBuilt, firstMax);
            }
        }
    }

    /// <summary>
    /// Measures the city as it stands for the next <paramref name="seconds"/>: each producer's state (running, upgrading or its stall reason)
    /// and the free workers. The run calls it at the start of every step, so the shares are exact at the step's resolution.
    /// </summary>
    /// <param name="city">The city.</param>
    /// <param name="seconds">The length of the step.</param>
    public void Measure(CityState city, long seconds)
    {
        MeasuredSeconds += seconds;
        if (!HasAffordableProject(city))
        {
            NothingAffordableSeconds += seconds;
        }
        long free = CityQueries.FreeWorkers(city, _content);
        IdleWorkerSeconds = checked(IdleWorkerSeconds + (free * seconds));
        ProvidedWorkerSeconds = checked(ProvidedWorkerSeconds + (CityQueries.WorkersProvided(city, _content) * seconds));
        if (free > 0)
        {
            SecondsWithIdleWorkers += seconds;
        }

        foreach (Building building in city.Buildings)
        {
            if (!_content.TryGetBuilding(building.TypeId, out BuildingDefinition? definition)
                || definition.Kind != BuildingKind.Producer || building.Phase == BuildingPhase.Constructing)
            {
                continue;
            }

            string state = building.Phase == BuildingPhase.Upgrading ? "Upgrading"
                : StallReason.Of(city, _content, building)?.ToString() ?? "Running";
            if (!_producerSeconds.TryGetValue(building.TypeId.Value, out SortedDictionary<string, long>? states))
            {
                states = new SortedDictionary<string, long>(StringComparer.Ordinal);
                _producerSeconds[building.TypeId.Value] = states;
            }

            states[state] = states.GetValueOrDefault(state) + seconds;
        }
    }

    /// <summary>Can the purse fund an unlocked build, upgrade or available research? Goods can arrive later.</summary>
    private bool HasAffordableProject(CityState city)
    {
        // Only coins are due when a project is ordered.
        bool Affordable(IReadOnlyList<ItemQuantity> cost) =>
            cost.All(part => part.Item != _content.Currency || part.Quantity <= city.Purse);

        if (_content.Buildings.Any(type => Affordable(type.Cost) && CityQueries.IsUnlocked(city, _content, type.Id)
            && (type.MaxPerCity is null || CityQueries.CountOfType(city, type.Id) < type.MaxPerCity)))
        {
            return true;
        }

        return city.Buildings.Any(building => building.Phase is BuildingPhase.Idle or BuildingPhase.Producing
                && !building.HasUpgradeWaiting && !building.HasUpgradeQueued
                && building.Level < CityQueries.MaxLevel(city, _content, building.TypeId)
                && _content.TryGetBuilding(building.TypeId, out BuildingDefinition? type)
                && Affordable(type.GetLevel(building.Level + 1).UpgradeCost))
            || (city.ActiveResearch is null && CityQueries.ScienceBuilding(city, _content) is not null
                && _content.Research.Any(node => node.Era == city.Era && !city.HasCompletedResearch(node.Id)
                    && node.Prerequisites.All(city.HasCompletedResearch) && Affordable(node.Cost)));
    }

    /// <summary>Writes a timeline row for the city as it stands.</summary>
    /// <param name="city">The city.</param>
    /// <param name="present">Whether the player is checked in.</param>
    public void Sample(CityState city, bool present)
    {
        long earned = CoinsProduced - _coinsAtLastRow;
        long seconds = city.Clock - _lastRowAt;
        _rows.Add(_timeline.Row(city, present, earned, seconds));
        _coinsAtLastRow = CoinsProduced;
        _lastRowAt = city.Clock;
    }

    /// <summary>Adds a settlement report's sums.</summary>
    /// <param name="report">The report.</param>
    /// <param name="clock">The city clock after the advance.</param>
    public void Settled(SettlementReport report, long clock)
    {
        foreach (KeyValuePair<ItemId, long> pair in report.Produced)
        {
            Add(_produced, pair.Key, pair.Value);
            if (pair.Key == _content.Currency && pair.Value > 0)
            {
                CoinsProduced = checked(CoinsProduced + pair.Value);
                FirstCoinsAt ??= clock;
                long day = Math.Max(0, clock - 1) / 86_400;
                _coinsPerDay[day] = _coinsPerDay.GetValueOrDefault(day) + pair.Value;
            }
        }

        foreach (KeyValuePair<ItemId, long> pair in report.Consumed)
        {
            Add(_consumed, pair.Key, pair.Value);
        }

        foreach (KeyValuePair<ItemId, long> pair in report.Delivered)
        {
            Add(_delivered, pair.Key, pair.Value);
        }

        foreach (KeyValuePair<ItemId, long> pair in report.Moved)
        {
            Add(_moved, pair.Key, pair.Value);
        }

        TiredCouriers += report.TiredCouriers.Count;
    }

    /// <summary>Adds a quantity to a per-item sum.</summary>
    /// <param name="sums">The sums.</param>
    /// <param name="item">The item.</param>
    /// <param name="quantity">The quantity.</param>
    private static void Add(SortedDictionary<string, long> sums, ItemId item, long quantity) =>
        sums[item.Value] = checked(sums.GetValueOrDefault(item.Value) + quantity);
}
