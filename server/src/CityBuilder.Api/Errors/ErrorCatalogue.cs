using CityBuilder.Simulation.Rules;

namespace CityBuilder.Api.Errors;

/// <summary>
/// The error catalogue: every code of the table in <c>core-instructions/05-api-contract.md</c> with its HTTP status and its texts, in one
/// place. Nothing else in the server writes a code, a status or a title; <see cref="ApiProblem"/> turns an <see cref="ApiError"/> into the
/// answer. A new code is one member here and in <see cref="All"/>, one row in the table test and one row in <c>05</c> (recipe "New error code" in
/// <c>core-instructions/19-change-recipes.md</c>). The engine's own codes are mapped by <see cref="Of"/>.
/// </summary>
public static class ErrorCatalogue
{
    /// <summary>Missing, malformed, expired or wrongly signed token; the answer never says which.</summary>
    public static readonly ApiError AuthenticationRequired = new(
        "AUTHENTICATION_REQUIRED", StatusCodes.Status401Unauthorized, "Authentication required",
        "Send a valid access token as 'Authorization: Bearer <accessToken>'; log in again if it has expired.");

    /// <summary>A request no city could make valid: broken JSON, a field the contract doesn't have, a body too large, a bad value.</summary>
    public static readonly ApiError InvalidArgument = new(
        "INVALID_ARGUMENT", StatusCodes.Status400BadRequest, "Invalid argument",
        "The request is malformed or holds a value that is never valid.");

    /// <summary>A building type id the content doesn't have.</summary>
    public static readonly ApiError UnknownBuildingType = new(
        "UNKNOWN_BUILDING_TYPE", StatusCodes.Status422UnprocessableEntity, "Unknown building type", "The building type is not in the content.");

    /// <summary>A building type of a later era than the city's, or not unlocked by research yet.</summary>
    public static readonly ApiError BuildingLocked = new(
        "BUILDING_LOCKED", StatusCodes.Status422UnprocessableEntity, "Building locked",
        "The building type belongs to a later era, or the research that unlocks it is not completed.");

    /// <summary>Coordinates past the grid's width or height.</summary>
    public static readonly ApiError OutOfBounds = new(
        "OUT_OF_BOUNDS", StatusCodes.Status422UnprocessableEntity, "Out of bounds", "The tile is outside the grid.");

    /// <summary>The tile already has a building.</summary>
    public static readonly ApiError TileOccupied = new(
        "TILE_OCCUPIED", StatusCodes.Status409Conflict, "Tile occupied", "A building already stands on the tile.");

    /// <summary>The cost is not affordable.</summary>
    public static readonly ApiError InsufficientResource = new(
        "INSUFFICIENT_RESOURCE", StatusCodes.Status422UnprocessableEntity, "Not enough resources", "The city can't pay the cost.");

    /// <summary>Not enough free workers for the requested assignment.</summary>
    public static readonly ApiError InsufficientWorkers = new(
        "INSUFFICIENT_WORKERS", StatusCodes.Status422UnprocessableEntity, "Not enough workers",
        "The city has too few free workers for the requested count.");

    /// <summary>The requested workers are above the building's max for its level.</summary>
    public static readonly ApiError WorkerLimit = new(
        "WORKER_LIMIT", StatusCodes.Status422UnprocessableEntity, "Worker limit",
        "The requested count is above the max workers of the building's level.");

    /// <summary>All builder slots are busy.</summary>
    public static readonly ApiError NoFreeBuilder = new(
        "NO_FREE_BUILDER", StatusCodes.Status409Conflict, "No free builder", "Every builder slot is busy.");

    /// <summary>The id is not in the caller's city (also for other players' ids).</summary>
    public static readonly ApiError BuildingNotFound = new(
        "BUILDING_NOT_FOUND", StatusCodes.Status404NotFound, "Building not found", "Your city has no building with this id.");

    /// <summary>The building is being built or upgraded.</summary>
    public static readonly ApiError BuildingBusy = new(
        "BUILDING_BUSY", StatusCodes.Status409Conflict, "Building busy", "The building is being built or upgraded.");

