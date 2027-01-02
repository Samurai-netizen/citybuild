#nullable enable

using System.Globalization;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Localization;

namespace CityBuilder.Client.Presentation.Feedback
{
    /// <summary>
    /// The words of every result (M0-47, localized in M1-07): one short human sentence for each error code and for each command that
    /// succeeded, looked up from <see cref="Loc"/>. It is the only place that turns a code into text for the player (<c>09</c> UX rules),
    /// so a screen never shows a code, a server <c>detail</c> or an exception.
    /// </summary>
    public static class FeedbackMessages
    {
        /// <summary>
        /// The code of a command that ended without a server answer to show, or whose flow failed on the client: a client-side code like the
        /// <c>CLIENT_</c> ones of <see cref="ApiErrorCodes"/>, kept here because it never comes from a request.
        /// </summary>
        public const string CommandFailedCode = "CLIENT_COMMAND_FAILED";

        /// <summary>What a code the table lacks is shown as; no stack, no code, no server text.</summary>
        public static string UnknownErrorMessage => Loc.Get("error.unknown");

        /// <summary>The sentence for a failed request: the table's, with the wait of a <c>RATE_LIMITED</c> answer added when the server gave one.</summary>
        public static string ForError(ApiError error)
        {
            if (error.Code == ApiErrorCodes.RateLimited && error.RetryAfterSeconds.HasValue && error.RetryAfterSeconds.Value > 0)
            {
                return Loc.Format("error.rate_limited_wait", error.RetryAfterSeconds.Value.ToString(CultureInfo.InvariantCulture));
            }

            return TryGetErrorMessage(error.Code, out string message) ? message : UnknownErrorMessage;
        }

        /// <summary>
        /// The table's sentence for <paramref name="code"/>. The completeness test calls this, not <see cref="ForError"/>, so the fallback
        /// cannot hide a missing entry.
        /// </summary>
        public static bool TryGetErrorMessage(string code, out string message)
        {
            string? key = ErrorKeyOf(code);
            if (key == null)
            {
                message = string.Empty;
                return false;
            }

            message = Loc.Get(key);
            return true;
        }

        /// <summary>The sentence for a command the server accepted.</summary>
        public static string ForSuccess(CommandKind kind)
        {
            switch (kind)
            {
                case CommandKind.PlaceBuilding:
                    return Loc.Get("success.place_building");
                case CommandKind.UpgradeBuilding:
                    return Loc.Get("success.upgrade_building");
                case CommandKind.SetSurvey:
                    return Loc.Get("survey.saved");
                case CommandKind.AssignWorkers:
                    return Loc.Get("success.assign_workers");
                case CommandKind.StartResearch:
                    return Loc.Get("success.start_research");
                case CommandKind.StartTrip:
                    return Loc.Get("success.start_trip");
                case CommandKind.PlaceRoads:
                    return Loc.Get("success.place_roads");
                case CommandKind.UpgradeRoads:
                    return Loc.Get("success.upgrade_roads");
                case CommandKind.RemoveRoads:
                    return Loc.Get("success.remove_roads");
                case CommandKind.SetRoute:
                    return Loc.Get("success.set_route");
                case CommandKind.ReenergizeCouriers:
                    return Loc.Get("success.reenergize_couriers");
                case CommandKind.CancelDelivery:
                    return Loc.Get("success.cancel_delivery");
                case CommandKind.SetStockpile:
                    return Loc.Get("success.set_stockpile");
                case CommandKind.SetPaused:
                    return Loc.Get("success.set_paused");
                case CommandKind.ClaimGoalReward:
                    return Loc.Get("success.claim_goal_reward");
                case CommandKind.FulfilOrder:
                    return Loc.Get("success.fulfil_order");
                case CommandKind.DismissOrder:
                    return Loc.Get("success.dismiss_order");
                case CommandKind.RestartCity:
                    return Loc.Get("success.restart_city");
                case CommandKind.RenameCity:
                    return Loc.Get("success.rename_city");
                case CommandKind.MoveBuilding:
                    return Loc.Get("success.move_building");
                case CommandKind.DemolishBuilding:
                    return Loc.Get("success.demolish_building");
                case CommandKind.PlaceDecoration:
                    return Loc.Get("success.place_decoration");
                case CommandKind.PutAwayDecoration:
                    return Loc.Get("success.put_away_decoration");
                case CommandKind.CancelResearch:
                    return Loc.Get("success.cancel_research");
                default:
                    return Loc.Get("common.done");
            }
        }

