#nullable enable

using System.Collections.Generic;
using Newtonsoft.Json;

namespace CityBuilder.Client.Net
{
    /// <summary>One building of the city (<c>05</c> Snapshot, <c>04</c> sections 3 to 6). All times are city-clock seconds.</summary>
    [JsonObject(ItemRequired = Required.Always)]
    public sealed class SnapshotBuildingDto
    {
        /// <summary>
        /// Creates the DTO as Newtonsoft reads it: every member but <c>queuePlace</c>, which it then sets through <see cref="QueuePlace"/>'s setter
        /// when the answer has it, so an answer with <c>"queuePlace":null</c> (M1-02 on) and one without the member (M0) both write back as read.
        /// </summary>
        [JsonConstructor]
        private SnapshotBuildingDto(int id, string typeId, int x, int y, int level, int assignedWorkers, int maxWorkers, BuildingPhaseDto phase, long phaseStartedAt, long? phaseEndsAt, long cycleLabor, long laborRemaining, long segmentStartedAt, string? stallReason, Dictionary<string, long> store, Dictionary<string, long> storeLimits, Dictionary<string, long> needs, string? project, bool paused)
            : this(id, typeId, x, y, level, assignedWorkers, maxWorkers, phase, phaseStartedAt, phaseEndsAt, cycleLabor, laborRemaining, segmentStartedAt, stallReason, store, storeLimits, needs, project, paused, null)
        {
        }

        /// <summary>Creates the DTO with every value; a queue place is written back, none is left out.</summary>
        public SnapshotBuildingDto(int id, string typeId, int x, int y, int level, int assignedWorkers, int maxWorkers, BuildingPhaseDto phase, long phaseStartedAt, long? phaseEndsAt, long cycleLabor, long laborRemaining, long segmentStartedAt, string? stallReason, Dictionary<string, long> store, Dictionary<string, long> storeLimits, Dictionary<string, long> needs, string? project, bool paused = false, int? queuePlace = null)
        {
            Id = id;
            TypeId = typeId;
            X = x;
            Y = y;
            Level = level;
            AssignedWorkers = assignedWorkers;
            MaxWorkers = maxWorkers;
            Phase = phase;
            PhaseStartedAt = phaseStartedAt;
            PhaseEndsAt = phaseEndsAt;
            CycleLabor = cycleLabor;
            LaborRemaining = laborRemaining;
            SegmentStartedAt = segmentStartedAt;
            StallReason = stallReason;
            Store = store;
            StoreLimits = storeLimits;
            Needs = needs;
            Project = project;
            Paused = paused;
            _queuePlace = queuePlace;
            _hasQueuePlace = queuePlace != null;
        }

        /// <summary>The building's id, counted from 1 in this city.</summary>
        public int Id { get; }

        /// <summary>The content id of its type.</summary>
        public string TypeId { get; }

        /// <summary>Tile column.</summary>
        public int X { get; }

        /// <summary>Tile row.</summary>
        public int Y { get; }

        /// <summary>Current level, from 1.</summary>
        public int Level { get; }

        /// <summary>
        /// The highest level the building may reach now (M1-02: its type's base max level plus completed <c>maxLevelBonus</c> research);
        /// <c>null</c> in an answer without it (M0), and then left out. The client works it out from the content itself and does not read it.
        /// </summary>
        [JsonProperty(Required = Required.Default, NullValueHandling = NullValueHandling.Ignore)]
        public int? MaxLevel { get; private set; }

        /// <summary>Workers assigned now.</summary>
        public int AssignedWorkers { get; }

        /// <summary>Most workers its current level takes, also while it is being built or upgraded (0 for houses).</summary>
        public int MaxWorkers { get; }

        /// <summary>What the building is doing.</summary>
        public BuildingPhaseDto Phase { get; }

        /// <summary>When the phase began; 0 when the phase has no timer.</summary>
        public long PhaseStartedAt { get; }

        /// <summary>When the phase ends, or <c>null</c> when idle, for a frozen production cycle and for a construction site.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public long? PhaseEndsAt { get; }

        /// <summary>Worker-seconds one production cycle needs; 0 when none is running.</summary>
        public long CycleLabor { get; }

        /// <summary>Worker-seconds of the running cycle still to do when the current segment began.</summary>
        public long LaborRemaining { get; }

        /// <summary>When the current constant-workers segment of the cycle began (<c>04</c> section 3).</summary>
        public long SegmentStartedAt { get; }

        /// <summary>Why the cycle is not running: <c>NoRecipe</c>, <c>NoWorkers</c>, <c>Paused</c>, <c>MissingInput:&lt;item&gt;</c> or <c>StorageFull:&lt;item&gt;</c>; <c>null</c> when it is not stalled.</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? StallReason { get; }

        /// <summary>Item id to the quantity in its store; only goods it holds (CR-0008).</summary>
        public Dictionary<string, long> Store { get; }

        /// <summary>Item id to the effective limit of every good its level's store holds; empty without a store (CR-0008).</summary>
        public Dictionary<string, long> StoreLimits { get; }

        /// <summary>Item id to what its waiting project still needs; empty without one (CR-0008).</summary>
        public Dictionary<string, long> Needs { get; }

        /// <summary>The project waiting for goods: <c>Construction</c>, <c>Upgrade</c> or <c>null</c> (CR-0008).</summary>
        [JsonProperty(Required = Required.AllowNull)]
        public string? Project { get; }

        /// <summary>Whether the player paused the building (CR-0008 amendment 2, D23); false for every building that can't be paused.</summary>
        public bool Paused { get; }

        /// <summary>The saved sale mode. Older snapshots omit this field and use Sell immediately.</summary>
        [JsonProperty(Required = Required.DisallowNull, NullValueHandling = NullValueHandling.Ignore)]
        public bool? Stockpile { get; private set; }

        /// <summary>
        /// The place of its queued order in the builder queue, 1 starting next (CR-0013); null without one. Written back only when the answer
        /// had the member (null or not) or a constructor gave a place (M1-04 decision 30).
        /// </summary>
        [JsonProperty(Required = Required.Default)]
        public int? QueuePlace
        {
            get => _queuePlace;
            private set
            {
                _queuePlace = value;
                _hasQueuePlace = true;
            }
        }

        /// <summary>The queue place read from the answer or given to the constructor.</summary>
        private int? _queuePlace;

        /// <summary>Whether the answer had the <c>queuePlace</c> member, or the constructor gave a place.</summary>
        private bool _hasQueuePlace;

        /// <summary>Newtonsoft writes <see cref="QueuePlace"/> only when the answer had it or it has a value.</summary>
        /// <returns>Whether to write the member.</returns>
        public bool ShouldSerializeQueuePlace() => _hasQueuePlace;
    }
}