    /// <summary>The building is at its type's max level.</summary>
    public static readonly ApiError MaxLevel = new(
        "MAX_LEVEL", StatusCodes.Status422UnprocessableEntity, "Max level", "The building is already at its type's max level.");

    /// <summary>A research id the content doesn't have.</summary>
    public static readonly ApiError UnknownResearch = new(
        "UNKNOWN_RESEARCH", StatusCodes.Status422UnprocessableEntity, "Unknown research", "The research is not in the content.");

    /// <summary>A prerequisite is not completed, or the node belongs to another era.</summary>
    public static readonly ApiError ResearchLocked = new(
        "RESEARCH_LOCKED", StatusCodes.Status422UnprocessableEntity, "Research locked",
        "A prerequisite is not completed, or the research belongs to another era.");

    /// <summary>The research slot is busy.</summary>
    public static readonly ApiError ResearchInProgress = new(
        "RESEARCH_IN_PROGRESS", StatusCodes.Status409Conflict, "Research in progress", "The research slot is busy.");

    /// <summary>The research is already completed.</summary>
    public static readonly ApiError ResearchCompleted = new(
        "RESEARCH_COMPLETED", StatusCodes.Status409Conflict, "Research completed", "The research is already completed.");

    /// <summary>A tile of a road command has no road to upgrade or remove (CR-0008).</summary>
    public static readonly ApiError RoadNotFound = new(
        "ROAD_NOT_FOUND", StatusCodes.Status404NotFound, "Road not found", "A tile of the list has no road.");

    /// <summary>The city already has the most buildings of the type its <c>maxPerCity</c> allows (CR-0008: the science building).</summary>
    public static readonly ApiError BuildingLimit = new(
        "BUILDING_LIMIT", StatusCodes.Status422UnprocessableEntity, "Building limit", "Your city already has the most buildings of this type.");

    /// <summary>Research needs a completed science building, and the city has none (CR-0008).</summary>
    public static readonly ApiError NoScienceBuilding = new(
        "NO_SCIENCE_BUILDING", StatusCodes.Status422UnprocessableEntity, "No science building",
        "Research happens at the science building; build one and let it complete first.");

    /// <summary>An item id the content doesn't have (CR-0008).</summary>
    public static readonly ApiError UnknownItem = new(
        "UNKNOWN_ITEM", StatusCodes.Status422UnprocessableEntity, "Unknown item", "The item is not in the content.");

    /// <summary>A percentage or exact amount before the research that unlocks its mode (CR-0008).</summary>
    public static readonly ApiError AmountModeLocked = new(
        "AMOUNT_MODE_LOCKED", StatusCodes.Status422UnprocessableEntity, "Amount mode locked",
        "This kind of amount needs a research first; use a preset such as \"all\" or \"half\".");

    /// <summary>The trip's target neither needs the item for a project nor stores it (CR-0008).</summary>
    public static readonly ApiError ItemNotAccepted = new(
        "ITEM_NOT_ACCEPTED", StatusCodes.Status422UnprocessableEntity, "Item not accepted",
        "The target building neither needs this item for a project nor stores it.");

    /// <summary>The trip's amount gives nothing: the source holds none of the item (CR-0008).</summary>
    public static readonly ApiError NothingToCarry = new(
        "NOTHING_TO_CARRY", StatusCodes.Status422UnprocessableEntity, "Nothing to carry", "The source building has none of this item.");

    /// <summary>A route breaks the content's route rules: its slot, its number of stops or of actions, or two consecutive stops at one building (CR-0008).</summary>
    public static readonly ApiError InvalidRoute = new(
        "INVALID_ROUTE", StatusCodes.Status422UnprocessableEntity, "Invalid route",
        "The route's slot, stops or actions break the station's or the content's route rules.");

    /// <summary>The city has a built courier station, but every courier has a route, so none can take the delivery (CR-0008 D14).</summary>
    public static readonly ApiError NoFreeCourier = new(
        "NO_FREE_COURIER", StatusCodes.Status422UnprocessableEntity, "No free courier",
        "Every courier has a route; assign another worker to a courier station or cancel a route.");

    /// <summary>The delivery's lines don't fit in the chosen courier's queue (CR-0008 D17).</summary>
    public static readonly ApiError DeliveryQueueFull = new(
        "DELIVERY_QUEUE_FULL", StatusCodes.Status422UnprocessableEntity, "Delivery queue full",
        "The courier's delivery queue is full; wait for it to deliver or cancel some of its lines.");

