#nullable enable
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// The shape phase of the merchant orders (M1-05, <c>04</c> section 21): reads the <c>orders</c> section, reporting missing and malformed
    /// values. Whether the references and numbers fit together is <see cref="OrderRules"/>' job.
    /// </summary>
    internal sealed class OrderReader
    {
        /// <summary>The path of the section in error reports.</summary>
        private const string _path = "orders";

        /// <summary>The shared value readers.</summary>
        private readonly FieldReader _fields;

        /// <summary>Creates a reader that reports through <paramref name="fields"/>.</summary>
        public OrderReader(FieldReader fields)
        {
            _fields = fields;
        }

        /// <summary>Reads the section; null for content without orders, or when an id it needs is missing or malformed (reported).</summary>
        public OrdersDefinition? Read(OrdersData? data)
        {
            if (data is null)
            {
                return null;
            }

            BuildingTypeId? building = _fields.RequireId(data.Building, _path + ".building", text => new BuildingTypeId(text));
            int slots = _fields.RequireInt(data.Slots, _path + ".slots");
            long daySeconds = _fields.RequireLong(data.DaySeconds, _path + ".daySeconds");
            long dayStart = _fields.RequireLong(data.DayStartSecond, _path + ".dayStartSecond");
            IReadOnlyList<ItemQuantity> prices = _fields.ReadItemAmounts(data.Prices, _path + ".prices", true);
            List<MerchantDefinition> merchants = _fields.ReadList(data.Merchants, _path + ".merchants", true, merchant => merchant.Id, ReadMerchant);
            MerchantId? mixer = _fields.RequireId(data.Mixer, _path + ".mixer", text => new MerchantId(text));
            List<OrderTierDefinition> tiers = _fields.ReadList(
                data.Tiers, _path + ".tiers", true, tier => tier.FromChapter?.ToString(CultureInfo.InvariantCulture), ReadTier);
            long shapeBudget = _fields.RequireLong(data.ShapeBudget, _path + ".shapeBudget");
            CaravanDefinition? caravan = data.Caravan is null ? Missing<CaravanDefinition>(_path + ".caravan") : ReadCaravan(data.Caravan, _path + ".caravan");
            return building.HasValue && mixer.HasValue && caravan is not null
                ? new OrdersDefinition(building.Value, slots, daySeconds, dayStart, prices, ReadOnlyLists.From(merchants), mixer.Value, ReadOnlyLists.From(tiers), caravan, shapeBudget, data.SmallOrderSharePermille ?? 0, data.StorageReserve ?? 0)
                : null;
        }

        /// <summary>Reports a missing required object and returns null for it.</summary>
        private T? Missing<T>(string path)
            where T : class
        {
            _fields.Missing(path);
            return null;
        }

        /// <summary>Reads one merchant; null when its id is missing or malformed (reported). A malformed item id is reported and left out.</summary>
        private MerchantDefinition? ReadMerchant(MerchantData data, string path)
        {
            MerchantId? id = _fields.RequireId(data.Id, path + ".id", text => new MerchantId(text));
            string name = _fields.RequireText(data.Name, path + ".name");
            List<ItemId> items = ReadIds(data.Items, path + ".items", text => new ItemId(text));
            return id.HasValue ? new MerchantDefinition(id.Value, name, ReadOnlyLists.From(items)) : null;
        }

        /// <summary>Reads one tier; a missing range or number is reported and reads as 0.</summary>
        private OrderTierDefinition ReadTier(OrderTierData data, string path)
        {
            int fromChapter = _fields.RequireInt(data.FromChapter, path + ".fromChapter");
            List<MerchantId> merchants = ReadIds(data.Merchants, path + ".merchants", text => new MerchantId(text));
            ValueRange kinds = ReadRange(data.Kinds, path + ".kinds");
            var amounts = new List<OrderAmount>();
            if (data.Amounts is null)
            {
                _fields.Missing(path + ".amounts");
            }
            else
            {
                var keys = new List<string>(data.Amounts.Keys);
                keys.Sort(System.StringComparer.Ordinal);
                foreach (string key in keys)
                {
                    string entryPath = path + ".amounts." + key;
                    ItemId? item = _fields.RequireId(key, entryPath, text => new ItemId(text));
                    ValueRange range = ReadRange(data.Amounts[key], entryPath);
                    if (item.HasValue)
                    {
                        amounts.Add(new OrderAmount(item.Value, range));
                    }
                }
            }

            ValueRange markup = ReadRange(data.MarkupPermille, path + ".markupPermille");
            long refill = _fields.RequireLong(data.RefillSeconds, path + ".refillSeconds");
            return new OrderTierDefinition(fromChapter, ReadOnlyLists.From(merchants), kinds, ReadOnlyLists.From(amounts), markup, refill);
        }

        /// <summary>Reads the caravan; null when its merchant id is missing or malformed (reported).</summary>
        private CaravanDefinition? ReadCaravan(CaravanData data, string path)
        {
            MerchantId? merchant = _fields.RequireId(data.Merchant, path + ".merchant", text => new MerchantId(text));
            ValueRange kinds = ReadRange(data.Kinds, path + ".kinds");
            long factor = _fields.RequireLong(data.AmountFactor, path + ".amountFactor");
            int markup = _fields.RequireInt(data.MarkupPermille, path + ".markupPermille");
            List<DecorationId> decorations = ReadIds(data.Decorations, path + ".decorations", text => new DecorationId(text));
            return merchant.HasValue
                ? new CaravanDefinition(merchant.Value, kinds, factor, markup, data.DecorationEvery ?? 0, ReadOnlyLists.From(decorations))
                : null;
        }

        /// <summary>Reads a range; a missing range or bound is reported and reads as 0.</summary>
        private ValueRange ReadRange(RangeData? data, string path)
        {
            if (data is null)
            {
                _fields.Missing(path);
                return default;
            }

            return new ValueRange(_fields.RequireLong(data.Min, path + ".min"), _fields.RequireLong(data.Max, path + ".max"));
        }

        /// <summary>Reads a list of ids in order; a missing list reads as empty, a missing or malformed id is reported and left out.</summary>
        private List<TId> ReadIds<TId>(List<string?>? texts, string path, System.Func<string, TId> create)
            where TId : struct
        {
            var ids = new List<TId>();
            for (int index = 0; index < (texts?.Count ?? 0); index++)
            {
                TId? id = _fields.RequireId(texts![index], path + "[#" + index.ToString(CultureInfo.InvariantCulture) + "]", create);
                if (id.HasValue)
                {
                    ids.Add(id.Value);
                }
            }

            return ids;
        }
    }
}
