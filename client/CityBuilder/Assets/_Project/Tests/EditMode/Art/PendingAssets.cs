#nullable enable

namespace CityBuilder.Client.Tests.EditMode.Art
{
    /// <summary>
    /// The "pending" list of <c>core-instructions/27-asset-pipeline.md</c> → Placeholders: the assets the content needs that have not arrived
    /// yet, so the client draws their code-made placeholders. Every id here is asked for in <c>docs/assets/requests/AR-M1-09.md</c> (the
    /// pictures also in <c>BATCH-01-pictures.md</c>); M1-09 empties the list. <see cref="ArtModelsTests"/> and <see cref="UiIconsTests"/> skip
    /// these ids and fail on one whose file has arrived, so a delivered asset leaves the list in the same change.
    /// </summary>
    internal static class PendingAssets
    {
        /// <summary>The building models (<c>&lt;typeId&gt;_l&lt;level&gt;</c>, Era I) still drawn as tinted boxes or as their lower level's primitives.</summary>
        public static readonly string[] Models =
        {
            "bakery_l1", "bakery_l2", "bakery_l3", "courier_station_l3", "farm_l1", "farm_l2", "farm_l3", "house_l3",
            "quarry_l1", "quarry_l2", "quarry_l3", "sawmill_l3", "stonemason_l1", "stonemason_l2", "stonemason_l3",
            "town_hall_l1", "town_hall_l2", "town_hall_l3", "trading_post_l3", "warehouse_l3", "windmill_l1", "windmill_l2",
            "windmill_l3", "woodcutter_l3",
        };

        /// <summary>The carried-good models (<c>carry_&lt;item&gt;</c>) still drawn as a plain box on the walker.</summary>
        public static readonly string[] CarryModels =
        {
            "carry_bread", "carry_cut_stone", "carry_flour", "carry_grain", "carry_stone",
        };

        /// <summary>The UI icons (<c>item_</c>, <c>bld_</c>, <c>res_</c> and the id) still shown as initials tiles: none since BATCH-01 (2026-11-24).</summary>
        public static readonly string[] Icons = System.Array.Empty<string>();

        /// <summary>The final <c>AR-M1-08</c> audio clips still running on demo/procedural placeholders or silence.</summary>
        public static readonly string[] Audio =
        {
            "music_day", "music_day_b", "music_evening", "music_night",
            "amb_day", "amb_night", "amb_river",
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

        /// <summary>Whether a name is on one of the lists.</summary>
        /// <param name="list">The list.</param>
        /// <param name="name">The name.</param>
        /// <returns>True when the list holds it.</returns>
        public static bool Contains(string[] list, string name) => System.Array.IndexOf(list, name) >= 0;
    }
}
