#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// One order tier (M1-05, a row of <c>29</c> → Merchant orders): from its chapter on, which merchants ask, how many of their kinds one order
    /// mixes, the amounts and markup band, and the wait before an emptied slot refills.
    /// </summary>
    public sealed class OrderTierDefinition
    {
        /// <summary>Creates a tier from values the shape phase has read.</summary>
        internal OrderTierDefinition(
            int fromChapter, IReadOnlyList<MerchantId> merchants, ValueRange kinds, IReadOnlyList<OrderAmount> amounts, ValueRange markupPermille, long refillSeconds)
        {
            FromChapter = fromChapter;
            Merchants = merchants ?? throw new ArgumentNullException(nameof(merchants));
            Kinds = kinds;
            Amounts = amounts ?? throw new ArgumentNullException(nameof(amounts));
            MarkupPermille = markupPermille;
            RefillSeconds = refillSeconds;
        }

        /// <summary>The first chapter the tier applies to (chapter 0, before the first opens, counts as 1).</summary>
        public int FromChapter { get; }

        /// <summary>The merchants with goods of their own who ask in this tier, in file order (the generator's draw order).</summary>
        public IReadOnlyList<MerchantId> Merchants { get; }

        /// <summary>How many merchants' kinds one order mixes.</summary>
        public ValueRange Kinds { get; }

        /// <summary>The amount range of every good of the tier's merchants, in file order.</summary>
        public IReadOnlyList<OrderAmount> Amounts { get; }

        /// <summary>The markup band, in permille of the reference price.</summary>
        public ValueRange MarkupPermille { get; }

        /// <summary>The seconds an emptied slot waits before a new order appears in it.</summary>
        public long RefillSeconds { get; }

        /// <summary>The amount range of a good in this tier.</summary>
        /// <param name="item">The good.</param>
        /// <param name="range">Its range, when the tier has one.</param>
        /// <returns>True when the tier names the good.</returns>
        public bool TryGetAmount(ItemId item, out ValueRange range)
        {
            for (int index = 0; index < Amounts.Count; index++)
            {
                if (Amounts[index].Item == item)
                {
                    range = Amounts[index].Range;
                    return true;
                }
            }

            range = default;
            return false;
        }
    }
}