    /// <summary>A route before the city has built the content's route building, the Scriptorium (CR-0008 D15).</summary>
    public static readonly ApiError RoutesLocked = new(
        "ROUTES_LOCKED", StatusCodes.Status422UnprocessableEntity, "Routes locked", "Build a Scriptorium first; until then couriers make one-time deliveries.");

    /// <summary>
    /// A route for a courier that still has delivery lines (CR-0008 D19), or fewer station workers while a removed courier carries goods
    /// their store has no room to take back (M0-C-3).
    /// </summary>
    public static readonly ApiError CourierBusy = new(
        "COURIER_BUSY", StatusCodes.Status422UnprocessableEntity, "Courier busy",
        "This courier is busy: it still has deliveries, or carries goods its store can't take back yet.");

    /// <summary>The delivery line to cancel is not one of that courier's lines (CR-0008 D18).</summary>
    public static readonly ApiError DeliveryNotFound = new(
        "DELIVERY_NOT_FOUND", StatusCodes.Status422UnprocessableEntity, "Delivery not found", "This courier has no such delivery line any more.");

    /// <summary>The terrain does not permit the requested construction.</summary>
    public static readonly ApiError TerrainBlocked = new(
        "TERRAIN_BLOCKED", StatusCodes.Status422UnprocessableEntity, "Terrain blocked", "Construction is blocked on this terrain.");

    /// <summary>The tile is on land no research has opened yet (M1-03).</summary>
    public static readonly ApiError LandClosed = new(
        "LAND_CLOSED", StatusCodes.Status422UnprocessableEntity, "Land not surveyed", "This land is still under mist. Research opens it.");

    /// <summary>The type needs forest beside its tile (M1-03).</summary>
    public static readonly ApiError NeedsForest = new(
        "NEEDS_FOREST", StatusCodes.Status422UnprocessableEntity, "Needs forest", "This building needs a forest tile next to it.");

    /// <summary>The type needs rock beside its tile (M1-03).</summary>
    public static readonly ApiError NeedsRock = new(
        "NEEDS_ROCK", StatusCodes.Status422UnprocessableEntity, "Needs rock", "This building needs a rock tile next to it.");

    /// <summary>The type stands only on fertile soil (M1-03).</summary>
    public static readonly ApiError NeedsFertileSoil = new(
        "NEEDS_FERTILE_SOIL", StatusCodes.Status422UnprocessableEntity, "Needs fertile soil", "This building stands only on fertile soil.");

    /// <summary>A road on water before the research that unlocks the bridge (M1-03).</summary>
    public static readonly ApiError BridgeLocked = new(
        "BRIDGE_LOCKED", StatusCodes.Status422UnprocessableEntity, "Bridge locked", "A road on water is a bridge, and bridges need research first.");

    /// <summary>No walk joins the buildings: water without a bridge or land under mist lies between them (M1-03).</summary>
    public static readonly ApiError NoPath = new(
        "NO_PATH", StatusCodes.Status422UnprocessableEntity, "No path", "No way joins these buildings: build a bridge or open the land between them.");

    /// <summary>A goal id the content's Chronicle doesn't have (M1-04).</summary>
    public static readonly ApiError UnknownGoal = new(
        "UNKNOWN_GOAL", StatusCodes.Status422UnprocessableEntity, "Unknown goal", "The goal is not in the content's Chronicle.");

    /// <summary>The goal is not completed yet, in the open chapter or one not opened yet (M1-04).</summary>
    public static readonly ApiError GoalNotCompleted = new(
        "GOAL_NOT_COMPLETED", StatusCodes.Status422UnprocessableEntity, "Goal not completed", "The goal is not completed yet.");

    /// <summary>The goal's reward was claimed before; a reward is paid once (M1-04).</summary>
    public static readonly ApiError GoalAlreadyClaimed = new(
        "GOAL_ALREADY_CLAIMED", StatusCodes.Status409Conflict, "Goal already claimed", "The goal's reward was claimed before.");

