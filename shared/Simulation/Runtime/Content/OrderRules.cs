#nullable enable
using System.Collections.Generic;
using System.Globalization;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// Content rule 18 (<c>04</c> section 14, M1-05): the merchant orders' references exist and fit together, and every number is in range,
    /// so the generator (<c>04</c> section 21) always has a tier, a price and a store limit for whatever it draws.
    /// </summary>
    internal static class OrderRules
    {
        /// <summary>The largest markup content may hold: 100 times the reference price.</summary>
        private const long _maxMarkupPermille = 100_000;

        /// <summary>The markup of the plain selling recipe: an order pays at least the reference price.</summary>
        private const long _minMarkupPermille = 1_000;

        /// <summary>The most shapes a tier may have: the generator lists them all when it makes an order (<c>04</c> section 21).</summary>
        private const long _maxShapes = 4_096;

        /// <summary>The largest shape budget content may hold.</summary>
        private const long _maxShapeBudget = 1_000_000;

        /// <summary>The most goods one merchant may buy (its goods subsets are listed by bit mask).</summary>
        private const int _maxMerchantGoods = 8;

        /// <summary>The largest board content may hold.</summary>
        private const int _maxSlots = 12;

        /// <summary>Reports every rule 18 error of the draft; content without orders has none.</summary>
        public static void Check(ContentDraft draft, ContentErrorList errors)
        {
            OrdersDefinition? orders = draft.Orders;
            if (orders is null)
            {
                return;
            }

            CheckBoard(draft, orders, errors);
            Dictionary<ItemId, MerchantId> owners = CheckMerchants(draft, orders, errors);
            CheckSpecialMerchant(orders, orders.Mixer, "orders.mixer", errors);
            CheckSpecialMerchant(orders, orders.Caravan.Merchant, "orders.caravan.merchant", errors);
            CheckTiers(draft, orders, owners, errors);
            CheckCaravan(draft, orders.Caravan, errors);
            foreach (OrderTierDefinition tier in orders.Tiers)
            {
                CheckShapeCount(orders, tier, orders.Caravan.Kinds, "orders.caravan.kinds", errors);
            }
        }

        /// <summary>The order building, the slots, the day and the reference prices.</summary>
        private static void CheckBoard(ContentDraft draft, OrdersDefinition orders, ContentErrorList errors)
        {
            if (!draft.BuildingsById.ContainsKey(orders.Building))
            {
                errors.Add(ContentErrorCode.UnknownReference, "orders.building", $"There is no building type '{orders.Building}'.");
            }

            if (orders.Slots < 1 || orders.Slots > _maxSlots)
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.slots", $"The board has 1 to {_maxSlots} slots.");
            }

            if (orders.DaySeconds < 1 || orders.DaySeconds > GameContentFactory.MaxQuantity)
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.daySeconds", "A day is at least 1 second long.");
            }

            if (orders.DayStartSecond < 0 || orders.DayStartSecond >= orders.DaySeconds)
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.dayStartSecond", "The day starts at a second from 0 to daySeconds − 1.");
            }

            if (orders.SmallOrderSharePermille < 0 || orders.SmallOrderSharePermille > IntegerMath.PermilleScale)
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.smallOrderSharePermille", $"The small order share is 0 to {IntegerMath.PermilleScale} ‰.");
            }

            if (orders.StorageReserve < 0 || orders.StorageReserve > GameContentFactory.MaxQuantity)
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.storageReserve", $"The storage reserve is 0 to {GameContentFactory.MaxQuantity} units.");
            }

            if (orders.ShapeBudget < 1 || orders.ShapeBudget > _maxShapeBudget)
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.shapeBudget", $"The shape budget is 1 to {_maxShapeBudget}.");
            }

            foreach (ItemQuantity price in orders.Prices)
            {
                CheckGood(draft, price.Item, "orders.prices." + price.Item.Value, errors);
                if (price.Quantity < 1 || price.Quantity > GameContentFactory.MaxQuantity)
                {
                    errors.Add(ContentErrorCode.NotPositive, "orders.prices." + price.Item.Value, "A reference price is at least 1 coin.");
                }
            }
        }

        /// <summary>Each merchant id once, each good known and in one merchant's kind only, with a price; returns who owns each good.</summary>
        private static Dictionary<ItemId, MerchantId> CheckMerchants(ContentDraft draft, OrdersDefinition orders, ContentErrorList errors)
        {
            var seen = new HashSet<MerchantId>();
            var owners = new Dictionary<ItemId, MerchantId>();
            foreach (MerchantDefinition merchant in orders.Merchants)
            {
                string path = "orders.merchants[" + merchant.Id.Value + "]";
                if (!seen.Add(merchant.Id))
                {
                    errors.Add(ContentErrorCode.DuplicateId, path, $"Another merchant has the id '{merchant.Id}'.");
                    continue;
                }

                if (merchant.Items.Count > _maxMerchantGoods)
                {
                    errors.Add(ContentErrorCode.InvalidValue, path + ".items", $"A merchant buys at most {_maxMerchantGoods} goods.");
                    continue;
                }

                foreach (ItemId item in merchant.Items)
                {
                    string itemPath = path + ".items." + item.Value;
                    if (!CheckGood(draft, item, itemPath, errors))
                    {
                        continue;
                    }

                    if (owners.TryGetValue(item, out MerchantId other))
                    {
                        errors.Add(ContentErrorCode.OrderMismatch, itemPath, $"'{item}' is in the kind of '{other}' already.");
                        continue;
                    }

                    owners.Add(item, merchant.Id);
                    if (!HasPrice(orders, item))
                    {
                        errors.Add(ContentErrorCode.OrderMismatch, itemPath, $"'{item}' has no reference price in orders.prices.");
                    }

                    CheckStore(draft, orders, item, itemPath, errors);
                }
            }

            return owners;
        }

        /// <summary>The mixer and the caravan's merchant exist and have no goods of their own.</summary>
        private static void CheckSpecialMerchant(OrdersDefinition orders, MerchantId id, string path, ContentErrorList errors)
        {
            if (!orders.TryGetMerchant(id, out MerchantDefinition? merchant))
            {
                errors.Add(ContentErrorCode.UnknownReference, path, $"There is no merchant '{id}'.");
            }
            else if (merchant.Items.Count > 0)
            {
                errors.Add(ContentErrorCode.OrderMismatch, path, $"'{id}' mixes other merchants' kinds, so it has no goods of its own.");
            }
        }

        /// <summary>
        /// At least one tier, the first from chapter 1 and the rest ascending; each tier's merchants known, with goods, each once; its kinds
        /// from 1 to its merchant count; its amounts exactly its merchants' goods, each from 1; its markup band from 1 000 ‰; a refill wait.
        /// </summary>
        private static void CheckTiers(ContentDraft draft, OrdersDefinition orders, Dictionary<ItemId, MerchantId> owners, ContentErrorList errors)
        {
            if (orders.Tiers.Count == 0)
            {
                errors.Add(ContentErrorCode.ValueTooSmall, "orders.tiers", "The orders need at least one tier.");
                return;
            }

            int previous = 0;
            foreach (OrderTierDefinition tier in orders.Tiers)
            {
                string path = "orders.tiers[" + tier.FromChapter.ToString(CultureInfo.InvariantCulture) + "]";
                if (previous == 0 ? tier.FromChapter != 1 : tier.FromChapter <= previous)
                {
                    errors.Add(ContentErrorCode.InvalidValue, path + ".fromChapter", "The first tier is from chapter 1, and each next one from a later chapter.");
                }

                previous = tier.FromChapter;
                var goods = new HashSet<ItemId>();
                var merchants = new HashSet<MerchantId>();
                foreach (MerchantId id in tier.Merchants)
                {
                    if (!orders.TryGetMerchant(id, out MerchantDefinition? merchant))
                    {
                        errors.Add(ContentErrorCode.UnknownReference, path + ".merchants." + id.Value, $"There is no merchant '{id}'.");
                    }
                    else if (!merchants.Add(id))
                    {
                        errors.Add(ContentErrorCode.DuplicateId, path + ".merchants." + id.Value, $"'{id}' is listed twice.");
                    }
                    else if (merchant.Items.Count == 0)
                    {
                        errors.Add(ContentErrorCode.OrderMismatch, path + ".merchants." + id.Value, $"'{id}' has no goods of its own to ask for.");
                    }
                    else
                    {
                        // Only the goods the merchant owns: an unknown or doubled good is reported with the merchant, not again here.
                        foreach (ItemId item in merchant.Items)
                        {
                            if (owners.TryGetValue(item, out MerchantId owner) && owner == id)
                            {
                                goods.Add(item);
                            }
                        }
                    }
                }

                CheckRange(tier.Kinds, 1, tier.Merchants.Count, path + ".kinds", "A tier mixes 1 to as many kinds as it has merchants.", errors);
                CheckShapeCount(orders, tier, tier.Kinds, path + ".kinds", errors);
                CheckAmounts(tier, goods, owners, path, errors);
                CheckRange(tier.MarkupPermille, _minMarkupPermille, _maxMarkupPermille, path + ".markupPermille", "A markup is 1 000 to 100 000 ‰.", errors);
                if (tier.RefillSeconds < 1 || tier.RefillSeconds > GameContentFactory.MaxQuantity)
                {
                    errors.Add(ContentErrorCode.NotPositive, path + ".refillSeconds", "A slot waits at least 1 second.");
                }
            }
        }

        /// <summary>A tier's amounts are exactly the goods of its merchants, each range from 1.</summary>
        private static void CheckAmounts(OrderTierDefinition tier, HashSet<ItemId> goods, Dictionary<ItemId, MerchantId> owners, string path, ContentErrorList errors)
        {
            foreach (OrderAmount amount in tier.Amounts)
            {
                string amountPath = path + ".amounts." + amount.Item.Value;
                if (!goods.Contains(amount.Item))
                {
                    errors.Add(ContentErrorCode.OrderMismatch, amountPath, $"'{amount.Item}' is not a good of the tier's merchants.");
                }

                CheckRange(amount.Range, 1, GameContentFactory.MaxQuantity, amountPath, "An amount is at least 1.", errors);
            }

            var missing = new List<ItemId>();
            foreach (ItemId item in goods)
            {
                if (!tier.TryGetAmount(item, out _))
                {
                    missing.Add(item);
                }
            }

            missing.Sort();
            foreach (ItemId item in missing)
            {
                errors.Add(ContentErrorCode.OrderMismatch, path + ".amounts." + item.Value, $"The tier names no amount for '{item}' of '{owners[item]}'.");
            }
        }

        /// <summary>
        /// A tier has at most <see cref="_maxShapes"/> shapes for the kinds range given: Σ over the kinds counts k of the sums, over every set
        /// of k merchants, of the product of (2^goods − 1). Counted by the elementary symmetric sums of those weights.
        /// </summary>
        private static void CheckShapeCount(OrdersDefinition orders, OrderTierDefinition tier, ValueRange kinds, string path, ContentErrorList errors)
        {
            var sums = new long[tier.Merchants.Count + 1];
            sums[0] = 1;
            int seen = 0;
            foreach (MerchantId id in tier.Merchants)
            {
                if (!orders.TryGetMerchant(id, out MerchantDefinition? merchant) || merchant.Items.Count == 0 || merchant.Items.Count > _maxMerchantGoods)
                {
                    continue;
                }

                long weight = (1L << merchant.Items.Count) - 1;
                seen++;
                for (int count = seen; count >= 1; count--)
                {
                    sums[count] = System.Math.Min(_maxShapes + 1, checked(sums[count] + (sums[count - 1] * weight)));
                }
            }

            long shapes = 0;
            for (long count = System.Math.Max(1, kinds.Min); count <= System.Math.Min(kinds.Max, seen); count++)
            {
                shapes += sums[count];
            }

            if (shapes > _maxShapes)
            {
                errors.Add(ContentErrorCode.InvalidValue, path, $"The tier has more than {_maxShapes} shapes (sets of merchants and their goods).");
            }
        }

        /// <summary>The caravan's kinds, factor, markup and decorations.</summary>
        private static void CheckCaravan(ContentDraft draft, CaravanDefinition caravan, ContentErrorList errors)
        {
            CheckRange(caravan.Kinds, 1, int.MaxValue, "orders.caravan.kinds", "A caravan mixes at least 1 kind.", errors);
            if (caravan.AmountFactor < 1 || caravan.AmountFactor > 1000)
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.caravan.amountFactor", "The caravan's factor is 1 to 1 000.");
            }

            if (caravan.MarkupPermille < _minMarkupPermille || caravan.MarkupPermille > _maxMarkupPermille)
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.caravan.markupPermille", "A markup is 1 000 to 100 000 ‰.");
            }

            if (caravan.DecorationEvery < 0 || (caravan.DecorationEvery > 0 && caravan.Decorations.Count == 0))
            {
                errors.Add(ContentErrorCode.InvalidValue, "orders.caravan.decorationEvery", "It is 0 (never), or the caravan lists decorations to bring.");
            }

            var known = new HashSet<DecorationId>();
            foreach (DecorationDefinition decoration in draft.Decorations)
            {
                known.Add(decoration.Id);
            }

            foreach (DecorationId decoration in caravan.Decorations)
            {
                if (!known.Contains(decoration))
                {
                    errors.Add(ContentErrorCode.UnknownReference, "orders.caravan.decorations." + decoration.Value, $"There is no decoration '{decoration}'.");
                }
            }
        }

        /// <summary>Whether the prices list the good (a listed price below 1 is reported with the prices).</summary>
        private static bool HasPrice(OrdersDefinition orders, ItemId item)
        {
            foreach (ItemQuantity price in orders.Prices)
            {
                if (price.Item == item)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A good is a known item and not the currency; reports and returns false otherwise.</summary>
        private static bool CheckGood(ContentDraft draft, ItemId item, string path, ContentErrorList errors)
        {
            if (!draft.ItemsById.TryGetValue(item, out ItemDefinition? definition))
            {
                errors.Add(ContentErrorCode.UnknownReference, path, $"There is no item '{item}'.");
                return false;
            }

            if (definition.IsCurrency)
            {
                errors.Add(ContentErrorCode.InvalidCurrencyUse, path, "An order asks for goods, never the currency.");
                return false;
            }

            return true;
        }

        /// <summary>Every level of the order building stores the good, so a finished one always gives the generator a limit.</summary>
        private static void CheckStore(ContentDraft draft, OrdersDefinition orders, ItemId item, string path, ContentErrorList errors)
        {
            if (!draft.BuildingsById.TryGetValue(orders.Building, out BuildingDefinition? building))
            {
                return;
            }

            foreach (BuildingLevelDefinition level in building.Levels)
            {
                if (!level.TryGetStorageLimit(item, out long limit) || limit < 1)
                {
                    errors.Add(ContentErrorCode.OrderMismatch, path, $"Level {level.Level} of '{orders.Building}' doesn't store '{item}'.");
                    return;
                }
            }
        }

        /// <summary>Reports a range outside <paramref name="low"/>..<paramref name="high"/> or with its bounds the wrong way round.</summary>
        private static void CheckRange(ValueRange range, long low, long high, string path, string message, ContentErrorList errors)
        {
            if (range.Min < low || range.Max > high || range.Min > range.Max)
            {
                errors.Add(ContentErrorCode.InvalidValue, path, message);
            }
        }
    }
}
