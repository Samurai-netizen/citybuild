#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// A building placed in a city (<c>core-instructions/04-simulation-model.md</c>, sections 3, 4 and 16): its phase, workers and labor, its
    /// store and the goods its project still needs. Times are city-clock seconds and labor is in worker-seconds. Only the engine changes a
    /// building, through <see cref="Rules.CityRules"/> and <see cref="Settlement.Simulator"/>; everything else reads it. The fields a phase
    /// doesn't use are 0, and <see cref="PhaseEndsAt"/> is null (<see cref="BuildingPhase"/>). A <b>construction site</b> is
    /// <see cref="BuildingPhase.Constructing"/> without a timer and with needs; an <b>upgrade waiting for goods</b> is an
    /// <see cref="BuildingPhase.Idle"/> or <see cref="BuildingPhase.Producing"/> building with needs. A <b>queued order</b> (CR-0013) has a
    /// <see cref="QueuedOrder"/>: a construction in the <see cref="BuildingPhase.Queued"/> phase, or a queued upgrade of an idle or producing
    /// building without needs.
    /// </summary>
    public sealed class Building
    {
        /// <summary>The goods in the building's store, only quantities above 0, sorted by item id.</summary>
        private readonly ItemTotals _store = new ItemTotals();

        /// <summary>The goods the building's project still needs, only quantities above 0, sorted by item id; empty when no project waits.</summary>
        private readonly ItemTotals _needs = new ItemTotals();

        /// <summary>
        /// Restores a building with every field, for example from the database. The values must form a valid building: the checks below are
        /// those that need no content (that the type exists and the level is within its max is the caller's business).
        /// </summary>
        /// <param name="id">The building's id in its city, at least 1.</param>
        /// <param name="typeId">The building type.</param>
        /// <param name="x">The tile column, at least 0.</param>
        /// <param name="y">The tile row, at least 0.</param>
        /// <param name="level">The level, at least 1.</param>
        /// <param name="assignedWorkers">The workers assigned, at least 0, and 0 while constructing.</param>
        /// <param name="phase">What the building is doing.</param>
        /// <param name="phaseStartedAt">When the phase (or, while producing, the cycle) started; 0 when idle.</param>
        /// <param name="phaseEndsAt">
        /// When the phase ends: set for timed construction, upgrades and production; null when idle or waiting, including a paused crew
        /// project or a frozen cycle. Never before the start. While producing it is the first second when the current rate can finish the remaining labor.
        /// </param>
        /// <param name="targetLevel">The level an upgrade reaches, <paramref name="level"/> + 1, while upgrading; otherwise 0.</param>
        /// <param name="cycleLabor">The running cycle's labor, at least 1, while producing; otherwise 0.</param>
        /// <param name="laborRemaining">Whole worker-seconds left at <paramref name="segmentStartedAt"/>, up to <paramref name="cycleLabor"/> while producing.</param>
        /// <param name="segmentStartedAt">When the worker count last changed in the running cycle, while producing; otherwise 0.</param>
        /// <param name="store">
        /// The goods in the store, each at most once, none below 0 (0 is left out); null for none. Whether the level's store holds each good is
        /// the caller's business, like the level.
        /// </param>
        /// <param name="needs">
        /// The goods the project still needs, each at most once, none below 0 (0 is left out); null for none. Needs are allowed on a construction
        /// site (constructing without an end) and on an idle or producing building (its upgrade waits for them), nowhere else.
        /// </param>
        /// <param name="paused">
        /// Whether the player paused the building (CR-0008 D23); never while constructing. That only producers and courier stations are paused
        /// is the caller's business, like the level.
        /// </param>
        /// <param name="queuedOrder">
        /// The building's place in the builder queue (CR-0013): at least 1 for a queued construction (phase queued) or a queued upgrade (idle or
        /// producing, without needs); otherwise 0. That orders are unique and below the city's next order is the city's check.
        /// </param>
        /// <param name="stockpile">Whether a Trading Post waits for full input stock between ordinary sales.</param>
        /// <param name="constructionWorkers">The residents assigned to a crew project, including while it waits for goods.</param>
        /// <param name="constructionWorkRemaining">The exact work units remaining when the current crew segment began, or 0 without a crew project.</param>
        /// <param name="constructionSegmentStartedAt">The clock at the start of the active crew segment, or 0 without one.</param>
        /// <param name="constructionUnderShortage">Whether the active crew segment uses its shortage rate.</param>
        /// <param name="cycleSpeedPermille">The current cycle's share of normal work speed, from 0 to 1000.</param>
        /// <param name="laborRemainingFraction">The fractional labor remaining at the segment's start, in thousandths of a worker-second.</param>
        /// <exception cref="ArgumentException">The values don't form a valid building; the message says which rule they break.</exception>
        public Building(
            int id,
            BuildingTypeId typeId,
            int x,
            int y,
            int level,
            int assignedWorkers,
            BuildingPhase phase,
            long phaseStartedAt,
            long? phaseEndsAt,
            int targetLevel,
            long cycleLabor,
            long laborRemaining,
            long segmentStartedAt,
            IEnumerable<KeyValuePair<ItemId, long>>? store = null,
            IEnumerable<KeyValuePair<ItemId, long>>? needs = null,
            bool paused = false,
            int queuedOrder = 0,
            bool stockpile = false,
            int constructionWorkers = 0,
            long constructionWorkRemaining = 0,
            long constructionSegmentStartedAt = 0,
            bool constructionUnderShortage = false,
            int cycleSpeedPermille = IntegerMath.PermilleScale,
            int laborRemainingFraction = 0)
        {
            Id = id;
            TypeId = typeId;
            X = x;
            Y = y;
            Level = level;
            AssignedWorkers = assignedWorkers;
            ConstructionWorkers = constructionWorkers;
            ConstructionWorkRemaining = constructionWorkRemaining;
            ConstructionSegmentStartedAt = constructionSegmentStartedAt;
            ConstructionUnderShortage = constructionUnderShortage;
            Phase = phase;
            PhaseStartedAt = phaseStartedAt;
            PhaseEndsAt = phaseEndsAt;
            TargetLevel = targetLevel;
            CycleLabor = cycleLabor;
            LaborRemaining = laborRemaining;
            LaborRemainingFraction = laborRemainingFraction;
            CycleSpeedPermille = cycleSpeedPermille;
            SegmentStartedAt = segmentStartedAt;
            Paused = paused;
            Stockpile = stockpile;
            QueuedOrder = queuedOrder;
            Store = _store;
            Needs = _needs;

            string? problem = Fill(_store, store, "store") ?? Fill(_needs, needs, "needs") ?? FindProblem();
            if (problem != null)
            {
                throw new ArgumentException(FormattableString.Invariant($"Building {Id} is not valid: {problem}"));
            }
        }

        /// <summary>The building's id in its city: unique, never reused, given in placement order from 1.</summary>
        public int Id { get; }

        /// <summary>The building type.</summary>
        public BuildingTypeId TypeId { get; }

        /// <summary>The tile column, from 0 to the grid width − 1. Every building takes one tile in M0. A move changes it (M1-06).</summary>
        public int X { get; private set; }

        /// <summary>The tile row, from 0 to the grid height − 1. A move changes it (M1-06).</summary>
        public int Y { get; private set; }

        /// <summary>Puts the building on another tile (M1-06, a move); nothing else changes. The caller checks the tile.</summary>
        internal void MoveTo(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>The current level, from 1 to the type's max level. It rises when an upgrade completes.</summary>
        public int Level { get; private set; }

        /// <summary>
        /// The workers assigned by the player (or by auto-staffing when construction completes). They stay assigned during an upgrade; houses
        /// never have any.
        /// </summary>
        public int AssignedWorkers { get; private set; }

        /// <summary>Residents assigned to the building's construction or upgrade.</summary>
        public int ConstructionWorkers { get; private set; }

        /// <summary>Exact work units remaining when the current crew segment began.</summary>
        public long ConstructionWorkRemaining { get; private set; }

        /// <summary>The clock when the current construction segment began, or zero when no crew is working.</summary>
        public long ConstructionSegmentStartedAt { get; private set; }

        /// <summary>Whether the current crew segment runs at its shortage rate.</summary>
        public bool ConstructionUnderShortage { get; private set; }

        /// <summary>What the building is doing.</summary>
        public BuildingPhase Phase { get; private set; }

        /// <summary>When the current phase started, or while producing, when the running cycle started; 0 when idle.</summary>
        public long PhaseStartedAt { get; private set; }

        /// <summary>When the current phase ends: the construction, upgrade or cycle completes at this second. Null when idle or frozen.</summary>
        public long? PhaseEndsAt { get; private set; }

        /// <summary>The level an upgrade reaches (the level plus one) while upgrading; otherwise 0.</summary>
        public int TargetLevel { get; private set; }

        /// <summary>The running cycle's labor in worker-seconds, fixed when the cycle starts (research reductions included); 0 unless producing.</summary>
        public long CycleLabor { get; private set; }

        /// <summary>
        /// The whole worker-seconds remaining at <see cref="SegmentStartedAt"/>, in addition to <see cref="LaborRemainingFraction"/>.
        /// Zero outside a cycle.
        /// </summary>
        public long LaborRemaining { get; private set; }

        /// <summary>The outstanding fraction of a worker-second at the current segment's start, measured in thousandths.</summary>
        public int LaborRemainingFraction { get; private set; }

        /// <summary>The current production work speed in permille of the assigned workers' normal rate.</summary>
        public int CycleSpeedPermille { get; private set; }

        /// <summary>When the running cycle's current labor segment (one staffing and supply rate) started; 0 unless producing.</summary>
        public long SegmentStartedAt { get; private set; }

        /// <summary>
        /// Whether the player paused the building (<c>04</c> sections 4, 6 and 19, CR-0008 D23 and D24): a paused producer starts no cycle (a
        /// running one finishes), a paused courier station's couriers go home and stay there. Its store stays open; it stays through an upgrade.
        /// </summary>
        public bool Paused { get; private set; }

        /// <summary>Whether this Trading Post waits for full input stock before starting its next ordinary sale.</summary>
        public bool Stockpile { get; private set; }

        /// <summary>
        /// The order's place in the builder queue (CR-0013): the city's order counter when it was queued, so the lowest starts first; 0 when
        /// the building has no queued order.
        /// </summary>
        public int QueuedOrder { get; private set; }

        /// <summary>
        /// The goods in the building's store (<c>04</c> section 16), by item id; a good it holds none of is absent. The level's
        /// <see cref="BuildingLevelDefinition.Storage"/> says which goods the store holds and their limits.
        /// </summary>
        public IReadOnlyDictionary<ItemId, long> Store { get; }

        /// <summary>
        /// The goods the building's project still needs (<c>04</c> section 16), by item id: a construction site's or a waiting upgrade's. Empty
        /// when no project waits.
        /// </summary>
        public IReadOnlyDictionary<ItemId, long> Needs { get; }

        /// <summary>Whether the building is a construction site: placed, waiting for goods, its build timer not running yet.</summary>
        public bool IsConstructionSite => Phase == BuildingPhase.Constructing && _needs.Count > 0;

        /// <summary>Whether an ordered upgrade awaits goods or a crew while the building continues working (<c>04</c> section 8).</summary>
        public bool HasUpgradeWaiting =>
            (Phase == BuildingPhase.Idle || Phase == BuildingPhase.Producing) && (_needs.Count > 0 || ConstructionWorkRemaining > 0);

        /// <summary>Whether an upgrade waits in the builder queue (CR-0013): the building keeps working and takes no builder slot yet.</summary>
        public bool HasUpgradeQueued => (Phase == BuildingPhase.Idle || Phase == BuildingPhase.Producing) && QueuedOrder > 0;

        /// <summary>
        /// Whether the building is built: neither under construction (a construction site too) nor queued. Only a built building provides
        /// workers, hosts research, carries goods or unlocks routes.
        /// </summary>
        public bool IsBuilt => Phase != BuildingPhase.Constructing && Phase != BuildingPhase.Queued;

        /// <summary>How much of a good the store holds.</summary>
        /// <param name="item">The good.</param>
        /// <returns>The quantity, 0 when it holds none.</returns>
        public long GetStock(ItemId item) => _store.Get(item);

        /// <summary>How much of a good the project still needs.</summary>
        /// <param name="item">The good.</param>
        /// <returns>The quantity, 0 when it needs none.</returns>
        public long GetNeed(ItemId item) => _needs.Get(item);

        /// <summary>Starts a new building: level 1, no workers, constructing from <paramref name="startedAt"/> to <paramref name="endsAt"/>.</summary>
        internal static Building StartConstruction(int id, BuildingTypeId typeId, int x, int y, long startedAt, long endsAt) =>
            new Building(id, typeId, x, y, 1, 0, BuildingPhase.Constructing, startedAt, endsAt, 0, 0, 0, 0);

        /// <summary>
        /// Starts a construction site: level 1, no workers, constructing without a timer, waiting for <paramref name="needs"/> (at least one good
        /// above 0). <see cref="StartConstructionTimer"/> starts it when they are in.
        /// </summary>
        internal static Building StartConstructionSite(int id, BuildingTypeId typeId, int x, int y, IReadOnlyList<ItemQuantity> needs)
        {
            var building = new Building(id, typeId, x, y, 1, 0, BuildingPhase.Constructing, 0, null, 0, 0, 0, 0, null, ToPairs(needs));
            if (!building.IsConstructionSite)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {id}: a construction site needs at least one good."));
            }

            return building;
        }

        /// <summary>Orders a crew construction with its full work budget and material needs, without starting a timer.</summary>
        internal static Building OrderCrewConstruction(int id, BuildingTypeId typeId, int x, int y, long time, long work,
            IReadOnlyList<ItemQuantity> needs) =>
            new Building(id, typeId, x, y, 1, 0, BuildingPhase.Constructing, time, null, 0, 0, 0, 0,
                needs: ToPairs(needs), constructionWorkRemaining: work);

        /// <summary>Credits the active crew segment before assigning its replacement at the settled clock.</summary>
        internal void AssignConstructionWorkers(ConstructionCrewDefinition rules, int workers, long time) =>
            ChangeConstructionSegment(rules, workers, time, ConstructionUnderShortage);

        /// <summary>Credits work at the previous rate and reschedules an active project if city coverage changed.</summary>
        internal void ChangeConstructionSupply(ConstructionCrewDefinition rules, long time, bool underShortage) =>
            ChangeConstructionSegment(rules, ConstructionWorkers, time, underShortage);

        /// <summary>Changes the crew or its rate after earning work through the current settlement second.</summary>
        private void ChangeConstructionSegment(ConstructionCrewDefinition rules, int workers, long time, bool underShortage)
        {
            bool started = Phase == BuildingPhase.Constructing || Phase == BuildingPhase.Upgrading;
            if (started && PhaseEndsAt.HasValue)
            {
                // A settled project with an end is still before its last second, so the exact product fits in its remaining work.
                long rate = rules.WorkUnitsPerSecond(ConstructionWorkers, ConstructionUnderShortage);
                ConstructionWorkRemaining = checked(ConstructionWorkRemaining - (time - ConstructionSegmentStartedAt) * rate);
            }

            ConstructionWorkers = workers;
            if (started)
            {
                ScheduleConstruction(rules, time, underShortage);
            }
        }

        /// <summary>Projects the crew's finish after the final good arrives, the crew is reassigned or supply coverage changes.</summary>
        internal void ScheduleConstruction(ConstructionCrewDefinition rules, long time, bool underShortage = false)
        {
            bool working = ConstructionWorkers > 0 && _needs.Count == 0;
            ConstructionSegmentStartedAt = working ? time : 0;
            ConstructionUnderShortage = working && underShortage;
            PhaseEndsAt = working
                ? checked(time + IntegerMath.CeilDiv(ConstructionWorkRemaining, rules.WorkUnitsPerSecond(ConstructionWorkers, ConstructionUnderShortage)))
                : (long?)null;
        }

        /// <summary>Places a construction in the builder queue as order <paramref name="order"/> (CR-0013): level 1, no workers, no timer.</summary>
        internal static Building Queue(int id, BuildingTypeId typeId, int x, int y, int order) =>
            new Building(id, typeId, x, y, 1, 0, BuildingPhase.Queued, 0, null, 0, 0, 0, 0, queuedOrder: order);

        /// <summary>
        /// A queued construction leaves the queue and starts (CR-0013): with <paramref name="needs"/> (at least one good) as a construction site,
        /// otherwise with its build timer from <paramref name="startedAt"/> to <paramref name="endsAt"/>.
        /// </summary>
        internal void StartQueuedConstruction(IReadOnlyList<ItemQuantity> needs, long startedAt, long endsAt)
        {
            RequirePhase(BuildingPhase.Queued);
            QueuedOrder = 0;
            Phase = BuildingPhase.Constructing;
            AddAll(_needs, needs);
            if (_needs.Count == 0)
            {
                if (endsAt < startedAt)
                {
                    throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: a construction ends before it starts."));
                }

                PhaseStartedAt = startedAt;
                PhaseEndsAt = endsAt;
            }
        }

        /// <summary>Puts an upgrade of this idle or producing building into the builder queue as order <paramref name="order"/> (CR-0013).</summary>
        internal void QueueUpgrade(int order)
        {
            if ((Phase != BuildingPhase.Idle && Phase != BuildingPhase.Producing) || _needs.Count > 0 || QueuedOrder > 0 || order < 1)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: only an idle or producing building without a project queues an upgrade."));
            }

            QueuedOrder = order;
        }

        /// <summary>A queued upgrade leaves the queue (CR-0013); the caller then starts it or lets it wait for its goods.</summary>
        internal void LeaveUpgradeQueue()
        {
            if (!HasUpgradeQueued)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id} has no queued upgrade."));
            }

            QueuedOrder = 0;
        }

        /// <summary>A construction site's needs are in: the build timer runs from <paramref name="startedAt"/> to <paramref name="endsAt"/>.</summary>
        internal void StartConstructionTimer(long startedAt, long endsAt)
        {
            RequirePhase(BuildingPhase.Constructing);
            if (_needs.Count > 0 || PhaseEndsAt.HasValue || endsAt < startedAt)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: only a site whose goods are in starts its build timer."));
            }

            PhaseStartedAt = startedAt;
            PhaseEndsAt = endsAt;
        }

        /// <summary>Orders an upgrade awaiting goods or crew. A positive <paramref name="work"/> gives its full work budget in exact work units.</summary>
        internal void WaitForUpgrade(IReadOnlyList<ItemQuantity> needs, long work = 0)
        {
            if ((Phase != BuildingPhase.Idle && Phase != BuildingPhase.Producing) || HasUpgradeWaiting || QueuedOrder > 0)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: only an idle or producing building without a project waits for an upgrade."));
            }

            AddAll(_needs, needs);
            if (_needs.Count == 0 && work <= 0)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: a waiting upgrade needs goods or crew work."));
            }

            ConstructionWorkRemaining = work;
        }

        /// <summary>
        /// Hands up to <paramref name="quantity"/> of a good to the project: at most what it still needs. Returns what it took; the caller keeps
        /// the rest (<c>04</c> section 16, deliveries).
        /// </summary>
        internal long FillNeed(ItemId item, long quantity)
        {
            long taken = Math.Min(Math.Max(quantity, 0), _needs.Get(item));
            _needs.Set(item, checked(_needs.Get(item) - taken));
            return taken;
        }

        /// <summary>Puts goods into the store. The caller checks the room; a refund and a returned load may go above the limit (<c>04</c> section 16).</summary>
        internal void AddToStore(ItemId item, long quantity) => _store.Set(item, checked(_store.Get(item) + quantity));

        /// <summary>Puts every amount of a list into the store (a refund, an output), as <see cref="AddToStore(ItemId, long)"/>.</summary>
        internal void AddToStore(IReadOnlyList<ItemQuantity> amounts)
        {
            for (int index = 0; index < amounts.Count; index++)
            {
                AddToStore(amounts[index].Item, amounts[index].Quantity);
            }
        }

        /// <summary>Takes goods out of the store. The caller checks the stock; taking more than there is throws (the engine's own bug).</summary>
        internal void TakeFromStore(ItemId item, long quantity)
        {
            long left = checked(_store.Get(item) - quantity);
            if (left < 0)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: took {quantity} {item} with only {_store.Get(item)} in its store."));
            }

            _store.Set(item, left);
        }

        /// <summary>Takes every amount of a list out of the store (a cycle's inputs), as <see cref="TakeFromStore(ItemId, long)"/>.</summary>
        internal void TakeFromStore(IReadOnlyList<ItemQuantity> amounts)
        {
            for (int index = 0; index < amounts.Count; index++)
            {
                TakeFromStore(amounts[index].Item, amounts[index].Quantity);
            }
        }

        /// <summary>
        /// Starts the upgrade to the next level. A running cycle ends without output: the caller refunds its inputs. The workers stay assigned.
        /// </summary>
        internal void StartUpgrade(long startedAt, long? endsAt)
        {
            if (_needs.Count > 0 || QueuedOrder > 0)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: an upgrade starts only when its goods are in and it has left the queue."));
            }

            int targetLevel = checked(Level + 1);
            ClearPhaseFields();
            Phase = BuildingPhase.Upgrading;
            PhaseStartedAt = startedAt;
            PhaseEndsAt = endsAt;
            TargetLevel = targetLevel;
        }

        /// <summary>Sets the worker count at the settled clock while keeping all work earned at the previous rate.</summary>
        internal void AssignWorkers(int workers, long now) => ChangeCycleSegment(workers, CycleSpeedPermille, now);

        /// <summary>Applies the city's supply speed to the current cycle without releasing its goods or workers.</summary>
        internal void ChangeCycleSpeed(int speedPermille, long now) => ChangeCycleSegment(AssignedWorkers, speedPermille, now);

        /// <summary>Earns work up to the change, then projects the finish with the new staffing and speed.</summary>
        private void ChangeCycleSegment(int workers, int speedPermille, long now)
        {
            if (Phase == BuildingPhase.Producing)
            {
                if (now < SegmentStartedAt)
                {
                    throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: the clock is before the start of the labor segment."));
                }

                if (CycleSpeedPermille == IntegerMath.PermilleScale && LaborRemainingFraction == 0)
                {
                    LaborRemaining = PhaseEndsAt <= now ? 0 : checked(LaborRemaining - (now - SegmentStartedAt) * AssignedWorkers);
                }
                else
                {
                    LaborRemaining = Math.DivRem(CycleRemainingMilliAt(now), IntegerMath.PermilleScale, out long fraction);
                    LaborRemainingFraction = (int)fraction;
                }

                CycleSpeedPermille = speedPermille;
                SegmentStartedAt = now;
                PhaseEndsAt = workers == 0 || speedPermille == 0 ? (long?)null : checked(now + CycleSecondsRemaining(workers));
            }

            AssignedWorkers = workers;
        }

        /// <summary>Remaining production work in thousandths of a worker-second for a cycle using fractional work.</summary>
        internal long CycleRemainingMilliAt(long clock)
        {
            if (PhaseEndsAt <= clock)
            {
                return 0;
            }

            long remaining = checked(LaborRemaining * IntegerMath.PermilleScale + LaborRemainingFraction);
            long rate = (long)AssignedWorkers * CycleSpeedPermille;
            long elapsed = clock > SegmentStartedAt ? clock - SegmentStartedAt : 0;
            return checked(remaining - elapsed * rate);
        }

        /// <summary>Starts a cycle with its original labor cost and the current speed. The caller takes the inputs and checks the start rule.</summary>
        internal void StartCycle(long startedAt, long labor, int speedPermille)
        {
            RequirePhase(BuildingPhase.Idle);
            if (AssignedWorkers < 1 || labor < 1 || speedPermille < 1)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: a cycle needs workers, labor and a positive speed."));
            }

            Phase = BuildingPhase.Producing;
            PhaseStartedAt = startedAt;
            CycleLabor = labor;
            LaborRemaining = labor;
            CycleSpeedPermille = speedPermille;
            SegmentStartedAt = startedAt;
            PhaseEndsAt = checked(startedAt + CycleSecondsRemaining(AssignedWorkers));
        }

        /// <summary>Rounds production time up once from the remaining work and a positive rate.</summary>
        private long CycleSecondsRemaining(int workers) =>
            CycleSpeedPermille == IntegerMath.PermilleScale && LaborRemainingFraction == 0
                ? IntegerMath.CeilDiv(LaborRemaining, workers)
                : IntegerMath.CeilDiv(checked(LaborRemaining * IntegerMath.PermilleScale + LaborRemainingFraction),
                    (long)workers * CycleSpeedPermille);

        /// <summary>Pauses or resumes the building (<c>04</c> section 8, <c>SetPaused</c>). The caller checks that it is not constructing.</summary>
        internal void SetPaused(bool paused)
        {
            if (paused && !IsBuilt)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: a building under construction or queued is never paused."));
            }

            Paused = paused;
        }

        /// <summary>Changes the sale mode of a finished Trading Post without changing its cycle or stock.</summary>
        internal void SetStockpile(bool stockpile) => Stockpile = stockpile;

        /// <summary>Ends construction: the building is idle with <paramref name="workers"/> assigned (auto-staffing, <c>04</c> section 3).</summary>
        internal void CompleteConstruction(int workers)
        {
            RequirePhase(BuildingPhase.Constructing);
            if (workers < 0)
            {
                // Free workers below 0 break invariant 9: the city was restored with more workers assigned than its houses provide.
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id}: auto-staffing found {workers} free workers."));
            }

            ClearPhaseFields();
            Phase = BuildingPhase.Idle;
            AssignedWorkers = workers;
            ClearConstruction();
        }

        /// <summary>Finishes the upgrade and releases the crew. Workers in the building's regular jobs stay assigned.</summary>
        internal void CompleteUpgrade()
        {
            RequirePhase(BuildingPhase.Upgrading);
            int targetLevel = TargetLevel;
            ClearPhaseFields();
            Phase = BuildingPhase.Idle;
            Level = targetLevel;
            ClearConstruction();
        }

        /// <summary>Ends the running cycle: the building is idle. The caller moves the outputs from reserved to stock.</summary>
        internal void CompleteCycle()
        {
            RequirePhase(BuildingPhase.Producing);
            ClearPhaseFields();
            Phase = BuildingPhase.Idle;
        }

        /// <summary>Throws when the building is not in the phase a transition needs: the engine's own bug, never a player's mistake.</summary>
        private void RequirePhase(BuildingPhase phase)
        {
            if (Phase != phase)
            {
                throw new InvalidOperationException(FormattableString.Invariant($"Building {Id} is {Phase}, not {phase}."));
            }
        }

        /// <summary>Sets every field a phase uses back to 0 or null, the canonical form of an idle building (decision 030).</summary>
        private void ClearPhaseFields()
        {
            PhaseStartedAt = 0;
            PhaseEndsAt = null;
            TargetLevel = 0;
            CycleLabor = 0;
            LaborRemaining = 0;
            LaborRemainingFraction = 0;
            CycleSpeedPermille = IntegerMath.PermilleScale;
            SegmentStartedAt = 0;
        }

        /// <summary>Releases the crew and clears its work when the project finishes.</summary>
        private void ClearConstruction()
        {
            ConstructionWorkers = 0;
            ConstructionWorkRemaining = 0;
            ConstructionSegmentStartedAt = 0;
            ConstructionUnderShortage = false;
        }

        /// <summary>Checks that a crew construction's timer exists exactly when materials and residents are available.</summary>
        private bool HasValidConstructionTimer()
        {
            return ConstructionWorkers > 0 && _needs.Count == 0
                ? ConstructionSegmentStartedAt >= PhaseStartedAt && PhaseEndsAt > ConstructionSegmentStartedAt
                : ConstructionSegmentStartedAt == 0 && PhaseEndsAt is null;
        }

        /// <summary>
        /// Why the fields can't form a building, as the end of the restoring constructor's error message, or null when they can: each phase
        /// uses exactly its own fields, and the others are 0 or null.
        /// </summary>
        private string? FindProblem()
        {
            if (Id < 1 || X < 0 || Y < 0 || Level < 1 || AssignedWorkers < 0 || PhaseStartedAt < 0 || QueuedOrder < 0)
            {
                return "the id and level must be at least 1, and the tile, workers, start and queued order must not be negative.";
            }

            if (ConstructionWorkRemaining < 0 || ConstructionWorkers < 0 || ConstructionSegmentStartedAt < 0
                || (ConstructionWorkRemaining == 0 && (ConstructionWorkers != 0 || ConstructionSegmentStartedAt != 0))
                || (ConstructionUnderShortage && (!PhaseEndsAt.HasValue || ConstructionWorkers == 0))
                || (ConstructionWorkRemaining > 0 && Phase != BuildingPhase.Constructing && Phase != BuildingPhase.Upgrading && !HasUpgradeWaiting))
            {
                return "construction crew fields must describe a construction or upgrade project.";
            }

            if (HasUpgradeWaiting && ConstructionWorkRemaining > 0
                && (ConstructionSegmentStartedAt != 0 || (_needs.Count == 0 && ConstructionWorkers > 0)))
            {
                return "a waiting crew upgrade has no active work segment and still needs goods or crew.";
            }

            if (QueuedOrder > 0 && Phase != BuildingPhase.Queued && !(HasUpgradeQueued && !HasUpgradeWaiting))
            {
                return "only a queued construction, or an idle or producing building without needs (a queued upgrade), has a queued order.";
            }

            if (Stockpile && !IsBuilt)
            {
                return "only a finished Trading Post can stockpile.";
            }

            switch (Phase)
            {
                case BuildingPhase.Constructing:
                    bool timerOrSite = ConstructionWorkRemaining > 0
                        ? HasValidConstructionTimer()
                        : (_needs.Count == 0 ? PhaseEndsAt >= PhaseStartedAt : PhaseStartedAt == 0 && PhaseEndsAt == null);
                    return timerOrSite && AssignedWorkers == 0 && TargetLevel == 0 && HasNoCycle() && !Paused
                        ? null
                        : "a constructing building has no workers, no target level or cycle, is not paused, and either an end not before its "
                          + "start, or (a construction site) needs and no start or end.";
                case BuildingPhase.Upgrading:
                    bool upgradeTimer = ConstructionWorkRemaining > 0 ? HasValidConstructionTimer() : PhaseEndsAt >= PhaseStartedAt;
                    return upgradeTimer && TargetLevel == (long)Level + 1 && HasNoCycle() && _needs.Count == 0
                        ? null
                        : "an upgrading building has a valid timer, the target level one above its level, no cycle and no needs.";
                case BuildingPhase.Idle:
                    return PhaseStartedAt == 0 && PhaseEndsAt == null && TargetLevel == 0 && HasNoCycle()
                        ? null
                        : "an idle building has no start, end, target level or cycle.";
                case BuildingPhase.Queued:
                    return QueuedOrder >= 1 && Level == 1 && AssignedWorkers == 0 && PhaseStartedAt == 0 && PhaseEndsAt == null && TargetLevel == 0
                        && HasNoCycle() && _needs.Count == 0 && _store.Count == 0 && !Paused
                        ? null
                        : "a queued construction has a queued order, level 1, no workers, timer, target level, cycle, needs or store, and is not paused.";
                case BuildingPhase.Producing:
                    return TargetLevel == 0 && CycleLabor >= 1 && LaborRemaining >= 0 && LaborRemaining <= CycleLabor
                        && CycleSpeedPermille >= 0 && CycleSpeedPermille <= IntegerMath.PermilleScale
                        && LaborRemainingFraction >= 0 && LaborRemainingFraction < IntegerMath.PermilleScale
                        && (LaborRemaining < CycleLabor || LaborRemainingFraction == 0)
                        && ((CycleSpeedPermille == IntegerMath.PermilleScale && LaborRemainingFraction == 0)
                            || CycleLabor <= long.MaxValue / IntegerMath.PermilleScale)
                        && SegmentStartedAt >= PhaseStartedAt && (PhaseEndsAt is null) == (AssignedWorkers == 0 || CycleSpeedPermille == 0)
                        && EndsWhenTheLaborIsDone()
                        ? null
                        : "a producing building has labor of at least 1, the remaining labor within it, a segment not before the cycle's start, "
                          + "an end exactly when it has a positive work rate, the end its labor and rate give, and no target level.";
                default:
                    return "the phase is not one of the defined phases.";
            }
        }

        /// <summary>
        /// Fills one of the building's quantity lists from the restoring constructor's values: each good at most once and none below 0 (0 is
        /// left out). Returns why the values can't be used, or null.
        /// </summary>
        private static string? Fill(ItemTotals totals, IEnumerable<KeyValuePair<ItemId, long>>? values, string name)
        {
            if (values is null)
            {
                return null;
            }

            var seen = new HashSet<ItemId>();
            foreach (KeyValuePair<ItemId, long> value in values)
            {
                if (value.Value < 0 || !seen.Add(value.Key))
                {
                    return FormattableString.Invariant($"its {name} lists {value.Key} twice or below 0.");
                }

                totals.Set(value.Key, value.Value);
            }

            return null;
        }

        /// <summary>Adds every amount of a list to a quantity list, <c>checked</c>.</summary>
        private static void AddAll(ItemTotals totals, IReadOnlyList<ItemQuantity> amounts)
        {
            for (int index = 0; index < amounts.Count; index++)
            {
                totals.Set(amounts[index].Item, checked(totals.Get(amounts[index].Item) + amounts[index].Quantity));
            }
        }

        /// <summary>A list of amounts as pairs, for the restoring constructor.</summary>
        private static List<KeyValuePair<ItemId, long>> ToPairs(IReadOnlyList<ItemQuantity> amounts)
        {
            var pairs = new List<KeyValuePair<ItemId, long>>(amounts.Count);
            for (int index = 0; index < amounts.Count; index++)
            {
                pairs.Add(new KeyValuePair<ItemId, long>(amounts[index].Item, amounts[index].Quantity));
            }

            return pairs;
        }

        /// <summary>Whether no cycle field is set: required in every phase except producing.</summary>
        private bool HasNoCycle() => CycleLabor == 0 && LaborRemaining == 0 && LaborRemainingFraction == 0
            && CycleSpeedPermille == IntegerMath.PermilleScale && SegmentStartedAt == 0;

        /// <summary>Whether the restored end matches the work and rate, comparing the duration without overflowing the clock.</summary>
        private bool EndsWhenTheLaborIsDone() =>
            PhaseEndsAt is null
            || (PhaseEndsAt >= SegmentStartedAt && PhaseEndsAt.Value - SegmentStartedAt == CycleSecondsRemaining(AssignedWorkers));
    }
}