    /// <summary>
    /// The slot holds no order with that number, or the caravan in town isn't the one with that number: fulfilled, dismissed or replaced
    /// since, or never there (M1-05).
    /// </summary>
    public static readonly ApiError OrderNotFound = new(
        "ORDER_NOT_FOUND", StatusCodes.Status404NotFound, "Order not found", "No such order is on the board; it may have been replaced.");

    /// <summary>The Trading Post's store holds less of a good than the order asks (M1-05).</summary>
    public static readonly ApiError OrderGoodsShort = new(
        "ORDER_GOODS_SHORT", StatusCodes.Status422UnprocessableEntity, "Goods short", "The Trading Post doesn't hold every good the order asks.");

    /// <summary>The Trading Post is paused; a paused one trades nothing (M1-05).</summary>
    public static readonly ApiError OrderBuildingPaused = new(
        "ORDER_BUILDING_PAUSED", StatusCodes.Status409Conflict, "Trading Post paused", "The Trading Post is paused.");

    /// <summary>The city has no finished Trading Post with that id: unknown, another type, under construction or queued (M1-05).</summary>
    public static readonly ApiError OrderBuildingMissing = new(
        "ORDER_BUILDING_MISSING", StatusCodes.Status422UnprocessableEntity, "No Trading Post", "The building is not a finished Trading Post.");

    /// <summary>The building's type can never be demolished, such as the Town Hall (M1-06).</summary>
    public static readonly ApiError NotDemolishable = new(
        "NOT_DEMOLISHABLE", StatusCodes.Status422UnprocessableEntity, "Can't demolish", "This building can't be demolished.");

    /// <summary>Demolishing would lose goods and the request did not confirm the loss (M1-06).</summary>
    public static readonly ApiError GoodsInside = new(
        "GOODS_INSIDE", StatusCodes.Status409Conflict, "Goods inside",
        "The building still holds goods that demolishing would lose; confirm the loss to demolish anyway.");

    /// <summary>The content has no decoration with that id (M1-06).</summary>
    public static readonly ApiError UnknownDecoration = new(
        "UNKNOWN_DECORATION", StatusCodes.Status422UnprocessableEntity, "Unknown decoration", "There is no such decoration.");

    /// <summary>The city owns no unplaced decoration of that id (M1-06).</summary>
    public static readonly ApiError DecorationNotOwned = new(
        "DECORATION_NOT_OWNED", StatusCodes.Status422UnprocessableEntity, "Decoration not owned", "Every decoration of this kind you own is already placed.");

    /// <summary>No decoration stands on the tile named (M1-06).</summary>
    public static readonly ApiError DecorationNotFound = new(
        "DECORATION_NOT_FOUND", StatusCodes.Status404NotFound, "Decoration not found", "No decoration stands on this tile.");

    /// <summary>The research to cancel is not the one running (M1-06).</summary>
    public static readonly ApiError ResearchNotRunning = new(
        "RESEARCH_NOT_RUNNING", StatusCodes.Status409Conflict, "Research not running", "This research is not running.");

    /// <summary>The city has no completed, chartered founding hall to transform (CR-0042-T11).</summary>
    public static readonly ApiError TownHallTransformationUnavailable = new(
        "TOWN_HALL_TRANSFORMATION_UNAVAILABLE", StatusCodes.Status409Conflict, "Town Hall transformation unavailable",
        "Complete the founding hall and obtain the Town Charter before transforming it.");

    /// <summary>The city has already chosen the founding hall's permanent form (CR-0042-T11).</summary>
    public static readonly ApiError TownHallAlreadyTransformed = new(
        "TOWN_HALL_ALREADY_TRANSFORMED", StatusCodes.Status409Conflict, "Town Hall already transformed",
        "The Town Hall already has its permanent form.");

    /// <summary>A request id that was used before with another command or payload.</summary>
    public static readonly ApiError IdempotencyConflict = new(
        "IDEMPOTENCY_CONFLICT", StatusCodes.Status409Conflict, "Request id already used",
        "This requestId was used before with another command or payload; a new command needs a new requestId.");

    /// <summary>The snapshot used to plan a workforce transfer differs from the current city version.</summary>
    public static readonly ApiError StaleStateVersion = new(
        "STALE_STATE_VERSION", StatusCodes.Status409Conflict, "City snapshot changed",
        "Refresh the city and review the workforce assignments before sending a new command.");

