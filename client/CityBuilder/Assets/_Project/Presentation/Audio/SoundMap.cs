#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Net;
using CityBuilder.Simulation;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Central mapping from UI actions, game events, commands, Era I producer buildings, and time-of-day periods
    /// to the canonical <c>AR-M1-08</c> audio clip identifiers (M1-08 part A).
    /// </summary>
    public static class SoundMap
    {
        /// <summary>Ambience clip id played when the camera is near river water.</summary>
        public const string RiverAmbienceId = "amb_river";

        /// <summary>Complete list of all 52 canonical audio clip ids from <c>AR-M1-08.md</c>.</summary>
        private static readonly string[] AllIds =
        {
            // Music and ambience (7)
            "music_day", "music_day_b", "music_evening", "music_night",
            "amb_day", "amb_night", "amb_river",
            // Sound effects (45)
            "sfx_ui_tap", "sfx_ui_open", "sfx_ui_close", "sfx_ui_tab", "sfx_ui_error", "sfx_ui_toggle",
            "sfx_place_ok", "sfx_place_bad", "sfx_build_start", "sfx_build_done", "sfx_upgrade_done",
            "sfx_demolish", "sfx_move", "sfx_road_place", "sfx_bridge_place",
            "sfx_worker_assign", "sfx_worker_remove",
            "sfx_axe_chop", "sfx_saw", "sfx_stone_chisel", "sfx_quarry_hit",
            "sfx_windmill_creak", "sfx_bakery_oven", "sfx_farm_rustle",
            "sfx_coin_gain", "sfx_coin_spend", "sfx_goods_drop",
            "sfx_courier_go", "sfx_courier_rest", "sfx_courier_wake",
            "sfx_research_start", "sfx_research_done", "sfx_research_cancel",
            "sfx_goal_done", "sfx_reward_claim", "sfx_chapter_open", "sfx_chapter_done",
            "sfx_order_new", "sfx_order_done", "sfx_order_dismiss", "sfx_caravan_arrive",
            "sfx_land_open", "sfx_deco_place", "sfx_charter_fanfare", "sfx_notify",
        };

        /// <summary>Ambient work sound mapped by Era I producer building type id.</summary>
        private static readonly Dictionary<string, string> ProducerSounds = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["woodcutter"] = "sfx_axe_chop",
            ["sawmill"] = "sfx_saw",
            ["quarry"] = "sfx_quarry_hit",
            ["stonemason"] = "sfx_stone_chisel",
            ["farm"] = "sfx_farm_rustle",
            ["windmill"] = "sfx_windmill_creak",
            ["bakery"] = "sfx_bakery_oven",
            ["trading_post"] = "sfx_coin_gain",
        };

        /// <summary>Every canonical audio clip identifier defined in <c>AR-M1-08</c>.</summary>
        public static IReadOnlyCollection<string> AllSoundIds => AllIds;

        /// <summary>Returns the sound id for a UI action.</summary>
        /// <param name="action">The UI interaction.</param>
        public static string ForUi(UiAudioAction action)
        {
            switch (action)
            {
                case UiAudioAction.Tap: return "sfx_ui_tap";
                case UiAudioAction.OpenMenu: return "sfx_ui_open";
                case UiAudioAction.CloseMenu: return "sfx_ui_close";
                case UiAudioAction.SwitchTab: return "sfx_ui_tab";
                case UiAudioAction.Error: return "sfx_ui_error";
                case UiAudioAction.Toggle: return "sfx_ui_toggle";
                case UiAudioAction.PlaceOk: return "sfx_place_ok";
                case UiAudioAction.PlaceBad: return "sfx_place_bad";
                default: return "sfx_ui_tap";
            }
        }

        /// <summary>Returns the sound id for a game event kind.</summary>
        /// <param name="kind">The event kind.</param>
        public static string ForEvent(AudioEventKind kind)
        {
            switch (kind)
            {
                case AudioEventKind.BuildStarted: return "sfx_build_start";
                case AudioEventKind.BuildingCompleted: return "sfx_build_done";
                case AudioEventKind.UpgradeCompleted: return "sfx_upgrade_done";
                case AudioEventKind.BuildingDemolished: return "sfx_demolish";
                case AudioEventKind.BuildingMoved: return "sfx_move";
                case AudioEventKind.RoadPlaced: return "sfx_road_place";
                case AudioEventKind.BridgePlaced: return "sfx_bridge_place";
                case AudioEventKind.WorkerAssigned: return "sfx_worker_assign";
                case AudioEventKind.WorkerRemoved: return "sfx_worker_remove";
                case AudioEventKind.CoinGained: return "sfx_coin_gain";
                case AudioEventKind.CoinSpent: return "sfx_coin_spend";
                case AudioEventKind.GoodsDelivered: return "sfx_goods_drop";
                case AudioEventKind.CourierDispatched: return "sfx_courier_go";
                case AudioEventKind.CourierRested: return "sfx_courier_rest";
                case AudioEventKind.CourierWoke: return "sfx_courier_wake";
                case AudioEventKind.ResearchStarted: return "sfx_research_start";
                case AudioEventKind.ResearchCompleted: return "sfx_research_done";
                case AudioEventKind.ResearchCancelled: return "sfx_research_cancel";
                case AudioEventKind.GoalCompleted: return "sfx_goal_done";
                case AudioEventKind.RewardClaimed: return "sfx_reward_claim";
                case AudioEventKind.ChapterOpened: return "sfx_chapter_open";
                case AudioEventKind.ChapterCompleted: return "sfx_chapter_done";
                case AudioEventKind.OrderAppeared: return "sfx_order_new";
                case AudioEventKind.OrderFulfilled: return "sfx_order_done";
                case AudioEventKind.OrderDismissed: return "sfx_order_dismiss";
                case AudioEventKind.CaravanArrived: return "sfx_caravan_arrive";
                case AudioEventKind.LandOpened: return "sfx_land_open";
                case AudioEventKind.DecorationPlaced: return "sfx_deco_place";
                case AudioEventKind.CharterEarned: return "sfx_charter_fanfare";
                case AudioEventKind.Notification: return "sfx_notify";
                case AudioEventKind.CommandError: return "sfx_ui_error";
                default: return "sfx_notify";
            }
        }

        /// <summary>Returns the sound id played when a command of <paramref name="kind"/> succeeds.</summary>
        /// <param name="kind">The succeeded command kind.</param>
        public static string ForCommandSuccess(CommandKind kind)
        {
            switch (kind)
            {
                case CommandKind.PlaceBuilding: return "sfx_build_start";
                case CommandKind.UpgradeBuilding: return "sfx_build_start";
                case CommandKind.AssignWorkers: return "sfx_worker_assign";
                case CommandKind.StartResearch: return "sfx_research_start";
                case CommandKind.StartTrip: return "sfx_courier_go";
                case CommandKind.PlaceRoads: return "sfx_road_place";
                case CommandKind.UpgradeRoads: return "sfx_road_place";
                case CommandKind.RemoveRoads: return "sfx_demolish";
                case CommandKind.SetRoute: return "sfx_ui_toggle";
                case CommandKind.ReenergizeCouriers: return "sfx_courier_wake";
                case CommandKind.CancelDelivery: return "sfx_order_dismiss";
                case CommandKind.SetStockpile:
                case CommandKind.SetPaused: return "sfx_ui_toggle";
                case CommandKind.ClaimGoalReward: return "sfx_reward_claim";
                case CommandKind.FulfilOrder: return "sfx_order_done";
                case CommandKind.DismissOrder: return "sfx_order_dismiss";
                case CommandKind.RenameCity: return "sfx_ui_tap";
                case CommandKind.MoveBuilding: return "sfx_move";
                case CommandKind.DemolishBuilding: return "sfx_demolish";
                case CommandKind.PlaceDecoration: return "sfx_deco_place";
                case CommandKind.PutAwayDecoration: return "sfx_move";
                case CommandKind.CancelResearch: return "sfx_research_cancel";
                default: return "sfx_ui_tap";
            }
        }

        /// <summary>Tries to resolve the ambient work sound id for a producer building type.</summary>
        /// <param name="typeId">The building type identifier.</param>
        /// <param name="soundId">The mapped sound id when found.</param>
        public static bool TryForProducer(BuildingTypeId typeId, out string soundId)
        {
            return ProducerSounds.TryGetValue(typeId.Value, out soundId!);
        }

        /// <summary>Returns the music loop id for <paramref name="band"/>.</summary>
        /// <param name="band">The time-of-day band.</param>
        /// <param name="alternateDay">When true during <see cref="TimeOfDayBand.Day"/>, picks the secondary day track.</param>
        public static string ForMusic(TimeOfDayBand band, bool alternateDay = false)
        {
            switch (band)
            {
                case TimeOfDayBand.Day: return alternateDay ? "music_day_b" : "music_day";
                case TimeOfDayBand.Evening: return "music_evening";
                case TimeOfDayBand.Night: return "music_night";
                default: return "music_day";
            }
        }

        /// <summary>Returns the ambience loop id for <paramref name="band"/>.</summary>
        /// <param name="band">The time-of-day band.</param>
        public static string ForAmbience(TimeOfDayBand band)
        {
            switch (band)
            {
                case TimeOfDayBand.Day:
                case TimeOfDayBand.Evening:
                    return "amb_day";
                case TimeOfDayBand.Night:
                    return "amb_night";
                default:
                    return "amb_day";
            }
        }
    }
}
