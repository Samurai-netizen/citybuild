#nullable enable

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// Why the engine rejected a mutation: the business-rule codes of <c>core-instructions/05-api-contract.md</c> that the engine decides. Each
    /// value's doc names its API code; the server's error catalogue maps the value to that code and its HTTP status. Codes the engine never
    /// decides (authentication, idempotency, rate limits, concurrency) are not here.
    /// </summary>
    public enum MutationErrorCode
    {
        /// <summary>
        /// <c>INVALID_ARGUMENT</c>: workers assigned to a building that takes none (a house, a warehouse, the science building); a trip whose
        /// source is its target, that carries the currency, or whose amount names a preset the content doesn't have.
        /// </summary>
        InvalidArgument,

        /// <summary><c>UNKNOWN_BUILDING_TYPE</c>: the building type is not in the content.</summary>
        UnknownBuildingType,

        /// <summary>
        /// <c>BUILDING_LOCKED</c>: the building type belongs to a later era than the city's, or it is not available at the start and the research
        /// that unlocks it is not completed.
        /// </summary>
        BuildingLocked,

        /// <summary><c>OUT_OF_BOUNDS</c>: the tile is outside the grid.</summary>
        OutOfBounds,

        /// <summary><c>TILE_OCCUPIED</c>: a building already stands on the tile.</summary>
        TileOccupied,

        /// <summary><c>INSUFFICIENT_RESOURCE</c>: the city can't pay the cost.</summary>
        InsufficientResource,

        /// <summary><c>INSUFFICIENT_WORKERS</c>: the city has too few free workers for the requested count.</summary>
        InsufficientWorkers,

        /// <summary><c>WORKER_LIMIT</c>: the requested count is negative or above the max workers of the building's level.</summary>
        WorkerLimit,

        /// <summary><c>NO_FREE_BUILDER</c>: every builder slot is busy with a construction or an upgrade.</summary>
        NoFreeBuilder,

        /// <summary><c>BUILDING_NOT_FOUND</c>: the city has no building with the id.</summary>
        BuildingNotFound,

        /// <summary><c>BUILDING_BUSY</c>: an upgrade of a building that is constructing or upgrading, or workers for one that is constructing.</summary>
        BuildingBusy,

        /// <summary><c>MAX_LEVEL</c>: the building is already at its type's max level.</summary>
        MaxLevel,

        /// <summary><c>UNKNOWN_RESEARCH</c>: the research node is not in the content.</summary>
        UnknownResearch,

        /// <summary><c>RESEARCH_LOCKED</c>: a prerequisite is not completed, or the node belongs to another era than the city's.</summary>
        ResearchLocked,

        /// <summary><c>RESEARCH_IN_PROGRESS</c>: the requested research slot or the prepared slot is occupied, or cancelling an active project requires confirming its dependent project.</summary>
        ResearchInProgress,

        /// <summary><c>RESEARCH_COMPLETED</c>: the node is already researched.</summary>
        ResearchCompleted,

        /// <summary><c>ROAD_NOT_FOUND</c>: a tile of a road command has no road to upgrade or remove (CR-0008).</summary>
        RoadNotFound,

        /// <summary><c>BUILDING_LIMIT</c>: the city already has the most buildings of the type its <c>maxPerCity</c> allows (CR-0008: the science building).</summary>
        BuildingLimit,

        /// <summary><c>NO_SCIENCE_BUILDING</c>: research needs a completed science building, and the city has none (CR-0008 D11).</summary>
        NoScienceBuilding,

        /// <summary><c>UNKNOWN_ITEM</c>: the item of a trip or a route is not in the content (CR-0008).</summary>
        UnknownItem,

        /// <summary><c>AMOUNT_MODE_LOCKED</c>: a percentage or an exact amount before the research that unlocks its mode (<c>04</c> section 19).</summary>
        AmountModeLocked,

        /// <summary><c>ITEM_NOT_ACCEPTED</c>: the trip's target neither needs the item for a project nor has it in its store (<c>04</c> section 8).</summary>
        ItemNotAccepted,

        /// <summary><c>NOTHING_TO_CARRY</c>: the trip's amount gives nothing, because the source's store has none of the item (<c>04</c> section 18).</summary>
        NothingToCarry,

        /// <summary>
        /// <c>INVALID_ROUTE</c>: a route's slot above the station level's couriers, one stop or more than the content's most, a stop with more
        /// than the most actions, or two consecutive stops (the last and the first included) at one building (<c>04</c> section 8).
        /// </summary>
        InvalidRoute,

        /// <summary>
        /// <c>NO_FREE_COURIER</c>: the city has a built courier station, but every courier has a route, so none can take a delivery
        /// (<c>04</c> section 18, CR-0008 D14).
        /// </summary>
        NoFreeCourier,

        /// <summary><c>DELIVERY_QUEUE_FULL</c>: the delivery's lines don't fit in the chosen courier's queue (<c>maxDeliveryLines</c>, CR-0008 D17).</summary>
        DeliveryQueueFull,

        /// <summary><c>ROUTES_LOCKED</c>: a route before the city has built the content's route building (the Scriptorium, CR-0008 D15).</summary>
        RoutesLocked,

        /// <summary><c>COURIER_BUSY</c>: a route for a courier that still has delivery lines; a courier has one or the other (CR-0008 D19).</summary>
        CourierBusy,

        /// <summary><c>DELIVERY_NOT_FOUND</c>: the delivery line to cancel is not one of that courier's lines (<c>04</c> section 8).</summary>
        DeliveryNotFound,

        /// <summary>The terrain does not permit the requested construction.</summary>
        TerrainBlocked,

        /// <summary>The tile is on land still under mist: no research has opened its area yet (M1-03).</summary>
        LandClosed,

        /// <summary>The building type needs forest beside its tile, in one of the four directions, and there is none (M1-03).</summary>
        NeedsForest,

        /// <summary>The building type needs rock beside its tile, in one of the four directions, and there is none (M1-03).</summary>
        NeedsRock,

        /// <summary>The building type stands only on fertile soil (M1-03).</summary>
        NeedsFertileSoil,

        /// <summary>A road on water is a bridge, and no completed research unlocks the bridge yet (M1-03).</summary>
        BridgeLocked,

        /// <summary>No walk joins the buildings: water without a bridge or land under mist lies between them (M1-03).</summary>
        NoPath,

        /// <summary><c>UNKNOWN_GOAL</c>: the content's Chronicle has no goal with that id (M1-04).</summary>
        UnknownGoal,

        /// <summary><c>GOAL_NOT_COMPLETED</c>: the goal is not completed yet, in the open chapter or in one not opened yet (M1-04).</summary>
        GoalNotCompleted,

        /// <summary><c>GOAL_ALREADY_CLAIMED</c>: the goal's reward was claimed before; a reward is paid once (M1-04).</summary>
        GoalAlreadyClaimed,

        /// <summary>
        /// <c>ORDER_NOT_FOUND</c>: the slot doesn't hold an order with that number (empty, outside the board, refilled since, or no board),
        /// or the caravan in town isn't the one with that number (M1-05).
        /// </summary>
        OrderNotFound,

        /// <summary><c>ORDER_GOODS_SHORT</c>: the Trading Post's store holds less of a good than the order asks (M1-05).</summary>
        OrderGoodsShort,

        /// <summary><c>ORDER_BUILDING_PAUSED</c>: the Trading Post is paused; a paused one trades nothing (M1-05).</summary>
        OrderBuildingPaused,

        /// <summary>
        /// <c>ORDER_BUILDING_MISSING</c>: the city has no finished order building with that id (unknown, another type, under construction or
        /// waiting in the builder queue; M1-05).
        /// </summary>
        OrderBuildingMissing,

        /// <summary><c>NOT_DEMOLISHABLE</c>: the building's type can never be demolished, such as the Town Hall (M1-06, G41).</summary>
        NotDemolishable,

        /// <summary>
        /// <c>GOODS_INSIDE</c>: demolishing would lose goods (its store, a running cycle's inputs, loads taken from it) and the loss was not
        /// confirmed (M1-06).
        /// </summary>
        GoodsInside,

        /// <summary><c>UNKNOWN_DECORATION</c>: the content has no decoration with that id (M1-06).</summary>
        UnknownDecoration,

        /// <summary><c>DECORATION_NOT_OWNED</c>: the city owns none of that decoration that is not already placed (M1-06).</summary>
        DecorationNotOwned,

        /// <summary><c>DECORATION_NOT_FOUND</c>: no decoration stands on that tile (M1-06).</summary>
        DecorationNotFound,

        /// <summary><c>RESEARCH_NOT_RUNNING</c>: the requested research cancellation no longer matches the funded projects (M1-06).</summary>
        ResearchNotRunning,

        /// <summary>The city has no completed, chartered founding hall to transform.</summary>
        TownHallTransformationUnavailable,

        /// <summary>The city already chose the permanent form of its founding hall.</summary>
        TownHallAlreadyTransformed,
    }
}
