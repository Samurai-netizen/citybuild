#nullable enable

using System.Collections.Generic;

namespace CityBuilder.Client.Presentation.Orders
{
    /// <summary>
    /// One card of the order board (M1-05): a board order, an empty slot waiting to refill, or the caravan. It says who asks, each good held
    /// against asked, the price, the decoration a caravan brings, and whether Fulfil and Dismiss work, with the reason when Fulfil does not.
    /// Made by <see cref="OrderBoardModel"/>. Immutable.
    /// </summary>
    public sealed class OrderCardModel
    {
        /// <summary>Creates a card; <see cref="OrderBoardModel"/> fills every member.</summary>
        internal OrderCardModel(
            int? slot,
            long number,
            string merchantId,
            string merchantName,
            string initials,
            IReadOnlyList<OrderGoodModel> goods,
            string priceText,
            string decorationText,
            string refillText,
            int? tradingPostId,
            bool canFulfil,
            bool fulfilEnabled,
            string fulfilNote,
            bool dismissEnabled,
            bool isBusy)
        {
            Slot = slot;
            Number = number;
            MerchantId = merchantId;
            MerchantName = merchantName;
            Initials = initials;
            Goods = goods;
            PriceText = priceText;
            DecorationText = decorationText;
            RefillText = refillText;
            TradingPostId = tradingPostId;
            CanFulfil = canFulfil;
            FulfilEnabled = fulfilEnabled;
            FulfilNote = fulfilNote;
            DismissEnabled = dismissEnabled;
            IsBusy = isBusy;
        }

        /// <summary>The board slot a command names; null for the caravan.</summary>
        public int? Slot { get; }

        /// <summary>The order's number; 0 for an empty slot.</summary>
        public long Number { get; }

        /// <summary>Whether the card is the caravan.</summary>
        public bool IsCaravan => Slot == null;

        /// <summary>Whether the slot waits to refill: no order, only <see cref="RefillText"/>.</summary>
        public bool IsEmpty => Number == 0;

        /// <summary>The merchant's content id, such as <c>woodmonger</c>, for the portrait; empty for an empty slot.</summary>
        public string MerchantId { get; }

        /// <summary>The merchant's name; empty for an empty slot.</summary>
        public string MerchantName { get; }

        /// <summary>The placeholder portrait's initials (first and last word of the name), such as <c>HW</c>; empty for an empty slot.</summary>
        public string Initials { get; }

        /// <summary>The goods, in the order's order; none for an empty slot.</summary>
        public IReadOnlyList<OrderGoodModel> Goods { get; }

        /// <summary>The price, such as <c>163 Coins</c>; empty for an empty slot.</summary>
        public string PriceText { get; }

        /// <summary>The decoration a caravan brings, such as <c>+ Bench</c>; empty for none.</summary>
        public string DecorationText { get; }

        /// <summary>An empty slot's countdown, such as <c>New order in 12m 5s</c>; empty for a card.</summary>
        public string RefillText { get; }

        /// <summary>The Trading Post the card is compared with and fulfilled from, or null when no finished one stands.</summary>
        public int? TradingPostId { get; }

        /// <summary>Whether that Trading Post, finished and not paused, holds every good now (the HUD's mark counts these).</summary>
        public bool CanFulfil { get; }

        /// <summary>Whether a press on Fulfil sends the command.</summary>
        public bool FulfilEnabled { get; }

        /// <summary>Why Fulfil is off, such as <c>Not enough Planks</c>; empty when it works or the slot is empty.</summary>
        public string FulfilNote { get; }

        /// <summary>Whether a fulfil or dismiss of this card is on its way: its note is news, not a warning.</summary>
        public bool IsBusy { get; }

        /// <summary>Whether the card shows a Dismiss button: a board order, never the caravan or an empty slot.</summary>
        public bool ShowsDismiss => !IsCaravan && !IsEmpty;

        /// <summary>Whether a press on Dismiss sends the command.</summary>
        public bool DismissEnabled { get; }
    }
}
