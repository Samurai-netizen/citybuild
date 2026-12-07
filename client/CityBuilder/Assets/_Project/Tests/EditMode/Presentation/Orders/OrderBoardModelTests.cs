#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Orders;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Orders
{
    /// <summary>
    /// The order board's words (M1-05, spec part C): per card what the Trading Post's store holds against what is asked, Fulfil only when it
    /// holds everything (with the reason when not), the refill and caravan countdowns from the display clock, "send goods" for a missing good,
    /// and how many cards are ready for the HUD's mark. The board is the snapshot's (<see cref="OrdersSnapshot"/>); the store is the display
    /// city's.
    /// </summary>
    public sealed class OrderBoardModelTests
    {
        /// <summary>The display city's clock in every test.</summary>
        private const long Clock = 5_000;

        /// <summary>The Trading Post's id in most tests.</summary>
        private const int Post = 2;

        /// <summary>The real Era I content of the fixtures.</summary>
        private readonly GameContent _content = CityTestData.Content();

        /// <summary>
        /// An open board lists its slots in slot order: each card names its merchant (with initials for the placeholder portrait), each good
        /// with what the store holds against what is asked, and the price in coins.
        /// </summary>
        [Test]
        public void Create_OpenBoard_ShowsEachCardsMerchantGoodsAndPrice()
        {
            OrderBoardModel board = Create(Board(), City(TradingPost(Post, logs: 20, planks: 10)));

            Assert.That(board.IsOpen, Is.True);
            Assert.That(board.Slots.Select(card => (card.Slot, card.Number, card.IsEmpty)), Is.EqualTo(new[] { ((int?)0, 1L, false), (1, 2L, false), (2, 0L, true) }));
            OrderCardModel first = board.Slots[0];
            Assert.That((first.MerchantName, first.Initials, first.PriceText, first.IsCaravan, first.ShowsDismiss), Is.EqualTo(("Hob the Woodmonger", "HW", "163 Coins", false, true)));
            Assert.That(first.Goods.Select(good => good.Text), Is.EqualTo(new[] { "20 / 15 Logs", "10 / 17 Planks" }));
        }

        /// <summary>A goods row shows the good's name and its amount held against asked apart (the kit's goods row, CR-0014-T2).</summary>
        [Test]
        public void Create_OpenBoard_EachGoodHasItsNameAndAmountApart()
        {
            OrderBoardModel board = Create(Board(), City(TradingPost(Post, logs: 20, planks: 10)));

            Assert.That(board.Slots[0].Goods.Select(good => (good.Name, good.AmountText)), Is.EqualTo(new[] { ("Logs", "20 / 15"), ("Planks", "10 / 17") }));
        }

        /// <summary>
        /// Fulfil works only for a card whose every good the store holds; a short card says which good is missing, and only the missing good
        /// offers "send goods" to the Trading Post.
        /// </summary>
        [Test]
        public void Create_StoreShort_FulfilOffWithTheMissingGoodAndSendGoods()
        {
            OrderBoardModel board = Create(Board(), City(TradingPost(Post, logs: 20, planks: 10)));

            OrderCardModel shortCard = board.Slots[0];
            OrderCardModel ready = board.Slots[1];
            Assert.That((ready.CanFulfil, ready.FulfilEnabled, ready.FulfilNote, ready.TradingPostId), Is.EqualTo((true, true, string.Empty, (int?)Post)));
            Assert.That((shortCard.CanFulfil, shortCard.FulfilEnabled, shortCard.FulfilNote), Is.EqualTo((false, false, "Not enough Planks")));
            Assert.That(shortCard.Goods.Select(good => (good.ItemId, good.IsShort, good.SendGoodsTargetId)), Is.EqualTo(new[] { ("logs", false, (int?)null), ("planks", true, (int?)Post) }));
            Assert.That(shortCard.DismissEnabled, Is.True, "a short card can still be sent away");
        }

        /// <summary>A card names its merchant's content id, for the portrait.</summary>
        [Test]
        public void Create_Card_NamesItsMerchantId()
        {
            OrderBoardModel board = Create(Board(), City(TradingPost(Post)));

            Assert.That((board.Slots[0].MerchantId, board.Caravan!.MerchantId, board.Slots[2].MerchantId), Is.EqualTo(("woodmonger", "river_trader", string.Empty)));
        }

        /// <summary>
        /// "Send goods" of a missing good comes from the building that holds the most of it (the lowest id on a tie), never a Trading Post the
        /// card is compared with; with no such building the good offers no source.
        /// </summary>
        [Test]
        public void Create_MissingGood_SendGoodsComesFromTheBuildingWithTheMost()
        {
            Building sawmill = Producer(7, "sawmill", planks: 6);
            Building warehouse = Producer(8, "warehouse", planks: 9);
            Building other = Producer(9, "warehouse", planks: 9);

            OrderGoodModel planks = Create(Board(), City(TradingPost(Post, logs: 20, planks: 3), sawmill, warehouse, other)).Slots[0].Goods[1];
            OrderGoodModel none = Create(Board(), City(TradingPost(Post, logs: 20, planks: 3))).Slots[0].Goods[1];

            Assert.That((planks.SendGoodsSourceId, planks.SendGoodsTargetId), Is.EqualTo(((int?)8, (int?)Post)));
            Assert.That((none.SendGoodsSourceId, none.SendGoodsTargetId), Is.EqualTo(((int?)null, (int?)Post)));
            Assert.That(none.CanSendGoods, Is.False);
            Assert.That(planks.CanSendGoods, Is.True);
        }

        /// <summary>An empty slot counts down to its refill second on the display clock; once that second has passed it waits for the server.</summary>
        [Test]
        public void Create_EmptySlot_CountsDownToItsRefill()
        {
            OrderCardModel waiting = Create(Board(), City(TradingPost(Post))).Slots[2];
            OrderCardModel due = Create(Board(), City(TradingPost(Post), clock: Clock + 800)).Slots[2];

            Assert.That((waiting.RefillText, waiting.Goods.Count, waiting.FulfilEnabled, waiting.ShowsDismiss), Is.EqualTo(("New order in 12m 5s", 0, false, false)));
            Assert.That(due.RefillText, Is.EqualTo(OrderBoardModel.RefillDueText));
        }

        /// <summary>The caravan is a card without a slot or a dismiss, names the decoration it brings, and the next one counts down.</summary>
        [Test]
        public void Create_Caravan_HasNoSlotNamesItsDecorationAndTheNextCountsDown()
        {
            OrderBoardModel board = Create(Board(), City(TradingPost(Post, logs: 40, planks: 40)));

            OrderCardModel caravan = board.Caravan!;
            Assert.That(
                (caravan.Slot, caravan.IsCaravan, caravan.Number, caravan.MerchantName, caravan.PriceText, caravan.DecorationText, caravan.ShowsDismiss, caravan.FulfilEnabled),
                Is.EqualTo(((int?)null, true, 1L, "Sadko the River Trader", "560 Coins", "+ Bench", false, true)));
            Assert.That(board.NextCaravanText, Is.EqualTo("Next caravan in 19h 2m 5s"));
        }

        /// <summary>A board card brings no decoration: its decoration text is empty.</summary>
        [Test]
        public void Create_BoardOrder_HasNoDecorationText()
        {
            Assert.That(Create(Board(), City(TradingPost(Post))).Slots[0].DecorationText, Is.Empty);
        }

        /// <summary>A closed board and an answer without one show no cards and say how the board opens; nothing is ready.</summary>
        [Test]
        public void Create_ClosedOrMissingBoard_SaysHowItOpens()
        {
            var closed = new OrdersSnapshot(false, Array.Empty<OrderSlot>(), null, null, 0);

            foreach (OrderBoardModel board in new[] { Create(closed, City()), Create(null, City()) })
            {
                Assert.That((board.IsOpen, board.Slots.Count, board.Caravan, board.ReadyCount, board.ClosedText), Is.EqualTo((false, 0, (OrderCardModel?)null, 0, OrderBoardModel.ClosedBoardText)));
            }
        }

        /// <summary>The card whose fulfil is on its way has both buttons off with a note; the other cards keep theirs.</summary>
        [Test]
        public void Create_FulfilOnItsWay_TurnsThatCardOff()
        {
            CityState city = City(TradingPost(Post, logs: 40, planks: 40));

            OrderBoardModel board = Create(Board(), city, pending: new[] { CommandIntent.FulfilOrder(Post, 1, 2) });

            Assert.That((board.Slots[1].FulfilEnabled, board.Slots[1].DismissEnabled, board.Slots[1].FulfilNote), Is.EqualTo((false, false, OrderBoardModel.FulfillingText)));
            Assert.That((board.Slots[0].FulfilEnabled, board.Caravan!.FulfilEnabled), Is.EqualTo((true, true)));
        }

        /// <summary>A dismiss on its way turns its card off with its own note.</summary>
        [Test]
        public void Create_DismissOnItsWay_TurnsThatCardOff()
        {
            OrderBoardModel board = Create(Board(), City(TradingPost(Post, logs: 40, planks: 40)), pending: new[] { CommandIntent.DismissOrder(0, 1) });

            Assert.That((board.Slots[0].FulfilEnabled, board.Slots[0].DismissEnabled, board.Slots[0].FulfilNote), Is.EqualTo((false, false, OrderBoardModel.SendingAwayText)));
        }

        /// <summary>
        /// Only a card whose fulfil or dismiss is on its way is busy, so the screen shows its note as news, not in the warning red of a short
        /// card or a refused connection.
        /// </summary>
        [Test]
        public void Create_ACommandOnItsWay_MarksOnlyThatCardBusy()
        {
            CityState city = City(TradingPost(Post, logs: 16, planks: 40));

            OrderBoardModel board = Create(Board(), city, pending: new[] { CommandIntent.DismissOrder(0, 1) });
            OrderBoardModel offline = Create(Board(), city, availability: CommandAvailability.For(ConnectionState.Offline));

            Assert.That(board.Slots.Select(card => card.IsBusy), Is.EqualTo(new[] { true, false, false }));
            Assert.That((board.Slots[1].FulfilNote, board.Caravan!.IsBusy), Is.EqualTo(("Not enough Logs", false)));
            Assert.That(offline.Slots.Select(card => card.IsBusy), Is.All.False);
        }

        /// <summary>
        /// Without a finished Trading Post, or opened for a building that is no finished Trading Post (one demolished under the open sheet),
        /// Fulfil is off with the server's sentence, a short good offers no Send, and nothing is ready (M1-05 edge-case review).
        /// </summary>
        [Test]
        public void Create_NoFinishedTradingPost_TurnsFulfilOffWithTheReason()
        {
            CityState city = City(TradingPost(Post, logs: 40, planks: 40), Producer(5, "sawmill", planks: 30));

            foreach (OrderBoardModel board in new[] { Create(Board(), City(Producer(5, "sawmill", planks: 30))), Create(Board(), city, tradingPostId: 5) })
            {
                Assert.That(board.Slots.Take(2).Select(card => (card.FulfilEnabled, card.FulfilNote, card.TradingPostId)), Is.All.EqualTo((false, OrderBoardModel.NoTradingPostText, (int?)null)));
                Assert.That(board.Slots[0].Goods.Any(good => good.CanSendGoods), Is.False);
                Assert.That(board.ReadyCount, Is.EqualTo(0));
            }
        }

        /// <summary>While the connection forbids commands every button is off with its reason; the HUD still counts the ready cards.</summary>
        [Test]
        public void Create_Offline_TurnsEveryButtonOffWithTheReason()
        {
            OrderBoardModel board = Create(Board(), City(TradingPost(Post, logs: 40, planks: 40)), availability: CommandAvailability.For(ConnectionState.Offline));

            Assert.That(board.Slots.Take(2).Concat(new[] { board.Caravan! }).Select(card => (card.FulfilEnabled, card.DismissEnabled, card.FulfilNote)), Is.All.EqualTo((false, false, CommandAvailability.OfflineReason)));
            Assert.That(board.ReadyCount, Is.EqualTo(3));
        }

        /// <summary>A paused Trading Post can't trade: Fulfil is off with the server's sentence, and nothing is ready.</summary>
        [Test]
        public void Create_PausedTradingPost_SaysResumeIt()
        {
            OrderBoardModel board = Create(Board(), City(TradingPost(Post, logs: 40, planks: 40, paused: true)));

            Assert.That((board.Slots[1].FulfilEnabled, board.Slots[1].FulfilNote, board.ReadyCount), Is.EqualTo((false, "Resume the Trading Post to trade", 0)));
        }

        /// <summary>Without a finished Trading Post (one still being built) no card can be fulfilled, and no good offers "send goods".</summary>
        [Test]
        public void Create_NoFinishedTradingPost_SaysOnlyAFinishedOneTrades()
        {
            Building site = new Building(Post, new BuildingTypeId("trading_post"), 4, 6, 1, 0, BuildingPhase.Constructing, 0, 9_000, 0, 0, 0, 0);

            OrderCardModel card = Create(Board(), City(site)).Slots[1];

            Assert.That((card.FulfilEnabled, card.FulfilNote, card.TradingPostId), Is.EqualTo((false, "Only a finished Trading Post can trade", (int?)null)));
            Assert.That(card.Goods.Select(good => good.SendGoodsTargetId), Is.All.Null);
        }

        /// <summary>
        /// The inspector compares the cards with its own Trading Post's store; the menu compares each card with the first finished one (by id)
        /// that holds all of it, else the first finished one.
        /// </summary>
        [Test]
        public void Create_TwoTradingPosts_TheInspectorsOrTheFirstThatHoldsTheCard()
        {
            CityState city = City(TradingPost(Post), TradingPost(5, logs: 40, planks: 40));

            OrderCardModel inspector = Create(Board(), city, tradingPostId: Post).Slots[1];
            OrderCardModel menu = Create(Board(), city).Slots[1];
            OrderCardModel menuShort = Create(Board(), City(TradingPost(Post), TradingPost(5, logs: 1))).Slots[1];

            Assert.That((inspector.FulfilEnabled, inspector.TradingPostId), Is.EqualTo((false, (int?)Post)));
            Assert.That((menu.FulfilEnabled, menu.TradingPostId), Is.EqualTo((true, (int?)5)));
            Assert.That((menuShort.FulfilEnabled, menuShort.TradingPostId), Is.EqualTo((false, (int?)Post)));
        }

        /// <summary>The HUD's count is the cards (caravan included) a Trading Post can fulfil now.</summary>
        [Test]
        public void Create_ReadyCount_CountsTheCardsTheStoreHolds()
        {
            Assert.That(Create(Board(), City(TradingPost(Post, logs: 20, planks: 10))).ReadyCount, Is.EqualTo(1));
            Assert.That(Create(Board(), City(TradingPost(Post, logs: 40, planks: 40))).ReadyCount, Is.EqualTo(3));
        }

        /// <summary>Makes the model with the defaults of these tests.</summary>
        private OrderBoardModel Create(
            OrdersSnapshot? orders, CityState city, int? tradingPostId = null, IReadOnlyList<CommandIntent>? pending = null, CommandAvailability availability = default)
        {
            return OrderBoardModel.Create(_content, orders, city, tradingPostId, pending ?? Array.Empty<CommandIntent>(), availability);
        }

        /// <summary>
        /// The board of these tests, as the recorded open board (M1-05 fixtures): slot 0 order 1 (15 logs, 17 planks, 163), slot 1 order 2 (17
        /// logs, 10 planks, 110), slot 2 empty until 725 s after the clock; caravan 1 (40 logs, 40 planks, 560, a bench); the next caravan in
        /// 19 h 2 m 5 s.
        /// </summary>
        private static OrdersSnapshot Board()
        {
            var slots = new[]
            {
                new OrderSlot(Order(1, "woodmonger", 15, 17, 163)),
                new OrderSlot(Order(2, "woodmonger", 17, 10, 110)),
                new OrderSlot(Clock + 725),
            };
            return new OrdersSnapshot(true, slots, Order(1, "river_trader", 40, 40, 560, "bench"), Clock + (19 * 3600) + 125, 1);
        }

        /// <summary>An order of logs and planks.</summary>
        private static MerchantOrder Order(long number, string merchant, long logs, long planks, long price, string? decoration = null)
        {
            var goods = new[] { new KeyValuePair<ItemId, long>(new ItemId("logs"), logs), new KeyValuePair<ItemId, long>(new ItemId("planks"), planks) };
            return new MerchantOrder(number, new MerchantId(merchant), goods, price, 4_336, decoration == null ? (DecorationId?)null : new DecorationId(decoration));
        }

        /// <summary>A finished idle Trading Post with logs and planks in its store.</summary>
        private static Building TradingPost(int id, long logs = 0, long planks = 0, bool paused = false)
        {
            var store = new List<KeyValuePair<ItemId, long>>();
            if (logs > 0)
            {
                store.Add(new KeyValuePair<ItemId, long>(new ItemId("logs"), logs));
            }

            if (planks > 0)
            {
                store.Add(new KeyValuePair<ItemId, long>(new ItemId("planks"), planks));
            }

            return new Building(id, new BuildingTypeId("trading_post"), id * 2, 6, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, store, paused: paused);
        }

        /// <summary>A finished idle building of <paramref name="typeId"/> with planks in its store.</summary>
        private static Building Producer(int id, string typeId, long planks)
        {
            var store = new[] { new KeyValuePair<ItemId, long>(new ItemId("planks"), planks) };
            return new Building(id, new BuildingTypeId(typeId), id, 10, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, store);
        }

        /// <summary>A city at the tests' clock with <paramref name="buildings"/>.</summary>
        private static CityState City(params Building[] buildings)
        {
            return City(buildings, Clock);
        }

        /// <summary>A city at <paramref name="clock"/> with one building.</summary>
        private static CityState City(Building building, long clock)
        {
            return City(new[] { building }, clock);
        }

        /// <summary>A city at <paramref name="clock"/> with <paramref name="buildings"/> and nothing else.</summary>
        private static CityState City(Building[] buildings, long clock)
        {
            return new CityState(clock, 1, 10, 0, buildings, Array.Empty<ResearchId>(), null);
        }
    }
}
