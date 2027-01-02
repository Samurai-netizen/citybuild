#nullable enable

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>The global rules as read, before any check (see <see cref="GameRules"/> for their meaning).</summary>
    public sealed class GameRulesData
    {
        /// <summary>Required. The grid's width in tiles.</summary>
        public int? GridWidth { get; set; }

        /// <summary>Required. The grid's height in tiles.</summary>
        public int? GridHeight { get; set; }

        /// <summary>Required. How many constructions and upgrades may run at once.</summary>
        public int? BuilderSlots { get; set; }

        /// <summary>Optional, 0 when left out. How many constructions and upgrades may wait for a free builder (CR-0013).</summary>
        public int? BuilderQueueLength { get; set; }

        /// <summary>Required. How many research nodes may run at once; exactly 1 in M0.</summary>
        public int? ResearchSlots { get; set; }

        /// <summary>Optional. Whether one funded project can be prepared while another occupies the research slot.</summary>
        public bool? AllowPreparedResearch { get; set; }

        /// <summary>Required. The shortest cycle that content may allow, in seconds.</summary>
        public long? MinCycleSeconds { get; set; }

        /// <summary>Required. The largest total labor reduction of one building type, in permille.</summary>
        public int? MaxLaborReductionPermille { get; set; }

        /// <summary>Required. How long a walker takes to cross one tile of open ground, in milliseconds.</summary>
        public long? GroundTileMillis { get; set; }

        /// <summary>Required. How fast a walker crosses another building's tile, in permille of the ground speed.</summary>
        public int? CrossingSpeedPermille { get; set; }

        /// <summary>Whether completed building tiles use the speed of a level-one road.</summary>
        public bool? BuildingTilesUseRoadSpeed { get; set; }

        /// <summary>Required. The shortest walk that content may allow, in seconds.</summary>
        public long? MinWalkSeconds { get; set; }

        /// <summary>Required. The largest total walk bonus of every research together, in permille.</summary>
        public int? MaxWalkBonusPermille { get; set; }

        /// <summary>Required. The most goods one manual trip carries, all goods together (<c>04</c> section 18).</summary>
        public long? TripCarryLimit { get; set; }

        /// <summary>Required. The most stops a courier's route may have, 2 to 16 (<c>04</c> section 19).</summary>
        public int? MaxRouteStops { get; set; }

        /// <summary>Required. The most actions one stop of a route may have, 1 to 8 (<c>04</c> section 19).</summary>
        public int? MaxStopActions { get; set; }

        /// <summary>Required. The most delivery lines one courier may have queued, 1 to 100 (<c>04</c> section 18).</summary>
        public int? MaxDeliveryLines { get; set; }

        /// <summary>Optional. The building type that must be built before a courier may get a route (<c>04</c> section 19); absent: none.</summary>
        public string? RouteBuilding { get; set; }

        /// <summary>Optional. The share of the coins paid for a building that demolishing it gives back, 0 to 1000 permille (M1-06); absent: none.</summary>
        public int? DemolishRefundPermille { get; set; }

        /// <summary>Optional. The share of a research's coins that cancelling it gives back, 0 to 1000 permille (M1-06); absent: none.</summary>
        public int? CancelResearchRefundPermille { get; set; }

        /// <summary>The optional crew size that matches the listed research duration.</summary>
        public int? ResearchBaselineWorkers { get; set; }
    }
}
