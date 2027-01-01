#nullable enable
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>A building type as read, before any check (see <see cref="BuildingDefinition"/>).</summary>
    public sealed class BuildingData
    {
        /// <summary>Required. The building type's id text, for example <c>sawmill</c>.</summary>
        public string? Id { get; set; }

        /// <summary>Required. The display name.</summary>
        public string? Name { get; set; }

        /// <summary>Required. <c>house</c>, <c>producer</c>, <c>warehouse</c>, <c>courierStation</c> or <c>science</c>.</summary>
        public string? Kind { get; set; }

        /// <summary>Required. The number of the era the building type belongs to.</summary>
        public int? Era { get; set; }

        /// <summary>
        /// Required. Whether the type can be placed from the start. When false, exactly one research node must unlock it with an
        /// <c>unlockBuilding</c> effect; the unlock itself is stated only there.
        /// </summary>
        public bool? AvailableAtStart { get; set; }

        /// <summary>Optional. The most buildings of the type one city may have, at least 1; absent: no limit (the science building has 1).</summary>
        public int? MaxPerCity { get; set; }

        /// <summary>Optional. False for a type that can never be demolished, such as the Town Hall (M1-06, G41); absent: true.</summary>
        public bool? Demolishable { get; set; }

        /// <summary>Optional. The speed of active work during a shortage, in permille (0 pauses it, absent keeps full speed).</summary>
        public int? ShortageSpeedPermille { get; set; }

        /// <summary>Required (may be empty). What placing the building costs, keyed by item id.</summary>
        public Dictionary<string, long?>? Cost { get; set; }

        /// <summary>Required. How long construction takes, in seconds.</summary>
        public long? BuildSeconds { get; set; }

        /// <summary>
        /// Optional. The highest level reachable without research, 1 to the last level; absent: the last level. Levels above it open through
        /// <c>maxLevelBonus</c> effects (M1-02).
        /// </summary>
        public int? BaseMaxLevel { get; set; }

        /// <summary>Optional. Where the type may stand: <c>nearForest</c>, <c>nearRock</c> or <c>fertileSoil</c>; without it grass or fertile soil (M1-03).</summary>
        public string? Site { get; set; }

        /// <summary>Required. The levels, numbered 1 to the max level, in any order.</summary>
        public List<BuildingLevelData?>? Levels { get; set; }
    }
}
