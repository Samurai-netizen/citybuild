namespace CityBuilder.Client.Net
{
    /// <summary>
    /// The error codes a request can fail with. The first block is the server's catalogue, member for member the table of
    /// <c>05</c> Errors (a repository test holds the two equal); the <c>CLIENT_</c> block names failures that happen before any
    /// server answer exists. Programs compare <see cref="ApiError.Code"/> with these constants.
    /// </summary>
    public static class ApiErrorCodes
    {
        /// <summary>401: a missing, invalid or expired token; log in again.</summary>
        public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";

        /// <summary>400: a request that can't be read, or a value no city could make valid.</summary>
        public const string InvalidArgument = "INVALID_ARGUMENT";

        /// <summary>422: the building type id is not in the content.</summary>
        public const string UnknownBuildingType = "UNKNOWN_BUILDING_TYPE";

        /// <summary>422: the type is of a later era than the city's or its research is not done.</summary>
        public const string BuildingLocked = "BUILDING_LOCKED";

        /// <summary>422: the coordinates are past the grid's width or height.</summary>
        public const string OutOfBounds = "OUT_OF_BOUNDS";

        /// <summary>409: the tile already has a building.</summary>
        public const string TileOccupied = "TILE_OCCUPIED";

        /// <summary>422: the city can't pay the cost.</summary>
        public const string InsufficientResource = "INSUFFICIENT_RESOURCE";

        /// <summary>422: not enough free workers for the assignment.</summary>
        public const string InsufficientWorkers = "INSUFFICIENT_WORKERS";

        /// <summary>422: more workers than the building's level takes.</summary>
        public const string WorkerLimit = "WORKER_LIMIT";

        /// <summary>409: every builder slot is busy.</summary>
        public const string NoFreeBuilder = "NO_FREE_BUILDER";

        /// <summary>404: no such building id in the player's own city.</summary>
        public const string BuildingNotFound = "BUILDING_NOT_FOUND";

        /// <summary>409: the building is constructing or upgrading.</summary>
        public const string BuildingBusy = "BUILDING_BUSY";

        /// <summary>422: the building is at its highest level.</summary>
        public const string MaxLevel = "MAX_LEVEL";

        /// <summary>422: the research id is not in the content.</summary>
        public const string UnknownResearch = "UNKNOWN_RESEARCH";

        /// <summary>422: a prerequisite is missing or the node belongs to another era.</summary>
        public const string ResearchLocked = "RESEARCH_LOCKED";

        /// <summary>409: the research slot is busy.</summary>
        public const string ResearchInProgress = "RESEARCH_IN_PROGRESS";

        /// <summary>409: the research is already completed.</summary>
        public const string ResearchCompleted = "RESEARCH_COMPLETED";

        /// <summary>404: a tile of a road command has no road (CR-0008).</summary>
        public const string RoadNotFound = "ROAD_NOT_FOUND";

        /// <summary>422: the city already has the most buildings of the type (CR-0008: the science building).</summary>
        public const string BuildingLimit = "BUILDING_LIMIT";

        /// <summary>422: research needs a completed science building (CR-0008).</summary>
        public const string NoScienceBuilding = "NO_SCIENCE_BUILDING";

        /// <summary>422: the item is not in the content (CR-0008).</summary>
        public const string UnknownItem = "UNKNOWN_ITEM";

        /// <summary>422: a percentage or exact amount before the research that unlocks it (CR-0008).</summary>
        public const string AmountModeLocked = "AMOUNT_MODE_LOCKED";

        /// <summary>422: the trip's target neither needs the item for a project nor stores it (CR-0008).</summary>
        public const string ItemNotAccepted = "ITEM_NOT_ACCEPTED";

        /// <summary>422: the trip's amount gives nothing: the source holds none of the item (CR-0008).</summary>
        public const string NothingToCarry = "NOTHING_TO_CARRY";

        /// <summary>422: a route's slot, stops or actions break the route rules (CR-0008).</summary>
        public const string InvalidRoute = "INVALID_ROUTE";

        /// <summary>422: a built courier station, but every courier has a route (CR-0008 D14).</summary>
        public const string NoFreeCourier = "NO_FREE_COURIER";

        /// <summary>422: the delivery's lines don't fit in the courier's queue (CR-0008 D17).</summary>
        public const string DeliveryQueueFull = "DELIVERY_QUEUE_FULL";

        /// <summary>422: a route before the city has built the route building, the Scriptorium (CR-0008 D15).</summary>
        public const string RoutesLocked = "ROUTES_LOCKED";

        /// <summary>422: a route for a courier that still has delivery lines (CR-0008 D19).</summary>
        public const string CourierBusy = "COURIER_BUSY";

        /// <summary>422: the delivery line to cancel is not that courier's any more (CR-0008 D18).</summary>
        public const string DeliveryNotFound = "DELIVERY_NOT_FOUND";

        /// <summary>422: a building or road on water, forest or rock (M1-03; the server refuses these tiles earlier as <c>INVALID_ARGUMENT</c>).</summary>
        public const string TerrainBlocked = "TERRAIN_BLOCKED";

        /// <summary>422: a building or road on land still under mist; a research opens its area (M1-03).</summary>
        public const string LandClosed = "LAND_CLOSED";

        /// <summary>422: a Woodcutter's Hut without forest beside its tile (M1-03).</summary>
        public const string NeedsForest = "NEEDS_FOREST";

        /// <summary>422: a Quarry without rock beside its tile (M1-03).</summary>
        public const string NeedsRock = "NEEDS_ROCK";

        /// <summary>422: a Farm off fertile soil (M1-03).</summary>
        public const string NeedsFertileSoil = "NEEDS_FERTILE_SOIL";

        /// <summary>422: a road on water before the research that unlocks the bridge (M1-03).</summary>
        public const string BridgeLocked = "BRIDGE_LOCKED";

        /// <summary>422: a trip, delivery or route between buildings no walk joins (M1-03).</summary>
        public const string NoPath = "NO_PATH";

        /// <summary>422: a goal id the content's Chronicle doesn't have (M1-04).</summary>
        public const string UnknownGoal = "UNKNOWN_GOAL";

        /// <summary>422: the goal is not completed yet (M1-04).</summary>
        public const string GoalNotCompleted = "GOAL_NOT_COMPLETED";

        /// <summary>409: the goal's reward was claimed before (M1-04).</summary>
        public const string GoalAlreadyClaimed = "GOAL_ALREADY_CLAIMED";

        /// <summary>404: no such card: the slot is empty or holds another order number, or no such caravan is in town (M1-05).</summary>
        public const string OrderNotFound = "ORDER_NOT_FOUND";

        /// <summary>422: the Trading Post's store holds less than a good the order asks for (M1-05).</summary>
        public const string OrderGoodsShort = "ORDER_GOODS_SHORT";

        /// <summary>409: the Trading Post named is paused (M1-05).</summary>
        public const string OrderBuildingPaused = "ORDER_BUILDING_PAUSED";

        /// <summary>422: the building named is not a finished Trading Post of the city (M1-05).</summary>
        public const string OrderBuildingMissing = "ORDER_BUILDING_MISSING";

        /// <summary>422: the building's type can never be demolished, such as the Town Hall (M1-06).</summary>
        public const string NotDemolishable = "NOT_DEMOLISHABLE";

        /// <summary>409: the building holds goods and the demolish didn't confirm their loss (M1-06).</summary>
        public const string GoodsInside = "GOODS_INSIDE";

        /// <summary>422: the decoration id is not in the content (M1-06).</summary>
        public const string UnknownDecoration = "UNKNOWN_DECORATION";

        /// <summary>422: every owned decoration of that kind is already placed (M1-06).</summary>
        public const string DecorationNotOwned = "DECORATION_NOT_OWNED";

        /// <summary>404: no decoration stands on that tile (M1-06).</summary>
        public const string DecorationNotFound = "DECORATION_NOT_FOUND";

        /// <summary>409: that research is not the one in the research slot (M1-06).</summary>
        public const string ResearchNotRunning = "RESEARCH_NOT_RUNNING";

        /// <summary>409: the city has no completed, chartered founding hall to transform (CR-0042-T11).</summary>
        public const string TownHallTransformationUnavailable = "TOWN_HALL_TRANSFORMATION_UNAVAILABLE";

        /// <summary>409: the Town Hall already has its permanent form (CR-0042-T11).</summary>
        public const string TownHallAlreadyTransformed = "TOWN_HALL_ALREADY_TRANSFORMED";

        /// <summary>409: the same request id was sent with a different command.</summary>
        public const string IdempotencyConflict = "IDEMPOTENCY_CONFLICT";

        /// <summary>409: refresh the city before planning another workforce transfer.</summary>
        public const string StaleStateVersion = "STALE_STATE_VERSION";

        /// <summary>429: too many requests; wait <c>Retry-After</c> seconds.</summary>
        public const string RateLimited = "RATE_LIMITED";

        /// <summary>409: a lock timeout or a version mismatch; safe to retry at once with the same request id.</summary>
        public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";

        /// <summary>500: anything unexpected on the server.</summary>
        public const string InternalError = "INTERNAL_ERROR";

        /// <summary>404: a path no endpoint has.</summary>
        public const string NotFound = "NOT_FOUND";

        /// <summary>405: a method the endpoint doesn't take.</summary>
        public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";

        /// <summary>415: a body that isn't <c>application/json</c>.</summary>
        public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";

        /// <summary>426: the server no longer supports this build of the client (<c>X-Client-Version</c>). The client turns it into <c>ConnectionState.IncompatibleVersion</c>; the server sends it from the task that rejects versions on.</summary>
        public const string UnsupportedClientVersion = "UNSUPPORTED_CLIENT_VERSION";

        /// <summary>No HTTP answer arrived: no connection, a refused or reset connection, a DNS failure. <see cref="ApiError.Status"/> is 0. Safe to retry.</summary>
        public const string ClientNetworkError = "CLIENT_NETWORK_ERROR";

        /// <summary>The server did not answer within the client's timeout. <see cref="ApiError.Status"/> is 0. Safe to retry with the same request id: the command may or may not have run.</summary>
        public const string ClientTimeout = "CLIENT_TIMEOUT";

        /// <summary>An answer arrived but is not what <c>05</c> promises: a body that is not JSON (a proxy's 502 page), JSON of the wrong shape, a missing member, or an error answer without a <c>code</c>. <see cref="ApiError.Status"/> is the HTTP status.</summary>
        public const string ClientInvalidResponse = "CLIENT_INVALID_RESPONSE";
    }
}
