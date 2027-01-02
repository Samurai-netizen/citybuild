#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>
    /// The content as read from a file or a response, before any check: the root of the JSON document. Every value may be missing
    /// (null); <see cref="GameContentFactory.Create"/> checks it all and builds the immutable <see cref="GameContent"/> from it. The
    /// classes in this namespace are plain settable containers, so any JSON library can fill them (System.Text.Json on the server,
    /// Newtonsoft in Unity) and a test can change one value of valid data.
    /// </summary>
    public sealed class GameContentData
    {
        /// <summary>Required. The version of the content, for example <c>mvp-1</c>; any change to the content needs a new one.</summary>
        public string? ContentVersion { get; set; }

        /// <summary>Required. The global rules.</summary>
        public GameRulesData? Rules { get; set; }

        /// <summary>Optional. Starting residents, the first building and its cottage limits.</summary>
        public FoundingData? Founding { get; set; }

        /// <summary>Optional. Enables per-project crew limits and defines exact construction work rates.</summary>
        public ConstructionCrewData? ConstructionCrews { get; set; }

        /// <summary>Optional. Enables the founding hall pantry and consumption of delivered goods.</summary>
        public UpkeepData? Upkeep { get; set; }

        /// <summary>Required. What a new city starts with.</summary>
        public StartingCityData? StartingCity { get; set; }

        /// <summary>Required, at least one. The eras, numbered 1, 2, … in any order.</summary>
        public List<EraData?>? Eras { get; set; }

        /// <summary>Required. The items, coins included.</summary>
        public List<ItemData?>? Items { get; set; }

        /// <summary>Required. The building types.</summary>
        public List<BuildingData?>? Buildings { get; set; }

        /// <summary>Required. The research nodes of every era.</summary>
        public List<ResearchData?>? Research { get; set; }

        /// <summary>Required, at least one. The road levels, numbered 1, 2, … in any order (<c>04</c> section 17).</summary>
        public List<RoadLevelData?>? Roads { get; set; }

        /// <summary>Required. The amount presets every city may use for trips and routes, 1 to 8 (<c>04</c> section 19).</summary>
        public List<AmountPresetData?>? AmountPresets { get; set; }

        /// <summary>Optional. The map: terrain and areas (M1-03). Without it every tile is grass and open.</summary>
        public MapData? Map { get; set; }

        /// <summary>Optional. The bridge, a road kind placed on water once a research unlocks it (M1-03).</summary>
        public BridgeData? Bridge { get; set; }

        /// <summary>The decorations a goal (or later the shop) can give (M1-04); left out for none.</summary>
        public List<DecorationData?>? Decorations { get; set; }

        /// <summary>The Chronicle's chapters by number (M1-04, <c>29</c> → The Chronicle); left out for content without a Chronicle.</summary>
        public List<ChapterData?>? Chapters { get; set; }

        /// <summary>The merchant orders and the daily caravan (M1-05, <c>29</c> → Merchant orders); left out for content without them.</summary>
        public OrdersData? Orders { get; set; }

        /// <summary>The rules a town name must pass (M1-06, <c>22</c> → Ownership); left out for content in which no town can be named.</summary>
        public TownNameData? TownName { get; set; }
    }
}
