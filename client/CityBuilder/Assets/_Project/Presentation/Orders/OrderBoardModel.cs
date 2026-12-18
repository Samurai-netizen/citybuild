#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Orders
{
    /// <summary>
    /// What the order board says (M1-05, <c>29</c> → Merchant orders and the caravan): its slots in slot order and the caravan, each card held
    /// against asked in a Trading Post's store, Fulfil only when that store holds everything (else the reason, the server's order of checks:
    /// a finished Trading Post, not paused, the goods), Dismiss for board orders, the refill and caravan countdowns on the display clock, and how
    /// many cards are ready for the HUD's mark. The cards are the snapshot's (<see cref="OrdersSnapshot"/>): the client never makes one. The
    /// stores are the display city's. Immutable. No Unity objects.
    /// </summary>
    public sealed class OrderBoardModel
    {
        /// <summary>What a closed board (or an answer without one) says.</summary>
        public static string ClosedBoardText => Loc.Get("orders.closed_board");

        /// <summary>The countdown of an empty slot whose refill second has passed.</summary>
        public static string RefillDueText => Loc.Get("orders.refill_due");

        /// <summary>The countdown of a caravan whose second has passed.</summary>
        public static string CaravanDueText => Loc.Get("orders.caravan_due");

        /// <summary>The note of the card whose fulfil is on its way.</summary>
        public static string FulfillingText => Loc.Get("orders.fulfilling");

        /// <summary>The note of the card whose dismiss is on its way.</summary>
        public static string SendingAwayText => Loc.Get("orders.sending_away");

        /// <summary>The note when no finished Trading Post stands.</summary>
        public static string NoTradingPostText => Loc.Get("error.order_building_missing");

        /// <summary>The note when the compared Trading Post is paused.</summary>
        public static string PausedText => Loc.Get("error.order_building_paused");

        /// <summary>Creates a model from its parts; use <see cref="Create"/>.</summary>
        private OrderBoardModel(bool isOpen, IReadOnlyList<OrderCardModel> slots, OrderCardModel? caravan, string nextCaravanText, int readyCount)
        {
            IsOpen = isOpen;
            Slots = slots;
            Caravan = caravan;
            NextCaravanText = nextCaravanText;
            ReadyCount = readyCount;
        }

        /// <summary>Whether the board has opened.</summary>
        public bool IsOpen { get; }

        /// <summary>What the board says while closed; empty when open.</summary>
        public string ClosedText => IsOpen ? string.Empty : ClosedBoardText;

        /// <summary>The slots' cards, in slot order; none while closed.</summary>
        public IReadOnlyList<OrderCardModel> Slots { get; }

        /// <summary>The caravan's card, or null when none is in town.</summary>
        public OrderCardModel? Caravan { get; }

        /// <summary>The next caravan's countdown, such as <c>Next caravan in 19h 2m 5s</c>; empty while closed.</summary>
        public string NextCaravanText { get; }

        /// <summary>How many cards (the caravan included) a Trading Post can fulfil now: the HUD shows its mark when above 0.</summary>
        public int ReadyCount { get; }

        /// <summary>Makes the board's words.</summary>
        /// <param name="content">The game content.</param>
        /// <param name="orders">The board of the newest snapshot, or null for an answer without one.</param>
        /// <param name="city">The display city: its clock and its Trading Posts' stores.</param>
        /// <param name="tradingPostId">The inspector's Trading Post, whose store every card is compared with; null for the menu (each card
        /// with the first finished Trading Post by id that holds all of it, else the first finished one).</param>
        /// <param name="pending">The commands on their way to the server.</param>
        /// <param name="availability">Whether a command may be sent now.</param>
        /// <exception cref="ArgumentNullException"><paramref name="content"/>, <paramref name="city"/> or <paramref name="pending"/> is null.</exception>
        public static OrderBoardModel Create(
            GameContent content, OrdersSnapshot? orders, CityState city, int? tradingPostId, IReadOnlyList<CommandIntent> pending, CommandAvailability availability)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (pending == null)
            {
                throw new ArgumentNullException(nameof(pending));
            }

            if (orders == null || !orders.IsOpen || content.Orders == null)
            {
                return new OrderBoardModel(false, Array.Empty<OrderCardModel>(), null, string.Empty, 0);
            }

            List<Building> posts = TradingPosts(city, content.Orders.Building, tradingPostId);
            var slots = new List<OrderCardModel>(orders.Slots.Count);
            int ready = 0;
            for (int index = 0; index < orders.Slots.Count; index++)
            {
                OrderSlot slot = orders.Slots[index];
                OrderCardModel card = slot.Order == null
                    ? EmptySlot(index, slot.RefillAt!.Value, city.Clock)
                    : Card(content, city, slot.Order, index, posts, pending, availability);
                ready += card.CanFulfil ? 1 : 0;
                slots.Add(card);
            }

            OrderCardModel? caravan = orders.Caravan == null ? null : Card(content, city, orders.Caravan, null, posts, pending, availability);
            ready += caravan != null && caravan.CanFulfil ? 1 : 0;
            string next = orders.NextCaravanAt == null
                ? string.Empty
                : orders.NextCaravanAt.Value > city.Clock ? Loc.Format("orders.next_caravan_in", DurationText.Format(orders.NextCaravanAt.Value - city.Clock)) : CaravanDueText;
            return new OrderBoardModel(true, slots, caravan, next, ready);
        }

        /// <summary>
        /// The finished Trading Posts the cards may be compared with, by id: only the inspector's when <paramref name="tradingPostId"/> is set
        /// (none when it is no finished Trading Post).
        /// </summary>
        private static List<Building> TradingPosts(CityState city, BuildingTypeId type, int? tradingPostId)
        {
            var posts = new List<Building>();
            foreach (Building building in city.Buildings)
            {
                if (building.TypeId == type && building.IsBuilt && (tradingPostId == null || building.Id == tradingPostId.Value))
                {
                    posts.Add(building);
                }
            }

            posts.Sort((left, right) => left.Id.CompareTo(right.Id));
            return posts;
        }

        /// <summary>The card of an empty slot: its countdown to the refill second, and no buttons.</summary>
        private static OrderCardModel EmptySlot(int slot, long refillAt, long clock)
        {
            string text = refillAt > clock ? Loc.Format("orders.new_order_in", DurationText.Format(refillAt - clock)) : RefillDueText;
            return new OrderCardModel(
                slot, 0, string.Empty, string.Empty, string.Empty, Array.Empty<OrderGoodModel>(), string.Empty, string.Empty, text, null, false, false, string.Empty, false, false);
        }

        /// <summary>The card of a board order (<paramref name="slot"/> set) or of the caravan (null).</summary>
        private static OrderCardModel Card(
            GameContent content, CityState city, MerchantOrder order, int? slot, List<Building> posts, IReadOnlyList<CommandIntent> pending, CommandAvailability availability)
        {
            Building? post = Compared(posts, order);
            bool holdsAll = post != null && Holds(post, order);
            bool canFulfil = holdsAll && !post!.Paused;
            var goods = new OrderGoodModel[order.Goods.Count];
            var missing = new StringBuilder();
            for (int index = 0; index < goods.Length; index++)
            {
                ItemQuantity good = order.Goods[index];
                long held = post == null ? 0 : post.GetStock(good.Item);
                bool isShort = held < good.Quantity;
                string name = ItemText.ItemName(content, good.Item);
                goods[index] = isShort && post != null
                    ? new OrderGoodModel(good.Item.Value, name, held, good.Quantity, post.Id, Source(city, good.Item, post.Id))
                    : new OrderGoodModel(good.Item.Value, name, held, good.Quantity, null, null);
                if (isShort)
                {
                    if (missing.Length > 0)
                    {
                        missing.Append(", ");
                    }

                    missing.Append(name);
                }
            }

            CommandKind? onItsWay = PendingKind(pending, slot, order.Number);
            string missingText = missing.Length == 0 ? string.Empty : Loc.Format("build.hint.not_enough", missing.ToString());
            string note = onItsWay == CommandKind.FulfilOrder ? FulfillingText
                : onItsWay == CommandKind.DismissOrder ? SendingAwayText
                : !availability.IsAllowed ? availability.Reason
                : post == null ? NoTradingPostText
                : post.Paused ? PausedText
                : missingText;
            bool buttonsOn = onItsWay == null && availability.IsAllowed;
            string fallbackMerchant = content.Orders!.TryGetMerchant(order.Merchant, out MerchantDefinition? merchant) ? merchant.Name : order.Merchant.Value;
            string merchantName = Loc.MerchantName(order.Merchant.Value, fallbackMerchant);
            return new OrderCardModel(
                slot,
                order.Number,
                order.Merchant.Value,
                merchantName,
                Initials(merchantName),
                goods,
                order.Price.ToString(CultureInfo.InvariantCulture) + " " + ItemText.ItemName(content, content.Currency),
                DecorationText(content, order.Decoration),
                string.Empty,
                post?.Id,
                canFulfil,
                buttonsOn && canFulfil,
                note,
                buttonsOn && slot != null,
                onItsWay != null);
        }

        /// <summary>The Trading Post a card is compared with: the first not paused that holds all of it, else the first; null when none stands.</summary>
        private static Building? Compared(List<Building> posts, MerchantOrder order)
        {
            for (int index = 0; index < posts.Count; index++)
            {
                if (!posts[index].Paused && Holds(posts[index], order))
                {
                    return posts[index];
                }
            }

            return posts.Count > 0 ? posts[0] : null;
        }

        /// <summary>The finished building other than <paramref name="targetId"/> that holds the most of <paramref name="item"/> (lowest id on a tie), or null when none holds any.</summary>
        private static int? Source(CityState city, ItemId item, int targetId)
        {
            Building? best = null;
            foreach (Building building in city.Buildings)
            {
                long stock = building.GetStock(item);
                if (building.Id != targetId && building.IsBuilt && stock > 0
                    && (best == null || stock > best.GetStock(item) || (stock == best.GetStock(item) && building.Id < best.Id)))
                {
                    best = building;
                }
            }

            return best?.Id;
        }

        /// <summary>Whether <paramref name="post"/>'s store holds every good of <paramref name="order"/>.</summary>
        private static bool Holds(Building post, MerchantOrder order)
        {
            for (int index = 0; index < order.Goods.Count; index++)
            {
                if (post.GetStock(order.Goods[index].Item) < order.Goods[index].Quantity)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The kind of the fulfil or dismiss on its way for the card, or null when none is.</summary>
        private static CommandKind? PendingKind(IReadOnlyList<CommandIntent> pending, int? slot, long number)
        {
            for (int index = 0; index < pending.Count; index++)
            {
                CommandIntent intent = pending[index];
                if ((intent.Kind == CommandKind.FulfilOrder || intent.Kind == CommandKind.DismissOrder) && intent.OrderSlot == slot && intent.OrderNumber == number)
                {
                    return intent.Kind;
                }
            }

            return null;
        }

        /// <summary>What a caravan's decoration adds to the card, such as <c>+ Bench</c>; empty for none.</summary>
        private static string DecorationText(GameContent content, DecorationId? decoration)
        {
            if (decoration == null)
            {
                return string.Empty;
            }

            return "+ " + Loc.DecorationName(content, decoration.Value);
        }

        /// <summary>The placeholder portrait's initials: the first letters of the name's first and last words, upper case (<c>HW</c>).</summary>
        private static string Initials(string name)
        {
            string[] words = name.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                return string.Empty;
            }

            string first = words[0].Substring(0, 1);
            return (words.Length == 1 ? first : first + words[words.Length - 1].Substring(0, 1)).ToUpperInvariant();
        }
    }
}
