#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Display;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>
    /// Words items for the screens, from the localized content table and never the machine's culture: <c>150 Coins, 30 Logs</c> for a
    /// price and <c>60 Planks/h</c> / <c>60 доски/ч</c> for a rate.
    /// </summary>
    public static class ItemText
    {
        /// <summary>Thousandths in a whole item: the engine's rates are thousandths of an item per hour (<see cref="ItemRate"/>).</summary>
        private const long MilliPerItem = 1000;

        /// <summary>Whether at least one of the good's producers is available in this town.</summary>
        public static bool IsRevealed(GameContent content, CityState city, ItemId item)
        {
            if (item == content.Currency)
            {
                return true;
            }

            foreach (BuildingDefinition building in content.Buildings)
            {
                if (!CityQueries.IsUnlocked(city, content, building.Id))
                {
                    continue;
                }

                foreach (BuildingLevelDefinition level in building.Levels)
                {
                    if (level.Recipe == null)
                    {
                        continue;
                    }

                    foreach (ItemQuantity output in level.Recipe.Outputs)
                    {
                        if (output.Item == item)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>The item's localized name; falls back to the content definition name or id.</summary>
        public static string ItemName(GameContent content, ItemId item)
        {
            return Loc.ItemName(content, item);
        }

        /// <summary><c>150 Coins, 30 Logs</c>: each amount and the localized name of its item, joined by <paramref name="separator"/>.</summary>
        public static string Quantities(GameContent content, IReadOnlyList<ItemQuantity> lines, string separator)
        {
            var text = new StringBuilder();
            for (int index = 0; index < lines.Count; index++)
            {
                text.Append(index == 0 ? string.Empty : separator)
                    .Append(lines[index].Quantity.ToString(CultureInfo.InvariantCulture))
                    .Append(' ')
                    .Append(ItemName(content, lines[index].Item));
            }

            return text.ToString();
        }

        /// <summary>
        /// <c>40 Planks, 10 Logs</c> of a project's or a research's needs (CR-0008): each amount and its item's localized name, goods in
        /// ordinal id order, so the text does not depend on the dictionary's order.
        /// </summary>
        public static string Needs(GameContent content, IReadOnlyDictionary<ItemId, long> needs, string separator)
        {
            var sorted = new SortedDictionary<string, long>(StringComparer.Ordinal);
            foreach (KeyValuePair<ItemId, long> need in needs)
            {
                sorted.Add(need.Key.Value, need.Value);
            }

            var text = new StringBuilder();
            foreach (KeyValuePair<string, long> need in sorted)
            {
                text.Append(text.Length == 0 ? string.Empty : separator)
                    .Append(need.Value.ToString(CultureInfo.InvariantCulture))
                    .Append(' ')
                    .Append(ItemName(content, new ItemId(need.Key)));
            }

            return text.ToString();
        }

        /// <summary>
        /// <c>60 Planks/h</c>, <c>2.5 Logs/h</c> (or <c>2,5 брёвна/ч</c> in Russian): one rate, a part of an item shown up to three decimals
        /// without trailing zeros. Rates of several items are joined by a comma.
        /// </summary>
        public static string Rates(GameContent content, IReadOnlyList<ItemRate> rates)
        {
            string decimalSep = LocNumber.DecimalSeparator(Loc.CurrentLanguage);
            string perHour = Loc.Get("time.per_hour");
            var text = new StringBuilder();
            for (int index = 0; index < rates.Count; index++)
            {
                long milli = rates[index].MilliPerHour;
                text.Append(index == 0 ? string.Empty : ", ").Append((milli / MilliPerItem).ToString(CultureInfo.InvariantCulture));
                long part = milli % MilliPerItem;
                if (part != 0)
                {
                    text.Append(decimalSep).Append(part.ToString("D3", CultureInfo.InvariantCulture).TrimEnd('0'));
                }

                text.Append(' ').Append(ItemName(content, rates[index].Item)).Append(perHour);
            }

            return text.ToString();
        }
    }
}
