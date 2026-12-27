#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// The merchant orders and the daily caravan (M1-05, <c>04</c> section 21, <c>29</c> → Merchant orders and the caravan): the building whose
    /// store fills orders, the board's slots, the caravan's day, the reference prices, the merchants, the tiers and the caravan.
    /// </summary>
    public sealed class OrdersDefinition
    {
        /// <summary>Every merchant by id, for <see cref="TryGetMerchant"/>; only looked up, never iterated.</summary>
        private readonly Dictionary<MerchantId, MerchantDefinition> _merchantsById = new Dictionary<MerchantId, MerchantDefinition>();

        /// <summary>Creates the section from values the shape phase has read; the rule phase checks them before the content is made.</summary>
        internal OrdersDefinition(
            BuildingTypeId building,
            int slots,
            long daySeconds,
            long dayStartSecond,
            IReadOnlyList<ItemQuantity> prices,
            IReadOnlyList<MerchantDefinition> merchants,
            MerchantId mixer,
            IReadOnlyList<OrderTierDefinition> tiers,
            CaravanDefinition caravan,
            long shapeBudget,
            int smallOrderSharePermille,
            long storageReserve)
        {
            ShapeBudget = shapeBudget;
            SmallOrderSharePermille = smallOrderSharePermille;
            StorageReserve = storageReserve;
            Building = building;
            Slots = slots;
            DaySeconds = daySeconds;
            DayStartSecond = dayStartSecond;
            Prices = prices ?? throw new ArgumentNullException(nameof(prices));
            Merchants = merchants ?? throw new ArgumentNullException(nameof(merchants));
            Mixer = mixer;
            Tiers = tiers ?? throw new ArgumentNullException(nameof(tiers));
            Caravan = caravan ?? throw new ArgumentNullException(nameof(caravan));
            for (int index = 0; index < merchants.Count; index++)
            {
                // The first merchant with an id wins: a duplicate is reported by its rule and never reaches a made content.
                if (!_merchantsById.ContainsKey(merchants[index].Id))
                {
                    _merchantsById.Add(merchants[index].Id, merchants[index]);
                }
            }
        }

        /// <summary>The building type whose store fills orders; the city's first finished one opens the board.</summary>
        public BuildingTypeId Building { get; }

        /// <summary>How many orders the board shows at once.</summary>
        public int Slots { get; }

        /// <summary>The length of a caravan day in seconds.</summary>
        public long DaySeconds { get; }

        /// <summary>The second of the UTC day at which a caravan day starts.</summary>
        public long DayStartSecond { get; }

        /// <summary>The reference price of each good an order may ask for (coins per unit), in file order.</summary>
        public IReadOnlyList<ItemQuantity> Prices { get; }

        /// <summary>Every merchant, in file order.</summary>
        public IReadOnlyList<MerchantDefinition> Merchants { get; }

        /// <summary>The merchant who asks for two or more merchants' kinds in one order.</summary>
        public MerchantId Mixer { get; }

        /// <summary>The tiers, in file order (the rules make it ascending by <see cref="OrderTierDefinition.FromChapter"/>, the first from 1).</summary>
        public IReadOnlyList<OrderTierDefinition> Tiers { get; }

        /// <summary>The daily caravan.</summary>
        public CaravanDefinition Caravan { get; }

        /// <summary>Each kinds count's share of a tier's order space, split evenly among its shapes (<c>04</c> section 21).</summary>
        public long ShapeBudget { get; }

        /// <summary>Target board share in permille for cards whose quantities are all in their lower thirds. Zero uses the original distribution.</summary>
        public int SmallOrderSharePermille { get; }

        /// <summary>Units of each good's effective store limit held free when generating a card. Zero preserves legacy content.</summary>
        public long StorageReserve { get; }

        /// <summary>Looks up a merchant by id.</summary>
        /// <param name="id">The merchant's id.</param>
        /// <param name="merchant">The merchant, when the content has it.</param>
        /// <returns>True when the content has the merchant.</returns>
        public bool TryGetMerchant(MerchantId id, [NotNullWhen(true)] out MerchantDefinition? merchant) => _merchantsById.TryGetValue(id, out merchant);

        /// <summary>The reference price of a good, or 0 when the content has none for it.</summary>
        /// <param name="item">The good.</param>
        /// <returns>Coins per unit.</returns>
        public long PriceOf(ItemId item)
        {
            for (int index = 0; index < Prices.Count; index++)
            {
                if (Prices[index].Item == item)
                {
                    return Prices[index].Quantity;
                }
            }

            return 0;
        }

        /// <summary>The tier of a chapter: the last whose first chapter is at most it (chapter 0, before the first opens, counts as 1).</summary>
        /// <param name="chapter">The open chapter.</param>
        /// <returns>The tier.</returns>
        public OrderTierDefinition TierFor(int chapter)
        {
            int number = Math.Max(chapter, 1);
            OrderTierDefinition tier = Tiers[0];
            for (int index = 1; index < Tiers.Count; index++)
            {
                if (Tiers[index].FromChapter <= number)
                {
                    tier = Tiers[index];
                }
            }

            return tier;
        }
    }
}
