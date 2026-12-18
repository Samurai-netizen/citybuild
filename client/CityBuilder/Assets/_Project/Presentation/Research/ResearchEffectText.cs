#nullable enable

using System.Globalization;
using System.Text;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Research
{
    /// <summary>
    /// Words what a research does, from the research's effects and the content's names: <c>Unlocks Trading Post</c>, <c>Woodcutter's Hut: −20% labor</c>,
    /// <c>+250 Logs storage</c>, <c>Cottage: +1 max level</c>, <c>+1 builder</c>, <c>Grants the Town Charter</c> (M1-02), <c>Opens new land</c>, <c>Unlocks Bridge</c> (M1-03). The research screen's nodes (M0-52) and the welcome-back report (M0-53) share it, so a research reads the same
    /// on both. No game number is written here: the numbers come from the effects. Pure code.
    /// </summary>
    public static class ResearchEffectText
    {
        /// <summary>Permille in a percent: a unit of measure, not a game number.</summary>
        private const int PermillePerPercent = 10;

        /// <summary>The words of every effect of <paramref name="node"/>, joined by a comma; empty for a research with no effect that has words.</summary>
        /// <param name="content">The game content the names come from.</param>
        /// <param name="node">A research of the content.</param>
        public static string Of(GameContent content, ResearchDefinition node)
        {
            var text = new StringBuilder();
            for (int index = 0; index < node.Effects.Count; index++)
            {
                string line = Line(content, node.Effects[index]);
                if (line.Length > 0)
                {
                    text.Append(text.Length == 0 ? string.Empty : ", ").Append(line);
                }
            }

            return text.ToString();
        }

        /// <summary>One effect in words: <c>Unlocks Trading Post</c>, <c>Woodcutter's Hut: −20% labor</c>, <c>+250 Logs storage</c>.</summary>
        private static string Line(GameContent content, ResearchEffect effect)
        {
            switch (effect)
            {
                case UnlockBuildingEffect unlock:
                    return Loc.Format("research.effect.unlocks", BuildingName(content, unlock.Building));
                case LaborReductionEffect labor:
                    return Loc.Format("research.effect.labor", BuildingName(content, labor.Building), Percent(labor.Permille));
                case StorageCapBonusEffect storage:
                    return Loc.Format("research.effect.storage", storage.Amount.ToString(CultureInfo.InvariantCulture), ItemText.ItemName(content, storage.Item));
                case WalkSpeedBonusEffect walk:
                    return Loc.Format("research.effect.walk_speed", Percent(walk.Permille));
                case UnlockAmountModeEffect mode:
                    return mode.Mode == AmountMode.Percent ? Loc.Get("research.effect.unlock_percent") : Loc.Get("research.effect.unlock_exact");
                case MaxLevelBonusEffect level:
                    return Loc.Format("research.effect.max_level", BuildingName(content, level.Building), level.Amount.ToString(CultureInfo.InvariantCulture));
                case BuilderSlotBonusEffect builders:
                    return Loc.Plural("research.effect.builder", builders.Amount);
                case GrantCharterEffect _:
                    return Loc.Get("research.effect.charter");
                case OpenLandEffect _:
                    return Loc.Get("research.effect.open_land");
                case UnlockBridgeEffect _:
                    string bridge = content.Bridge != null
                        ? Loc.Content("road", "bridge", content.Bridge.Name)
                        : Loc.Get("research.effect.bridges_fallback");
                    return Loc.Format("research.effect.unlocks", bridge);
                default:
                    return string.Empty;
            }
        }

        /// <summary>The building type's localized name.</summary>
        private static string BuildingName(GameContent content, BuildingTypeId type)
        {
            return Loc.BuildingName(content, type);
        }

        /// <summary>A permille as a percent: <c>20%</c> for 200, <c>12.5%</c> / <c>12,5%</c> for 125.</summary>
        private static string Percent(int permille)
        {
            string text = (permille / PermillePerPercent).ToString(CultureInfo.InvariantCulture);
            int tenth = permille % PermillePerPercent;
            return (tenth == 0 ? text : text + LocNumber.DecimalSeparator(Loc.CurrentLanguage) + tenth.ToString(CultureInfo.InvariantCulture)) + "%";
        }
    }
}