        /// <summary>Maps an API or client error code to its localization key, or null when unknown.</summary>
        private static string? ErrorKeyOf(string code)
        {
            switch (code)
            {
                case ApiErrorCodes.AuthenticationRequired:
                    return "error.authentication_required";
                case ApiErrorCodes.InvalidArgument:
                    return "error.invalid_argument";
                case ApiErrorCodes.UnknownBuildingType:
                    return "error.unknown_building_type";
                case ApiErrorCodes.BuildingLocked:
                    return "error.building_locked";
                case ApiErrorCodes.OutOfBounds:
                    return "error.out_of_bounds";
                case ApiErrorCodes.TileOccupied:
                    return "error.tile_occupied";
                case ApiErrorCodes.InsufficientResource:
                    return "error.insufficient_resource";
                case ApiErrorCodes.InsufficientWorkers:
                    return "error.insufficient_workers";
                case ApiErrorCodes.WorkerLimit:
                    return "error.worker_limit";
                case ApiErrorCodes.NoFreeBuilder:
                    return "error.no_free_builder";
                case ApiErrorCodes.BuildingNotFound:
                    return "error.building_not_found";
                case ApiErrorCodes.BuildingBusy:
                    return "error.building_busy";
                case ApiErrorCodes.MaxLevel:
                    return "error.max_level";
                case ApiErrorCodes.UnknownResearch:
                    return "error.unknown_research";
                case ApiErrorCodes.ResearchLocked:
                    return "error.research_locked";
                case ApiErrorCodes.ResearchInProgress:
                    return "error.research_in_progress";
                case ApiErrorCodes.ResearchCompleted:
                    return "error.research_completed";
                case ApiErrorCodes.RoadNotFound:
                    return "error.road_not_found";
                case ApiErrorCodes.BuildingLimit:
                    return "error.building_limit";
                case ApiErrorCodes.NoScienceBuilding:
                    return "error.no_science_building";
                case ApiErrorCodes.UnknownItem:
                    return "error.unknown_item";
                case ApiErrorCodes.AmountModeLocked:
                    return "error.amount_mode_locked";
                case ApiErrorCodes.ItemNotAccepted:
                    return "error.item_not_accepted";
                case ApiErrorCodes.NothingToCarry:
                    return "error.nothing_to_carry";
                case ApiErrorCodes.InvalidRoute:
                    return "error.invalid_route";
                case ApiErrorCodes.NoFreeCourier:
                    return "error.no_free_courier";
                case ApiErrorCodes.DeliveryQueueFull:
                    return "error.delivery_queue_full";
                case ApiErrorCodes.RoutesLocked:
                    return "error.routes_locked";
                case ApiErrorCodes.CourierBusy:
                    return "error.courier_busy";
                case ApiErrorCodes.DeliveryNotFound:
                    return "error.delivery_not_found";
                case ApiErrorCodes.TerrainBlocked:
                    return "error.terrain_blocked";
                case ApiErrorCodes.LandClosed:
                    return "error.land_closed";
                case ApiErrorCodes.NeedsForest:
                    return "error.needs_forest";
                case ApiErrorCodes.NeedsRock:
                    return "error.needs_rock";
                case ApiErrorCodes.NeedsFertileSoil:
                    return "error.needs_fertile_soil";
                case ApiErrorCodes.BridgeLocked:
                    return "error.bridge_locked";
                case ApiErrorCodes.NoPath:
                    return "error.no_path";
                case ApiErrorCodes.UnknownGoal:
                    return "error.unknown_goal";
                case ApiErrorCodes.GoalNotCompleted:
                    return "error.goal_not_completed";
                case ApiErrorCodes.GoalAlreadyClaimed:
                    return "error.goal_already_claimed";
                case ApiErrorCodes.OrderNotFound:
                    return "error.order_not_found";
                case ApiErrorCodes.OrderGoodsShort:
                    return "error.order_goods_short";
                case ApiErrorCodes.OrderBuildingPaused:
                    return "error.order_building_paused";
                case ApiErrorCodes.OrderBuildingMissing:
                    return "error.order_building_missing";
                case ApiErrorCodes.NotDemolishable:
                    return "error.not_demolishable";
                case ApiErrorCodes.GoodsInside:
                    return "error.goods_inside";
                case ApiErrorCodes.UnknownDecoration:
                    return "error.unknown_decoration";
                case ApiErrorCodes.DecorationNotOwned:
                    return "error.decoration_not_owned";
                case ApiErrorCodes.DecorationNotFound:
                    return "error.decoration_not_found";
                case ApiErrorCodes.ResearchNotRunning:
                    return "error.research_not_running";
                case ApiErrorCodes.TownHallTransformationUnavailable:
                    return "error.town_hall_transformation_unavailable";
                case ApiErrorCodes.TownHallAlreadyTransformed:
                    return "error.town_hall_already_transformed";
                case ApiErrorCodes.IdempotencyConflict:
                    return "error.idempotency_conflict";
                case ApiErrorCodes.StaleStateVersion:
                    return "error.stale_state_version";
                case ApiErrorCodes.RateLimited:
                    return "error.rate_limited";
                case ApiErrorCodes.ConcurrencyConflict:
                    return "error.concurrency_conflict";
                case ApiErrorCodes.InternalError:
                    return "error.internal_error";
                case ApiErrorCodes.NotFound:
                case ApiErrorCodes.MethodNotAllowed:
                case ApiErrorCodes.UnsupportedMediaType:
                case ApiErrorCodes.UnsupportedClientVersion:
                    return "error.version_mismatch";
                case ApiErrorCodes.ClientNetworkError:
                    return "error.client_network";
                case ApiErrorCodes.ClientTimeout:
                    return "error.client_timeout";
                case ApiErrorCodes.ClientInvalidResponse:
                    return "error.client_invalid_response";
                case CommandFailedCode:
                    return "error.command_failed";
                default:
                    return null;
            }
        }
    }
}
