#nullable enable

namespace CityBuilder.Client.Presentation.Orders
{
    /// <summary>
    /// One good of an order card (M1-05): what the compared Trading Post's store holds against what the card asks, and where "send goods"
    /// sends a missing good. Made by <see cref="OrderBoardModel"/>. Immutable.
    /// </summary>
    public sealed class OrderGoodModel
    {
        /// <summary>Creates the line.</summary>
        /// <param name="itemId">The good's item id.</param>
        /// <param name="name">The good's display name.</param>
        /// <param name="held">How much the compared Trading Post holds; 0 without one.</param>
        /// <param name="asked">How much the card asks.</param>
        /// <param name="sendGoodsTargetId">The Trading Post to send the good to when it is short, or null.</param>
        /// <param name="sendGoodsSourceId">The building "send goods" carries the good from when it is short, or null when none holds any.</param>
        public OrderGoodModel(string itemId, string name, long held, long asked, int? sendGoodsTargetId, int? sendGoodsSourceId)
        {
            ItemId = itemId;
            Name = name;
            Held = held;
            Asked = asked;
            SendGoodsTargetId = sendGoodsTargetId;
            SendGoodsSourceId = sendGoodsSourceId;
        }

        /// <summary>The good's item id, such as <c>planks</c>.</summary>
        public string ItemId { get; }

        /// <summary>The good's display name, such as <c>Planks</c>.</summary>
        public string Name { get; }

        /// <summary>How much the compared Trading Post holds.</summary>
        public long Held { get; }

        /// <summary>How much the card asks.</summary>
        public long Asked { get; }

        /// <summary>Whether the store holds less than asked.</summary>
        public bool IsShort => Held < Asked;

        /// <summary>The Trading Post a "send goods" press opens the delivery flow for, with this good; null when the good isn't short or no Trading Post stands.</summary>
        public int? SendGoodsTargetId { get; }

        /// <summary>The building "send goods" carries the good from: the one holding the most of it (lowest id on a tie), never the target; null for none.</summary>
        public int? SendGoodsSourceId { get; }

        /// <summary>Whether the line shows "send goods": the good is short, a Trading Post stands and some building holds the good.</summary>
        public bool CanSendGoods => SendGoodsTargetId != null && SendGoodsSourceId != null;

        /// <summary>The line's words, held against asked: <c>10 / 17 Planks</c>.</summary>
        public string Text => Held + " / " + Asked + " " + Name;

        /// <summary>The amount held against asked, for the goods row beside the name: <c>10 / 17</c>.</summary>
        public string AmountText => Held + " / " + Asked;
    }
}