    /// <summary>Too many requests from this player (or, for the dev login, from this address).</summary>
    public static readonly ApiError RateLimited = new(
        "RATE_LIMITED", StatusCodes.Status429TooManyRequests, "Too many requests",
        "Too many requests; wait for the number of seconds in the Retry-After header and try again.");

    /// <summary>The city's lock wasn't granted in time, or the city changed without it; nothing was committed.</summary>
    public static readonly ApiError ConcurrencyConflict = new(
        "CONCURRENCY_CONFLICT", StatusCodes.Status409Conflict, "Request conflict",
        "Another request got in the way of this one and nothing was committed; send it again with the same requestId.");

    /// <summary>Anything unexpected; the answer says nothing about the cause outside Development.</summary>
    public static readonly ApiError InternalError = new(
        "INTERNAL_ERROR", StatusCodes.Status500InternalServerError, "Internal error", "The server could not handle the request.");

    /// <summary>A path no endpoint has (also the dev login outside Development).</summary>
    public static readonly ApiError NotFound = new(
        "NOT_FOUND", StatusCodes.Status404NotFound, "Not found", "The API has no endpoint at this path.");

    /// <summary>A method the endpoint doesn't take.</summary>
    public static readonly ApiError MethodNotAllowed = new(
        "METHOD_NOT_ALLOWED", StatusCodes.Status405MethodNotAllowed, "Method not allowed", "The endpoint doesn't take this HTTP method.");

    /// <summary>A body that isn't <c>application/json</c>.</summary>
    public static readonly ApiError UnsupportedMediaType = new(
        "UNSUPPORTED_MEDIA_TYPE", StatusCodes.Status415UnsupportedMediaType, "Unsupported media type", "Send the body as application/json.");

    /// <summary>
    /// A client build the server no longer supports (M0-58). The server does not refuse any build yet, so nothing produces it (a reserved code in
    /// <c>ErrorCatalogueTests</c>); the Unity client already treats it as <c>IncompatibleVersion</c>.
    /// </summary>
    public static readonly ApiError UnsupportedClientVersion = new(
        "UNSUPPORTED_CLIENT_VERSION", StatusCodes.Status426UpgradeRequired, "Client version unsupported",
        "This version of the game is no longer supported; update the game.");

    /// <summary>
    /// Every code of the catalogue, in the order of <c>05</c>'s table. A test checks that this list holds every member above once and that
    /// each has a row in the contract's table.
    /// </summary>
    public static IReadOnlyList<ApiError> All { get; } =
    [
        AuthenticationRequired, InvalidArgument, UnknownBuildingType, BuildingLocked, OutOfBounds, TileOccupied, InsufficientResource,
        InsufficientWorkers, WorkerLimit, NoFreeBuilder, BuildingNotFound, BuildingBusy, MaxLevel, UnknownResearch, ResearchLocked,
        ResearchInProgress, ResearchCompleted, RoadNotFound, BuildingLimit, NoScienceBuilding, UnknownItem, AmountModeLocked, ItemNotAccepted,
        NothingToCarry, InvalidRoute, NoFreeCourier, DeliveryQueueFull, RoutesLocked, CourierBusy, DeliveryNotFound, TerrainBlocked, LandClosed, NeedsForest, NeedsRock, NeedsFertileSoil, BridgeLocked, NoPath, UnknownGoal, GoalNotCompleted, GoalAlreadyClaimed, OrderNotFound, OrderGoodsShort, OrderBuildingPaused, OrderBuildingMissing,
        NotDemolishable, GoodsInside, UnknownDecoration, DecorationNotOwned, DecorationNotFound, ResearchNotRunning,
        TownHallTransformationUnavailable, TownHallAlreadyTransformed, IdempotencyConflict, StaleStateVersion, RateLimited, ConcurrencyConflict, InternalError, NotFound, MethodNotAllowed, UnsupportedMediaType,
        UnsupportedClientVersion,
    ];

    /// <summary>The API error of an engine rejection: its code and status in <c>05</c>.</summary>
    /// <param name="code">Why the engine refused the command.</param>
    /// <returns>The catalogue's error.</returns>
    /// <exception cref="InvalidOperationException">A code this mapping doesn't know (an engine change forgot the contract).</exception>
    public static ApiError Of(MutationErrorCode code) => code switch
    {
        MutationErrorCode.InvalidArgument => InvalidArgument.WithDetail(
            "A value the rule refuses: workers on a building that takes none, a trip to its own source or with the currency, an unknown amount preset, a delivery cancel for a slot without a courier."),
        MutationErrorCode.UnknownBuildingType => UnknownBuildingType,
        MutationErrorCode.BuildingLocked => BuildingLocked,
        MutationErrorCode.OutOfBounds => OutOfBounds,
        MutationErrorCode.TileOccupied => TileOccupied,
        MutationErrorCode.InsufficientResource => InsufficientResource,
        MutationErrorCode.InsufficientWorkers => InsufficientWorkers,
        MutationErrorCode.WorkerLimit => WorkerLimit,
        MutationErrorCode.NoFreeBuilder => NoFreeBuilder,
        MutationErrorCode.BuildingNotFound => BuildingNotFound,
        MutationErrorCode.BuildingBusy => BuildingBusy,
        MutationErrorCode.MaxLevel => MaxLevel,
        MutationErrorCode.UnknownResearch => UnknownResearch,
        MutationErrorCode.ResearchLocked => ResearchLocked,
        MutationErrorCode.ResearchInProgress => ResearchInProgress,
        MutationErrorCode.ResearchCompleted => ResearchCompleted,
        MutationErrorCode.RoadNotFound => RoadNotFound,
        MutationErrorCode.BuildingLimit => BuildingLimit,
        MutationErrorCode.NoScienceBuilding => NoScienceBuilding,
        MutationErrorCode.UnknownItem => UnknownItem,
        MutationErrorCode.AmountModeLocked => AmountModeLocked,
        MutationErrorCode.ItemNotAccepted => ItemNotAccepted,
        MutationErrorCode.NothingToCarry => NothingToCarry,
        MutationErrorCode.InvalidRoute => InvalidRoute,
        MutationErrorCode.NoFreeCourier => NoFreeCourier,
        MutationErrorCode.DeliveryQueueFull => DeliveryQueueFull,
        MutationErrorCode.RoutesLocked => RoutesLocked,
        MutationErrorCode.CourierBusy => CourierBusy,
        MutationErrorCode.DeliveryNotFound => DeliveryNotFound,
        MutationErrorCode.TerrainBlocked => TerrainBlocked,
        MutationErrorCode.LandClosed => LandClosed,
        MutationErrorCode.NeedsForest => NeedsForest,
        MutationErrorCode.NeedsRock => NeedsRock,
        MutationErrorCode.NeedsFertileSoil => NeedsFertileSoil,
        MutationErrorCode.BridgeLocked => BridgeLocked,
        MutationErrorCode.NoPath => NoPath,
        MutationErrorCode.UnknownGoal => UnknownGoal,
        MutationErrorCode.GoalNotCompleted => GoalNotCompleted,
        MutationErrorCode.GoalAlreadyClaimed => GoalAlreadyClaimed,
        MutationErrorCode.OrderNotFound => OrderNotFound,
        MutationErrorCode.OrderGoodsShort => OrderGoodsShort,
        MutationErrorCode.OrderBuildingPaused => OrderBuildingPaused,
        MutationErrorCode.OrderBuildingMissing => OrderBuildingMissing,
        MutationErrorCode.NotDemolishable => NotDemolishable,
        MutationErrorCode.GoodsInside => GoodsInside,
        MutationErrorCode.UnknownDecoration => UnknownDecoration,
        MutationErrorCode.DecorationNotOwned => DecorationNotOwned,
        MutationErrorCode.DecorationNotFound => DecorationNotFound,
        MutationErrorCode.ResearchNotRunning => ResearchNotRunning,
        MutationErrorCode.TownHallTransformationUnavailable => TownHallTransformationUnavailable,
        MutationErrorCode.TownHallAlreadyTransformed => TownHallAlreadyTransformed,
        _ => throw new InvalidOperationException($"No API error for the engine code {code}."),
    };
}
