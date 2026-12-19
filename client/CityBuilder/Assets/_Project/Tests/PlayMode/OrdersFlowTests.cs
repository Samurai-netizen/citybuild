#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Orders;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.PlayMode
{
    /// <summary>
    /// The order board end to end in a running scene (M1-05), with the real city store, command sender and screen over a transport that answers
    /// when the test says. The city is the recorded open board (<c>snapshot-city-orders-open.json</c>) with 20 logs and 15 planks in the
    /// Trading Post (2) and 9 planks in the Scriptorium (1): cards 1 and 2 are ready, card 0 lacks planks, the caravan lacks both. The Orders
    /// button's badge counts the ready cards, Fulfil sends one <c>fulfil-order</c> however often it is pressed, Dismiss sends
    /// <c>dismiss-order</c>, Send on a missing good names the source, the Trading Post and the good, the inspector opens the board for its
    /// Trading Post, and the countdowns follow the display city's clock.
    /// </summary>
    public sealed class OrdersFlowTests
    {
        /// <summary>The object everything is made under.</summary>
        private GameObject _host = null!;

        /// <summary>The network; answers when the test says.</summary>
        private ControllableTransport _transport = null!;

        /// <summary>The city store the sender hands snapshots to and the flow follows.</summary>
        private ClientCityStore _store = null!;

        /// <summary>The command sender the buttons use.</summary>
        private CommandSender _sender = null!;

        /// <summary>The screen under test.</summary>
        private OrdersScreen _screen = null!;

        /// <summary>The flow under test.</summary>
        private OrdersFlow _flow = null!;

        /// <summary>The game content of the fixtures.</summary>
        private GameContent _content = null!;

        /// <summary>Cancels commands still open at the end of a test.</summary>
        private CancellationTokenSource _cancel = null!;

        /// <summary>Before each test: a client with the stocked recorded board and a flow over it; waits a frame for the screen's tree.</summary>
        [UnitySetUp]
        public IEnumerator CreateFlow()
        {
            ContentResponseDto contentDto = new ApiJson().Deserialize<ContentResponseDto>(Fixture("content.json"))!;
            GameContentResult built = GameContentFactory.Create(ContentMapper.ToData(contentDto));
            Assert.That(built.IsValid, Is.True);
            _content = built.Content!;
            _host = new GameObject("Test orders host");
            _store = new ClientCityStore();
            var snapshotDto = new ApiJson().Deserialize<CitySnapshotDto>(StockedBoard())!;
            Assert.That(_store.Apply(SnapshotMapper.ToSnapshot(snapshotDto).Value!), Is.True);
            _transport = new ControllableTransport();
            _sender = new CommandSender(new ApiClient("http://localhost:8080", 30, _transport, allowInsecureHttp: true), _store, CommandPolicy.Default);
            _cancel = new CancellationTokenSource();
            _screen = OrdersScreen.Create(_host.transform)!;
            _flow = new OrdersFlow(_content, _sender, _store, _screen, _cancel.Token);
            yield return null;
        }

        /// <summary>After each test: ends open commands and destroys everything.</summary>
        [TearDown]
        public void Destroy()
        {
            _flow.Dispose();
            _cancel.Cancel();
            _cancel.Dispose();
            Object.DestroyImmediate(_host);
        }

        /// <summary>The recorded open board with goods in the Trading Post (2) and planks in the Scriptorium (1).</summary>
        private static string StockedBoard()
        {
            const string post = "\"stallReason\":\"MissingInput:planks\",\"store\":{}";
            const string scriptorium = "\"stallReason\":\"NoRecipe\",\"store\":{}";
            string text = Fixture("snapshot-city-orders-open.json");
            Assert.That(text, Does.Contain(post).And.Contain(scriptorium), "the fixture changed: update this test");
            return text
                .Replace(post, "\"stallReason\":\"MissingInput:planks\",\"store\":{\"logs\":20,\"planks\":15}")
                .Replace(scriptorium, "\"stallReason\":\"NoRecipe\",\"store\":{\"planks\":9}");
        }

        /// <summary>The text of a file in <c>Tests/Fixtures</c>.</summary>
        private static string Fixture(string name)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Tests/Fixtures", name));
        }

        /// <summary>The element called <paramref name="name"/> in the screen.</summary>
        private T Q<T>(string name) where T : VisualElement
        {
            return _screen.Root!.Q<T>(name);
        }

        /// <summary>Waits, a frame at a time, until <paramref name="condition"/> holds; fails after a few seconds of frames.</summary>
        private static IEnumerator WaitUntil(Func<bool> condition)
        {
            for (int frame = 0; frame < 300 && !condition(); frame++)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True, "the condition did not hold in time");
        }

        /// <summary>The Orders button's badge counts the two ready cards; the sheet opens with the title, three slots and the caravan, and closes.</summary>
        [Test]
        public void TheBadge_CountsTheReadyCards_AndTheSheetShowsEveryCard()
        {
            Assert.That(_screen.BadgeText, Is.EqualTo("2"));
            Assert.That(Q<VisualElement>(OrdersScreen.PanelName).ClassListContains(UiKit.Hidden), Is.True);

            _screen.SetOpen(true);

            Assert.That(Q<VisualElement>(OrdersScreen.PanelName).ClassListContains(UiKit.Hidden), Is.False);
            Assert.That(Q<Label>(OrdersScreen.TitleName).text, Is.EqualTo(OrdersScreen.TitleText));
            Assert.That(Q<VisualElement>(OrdersScreen.CardsName).Query<VisualElement>(OrdersScreen.CardName).ToList().Count, Is.EqualTo(4));
            Assert.That(Q<Label>(OrdersScreen.NextCaravanName).text, Does.StartWith("Next caravan in "));
            Assert.That(_screen.FulfilButton(0)!.enabledSelf, Is.False, "card 0 lacks planks");
            Assert.That(_screen.FulfilButton(1)!.enabledSelf, Is.True);
            _screen.SetOpen(false);
            Assert.That(Q<VisualElement>(OrdersScreen.PanelName).ClassListContains(UiKit.Hidden), Is.True);
        }

        /// <summary>
        /// The running board's cards are kit cards (the caravan the active one) and each good is the kit's goods row: icon, name and amount, a short
        /// good marked short, its Send a compact button in the row (CR-0014-T2).
        /// </summary>
        [Test]
        public void TheCards_AreKitCards_WithKitGoodsRows()
        {
            _screen.SetOpen(true);
            List<VisualElement> cards = Q<VisualElement>(OrdersScreen.CardsName).Query<VisualElement>(OrdersScreen.CardName).ToList();

            Assert.That(cards.TrueForAll(card => card.ClassListContains("card")), Is.True);
            Assert.That(cards[3].ClassListContains("card--active"), Is.True, "the caravan");
            List<VisualElement> rows = cards[0].Q<VisualElement>(OrdersScreen.CardGoodsName).Query<VisualElement>(className: "goods-row").ToList();
            Assert.That(rows.Count, Is.EqualTo(2));
            VisualElement shortRow = rows.Find(row => row.ClassListContains("goods-row--short"));
            Assert.That(shortRow, Is.Not.Null, "card 0 lacks planks");
            Assert.That(shortRow.Q<Label>(UiKit.AmountName).text, Does.Match(@"^\d+ / \d+$"));
            Assert.That(shortRow.Q<Label>(UiKit.NameName).text, Is.Not.Empty);
            Button send = shortRow.Q<Button>(className: "orders-good-send");
            Assert.That(send.ClassListContains("btn--sm"), Is.True);
        }

        /// <summary>
        /// A press on a card or a good that is not there (a stale index after the board was made again) sends nothing (M1-05 edge-case review).
        /// </summary>
        [Test]
        public void Presses_OnACardOrGoodThatIsNotThere_SendNothing()
        {
            int raised = 0;
            _screen.FulfilRequested += (_, _, _) => raised++;
            _screen.DismissRequested += (_, _) => raised++;
            _screen.SendGoodsRequested += (_, _, _) => raised++;

            bool[] pressed = { _screen.PressFulfil(4), _screen.PressFulfil(-1), _screen.PressDismiss(9), _screen.PressSendGoods(0, 2), _screen.PressSendGoods(7, 0) };

            Assert.That(pressed, Is.All.False);
            Assert.That((raised, _transport.Requests.Count), Is.EqualTo((0, 0)));
        }

        /// <summary>The Orders button says Close while the sheet is open, as Build and Research do, and Orders again when it closes.</summary>
        [Test]
        public void TheToggle_SaysCloseWhileTheSheetIsOpen()
        {
            Button toggle = Q<Button>(OrdersScreen.ToggleName);

            _screen.SetOpen(true);
            string open = toggle.text;
            Assert.That(toggle.ClassListContains(UiKit.Hidden), Is.True);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = Q<Button>(OrdersScreen.CloseName);
                submit.target.SendEvent(submit);
            }
            Assert.That(_screen.IsOpen, Is.False);
            Assert.That(toggle.ClassListContains(UiKit.Hidden), Is.False);

            Assert.That((open, toggle.text), Is.EqualTo(("Close", "Orders")));
        }

        /// <summary>
        /// The owner's review of the board (text and buttons crossed the cards' edges): in the running screen every card fits the sheet's
        /// height (scaled down when it is lower, owner directive OD-17), every shown part of a card lies inside the card, and every word fits
        /// the box it is written in (a button's word stays clear of its icon).
        /// </summary>
        [UnityTest]
        public IEnumerator TheCards_FitTheSheet_AndNothingCrossesACardsEdge()
        {
            _screen.SetOpen(true);
            yield return null;
            yield return null;
            yield return null;

            var scroll = Q<ScrollView>(OrdersScreen.CardsName);
            VisualElement row = Q<VisualElement>(OrdersScreen.RowName);
            Assert.That(row.worldBound.height, Is.GreaterThan(0f), "the row is laid out");
            Assert.That(row.worldBound.xMax, Is.LessThanOrEqualTo(scroll.contentViewport.worldBound.xMax + Slack), "records fit across the vertical viewport");
            List<VisualElement> cards = row.Query<VisualElement>(OrdersScreen.CardName).ToList();
            Assert.That(cards.Count, Is.EqualTo(4));
            foreach (VisualElement card in cards)
            {
                var entry = _screen.Root!.Query<Button>(className: "ledger-entry").ToList()[cards.IndexOf(card)];
                using (var click = NavigationSubmitEvent.GetPooled())
                {
                    click.target = entry;
                    entry.SendEvent(click);
                }
                yield return null;
                yield return null;
                Assert.That(card.worldBound.height, Is.GreaterThan(0f));
                Assert.That(card.worldBound.xMax, Is.LessThanOrEqualTo(scroll.contentViewport.worldBound.xMax + Slack));
                foreach (VisualElement part in card.Query<VisualElement>().ToList())
                {
                    if (part == card || !IsShown(part, card))
                    {
                        continue;
                    }

                    string where = part.name + " (" + string.Join(" ", part.GetClasses()) + ") in " + card.Q<Label>(OrdersScreen.CardMerchantName).text;
                    Assert.That(Inside(part.worldBound, card.worldBound), Is.True, where + " crosses the card's edge: " + part.worldBound + " in " + card.worldBound);
                    if (part is TextElement words && !string.IsNullOrEmpty(words.text))
                    {
                        Vector2 needed = words.MeasureTextSize(words.text, words.contentRect.width, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
                        Assert.That(needed.x, Is.LessThanOrEqualTo(words.contentRect.width + Slack), where + ": \"" + words.text + "\" is wider than its box");
                        Assert.That(needed.y, Is.LessThanOrEqualTo(words.contentRect.height + Slack), where + ": \"" + words.text + "\" is taller than its box");
                    }
                }
            }
        }

        /// <summary>How far, in panel units, a measured edge may pass another (rounding of the layout).</summary>
        private const float Slack = 1f;

        /// <summary>Whether <paramref name="part"/> and every parent up to <paramref name="card"/> are shown and have a size.</summary>
        private static bool IsShown(VisualElement part, VisualElement card)
        {
            for (VisualElement? element = part; element != null && element != card; element = element.parent)
            {
                if (element.resolvedStyle.display == DisplayStyle.None)
                {
                    return false;
                }
            }

            return part.worldBound.width > 0f && part.worldBound.height > 0f;
        }

        /// <summary>Whether <paramref name="inner"/> lies inside <paramref name="outer"/>, give or take <see cref="Slack"/>.</summary>
        private static bool Inside(Rect inner, Rect outer)
        {
            return inner.xMin >= outer.xMin - Slack && inner.yMin >= outer.yMin - Slack && inner.xMax <= outer.xMax + Slack && inner.yMax <= outer.yMax + Slack;
        }

        /// <summary>
        /// Fulfil sends one <c>fulfil-order</c> with the Trading Post, the slot and the order number, its button is off while it is on its way,
        /// and the server's answer replaces the board.
        /// </summary>
        [UnityTest]
        public IEnumerator Fulfil_SendsOneCommand_AndTheAnswerReplacesTheBoard()
        {
            Assert.That(_screen.PressFulfil(2), Is.True);
            Assert.That(_screen.PressFulfil(2), Is.False, "the second press finds the button off");
            Assert.That(_screen.PressFulfil(0), Is.False, "a short card can't be fulfilled");
            yield return WaitUntil(() => _transport.OpenCount == 1);
            Assert.That(_transport.Requests[0].Url, Does.EndWith("/commands/fulfil-order"));
            Assert.That(_transport.Requests[0].JsonBody, Does.EndWith("\"buildingId\":2,\"slot\":2,\"orderNumber\":3}"));

            _transport.Respond(200, Fixture("snapshot-command-fulfil-order.json"));
            yield return WaitUntil(() => _sender.Pending.Count == 0);

            Assert.That(_screen.Model!.Slots[2].IsEmpty, Is.True);
            Assert.That(_screen.Model.Slots[2].RefillText, Is.EqualTo("New order in 20m"));
            Assert.That(_transport.Requests.Count, Is.EqualTo(1));
        }

        /// <summary>Dismiss sends <c>dismiss-order</c> with the slot and the number; the caravan has none.</summary>
        [UnityTest]
        public IEnumerator Dismiss_SendsDismissOrder_TheCaravanHasNone()
        {
            Assert.That(_screen.PressDismiss(3), Is.False, "the caravan can't be dismissed");
            Assert.That(_screen.PressDismiss(0), Is.True);
            yield return WaitUntil(() => _transport.OpenCount == 1);

            Assert.That(_transport.Requests[0].Url, Does.EndWith("/commands/dismiss-order"));
            Assert.That(_transport.Requests[0].JsonBody, Does.EndWith("\"slot\":0,\"orderNumber\":1}"));
            _transport.Respond(200, Fixture("snapshot-command-dismiss-order.json"));
            yield return WaitUntil(() => _sender.Pending.Count == 0);
        }

        /// <summary>Send on card 0's missing planks names the Scriptorium (the only other building with planks), the Trading Post and the good.</summary>
        [Test]
        public void SendGoods_NamesTheSourceTheTradingPostAndTheGood()
        {
            (int Source, int Target, string Item)? asked = null;
            _screen.SendGoodsRequested += (source, target, item) => asked = (source, target, item);

            Assert.That(_screen.PressSendGoods(0, 0), Is.False, "card 0 has its logs");
            Assert.That(_screen.PressSendGoods(0, 1), Is.True);

            Assert.That(asked, Is.EqualTo(((int Source, int Target, string Item)?)(1, 2, "planks")));
        }

        /// <summary>The inspector opens the board for its Trading Post; closing forgets it, so the Orders button shows the board for every post.</summary>
        [Test]
        public void OpenFor_ComparesTheCardsWithThatTradingPost_UntilClosed()
        {
            _flow.OpenFor(2);

            Assert.That(_screen.IsOpen, Is.True);
            Assert.That(_flow.TradingPostId, Is.EqualTo(2));
            _screen.SetOpen(false);
            Assert.That(_flow.TradingPostId, Is.Null);
        }

        /// <summary>While the connection forbids commands every Fulfil is off and a press sends nothing; the badge still counts.</summary>
        [Test]
        public void Offline_TurnsFulfilOff()
        {
            _flow.SetCommandAvailability(CommandAvailability.For(ConnectionState.Offline));

            Assert.That(_screen.FulfilButton(1)!.enabledSelf, Is.False);
            Assert.That(_screen.PressFulfil(1), Is.False);
            Assert.That((_transport.Requests.Count, _screen.BadgeText), Is.EqualTo((0, "2")));
        }

        /// <summary>The countdowns follow the display city's clock: a minute later the next caravan is a minute closer.</summary>
        [Test]
        public void TheCountdowns_FollowTheDisplayCity()
        {
            string before = _screen.Model!.NextCaravanText;
            CityState display = _store.Snapshot!.CopyCity();
            Simulator.Advance(display, _content, 60);

            _flow.SetDisplayCity(display);

            Assert.That(before, Is.EqualTo("Next caravan in 7h 58m 25s"));
            Assert.That(_screen.Model.NextCaravanText, Is.EqualTo("Next caravan in 7h 57m 25s"));
        }

        /// <summary>
        /// In Russian (M1-07 part B acceptance: no clipped or overflowing text in Russian), every order card still fits the sheet and every
        /// Russian merchant name, good line, note and compact button lies inside its card and its own box.
        /// </summary>
        [UnityTest]
        public IEnumerator TheCards_InRussian_FitTheSheet_AndNothingCrossesACardsEdge()
        {
            Language previous = Loc.CurrentLanguage;
            try
            {
                Loc.SetLanguage(Language.Ru);
                _screen.SetOpen(true);
                yield return null;
                yield return null;
                yield return null;

                var scroll = Q<ScrollView>(OrdersScreen.CardsName);
                VisualElement row = Q<VisualElement>(OrdersScreen.RowName);
                Assert.That(row.worldBound.height, Is.GreaterThan(0f), "the row is laid out");
                Assert.That(row.worldBound.xMax, Is.LessThanOrEqualTo(scroll.contentViewport.worldBound.xMax + Slack), "records fit across the vertical viewport");
                List<VisualElement> cards = row.Query<VisualElement>(OrdersScreen.CardName).ToList();
                Assert.That(cards.Count, Is.EqualTo(4));
                foreach (VisualElement card in cards)
                {
                    var entry = _screen.Root!.Query<Button>(className: "ledger-entry").ToList()[cards.IndexOf(card)];
                    using (var click = NavigationSubmitEvent.GetPooled())
                    {
                        click.target = entry;
                        entry.SendEvent(click);
                    }
                    yield return null;
                    yield return null;
                    Assert.That(card.worldBound.height, Is.GreaterThan(0f));
                    Assert.That(card.worldBound.xMax, Is.LessThanOrEqualTo(scroll.contentViewport.worldBound.xMax + Slack));
                    foreach (VisualElement part in card.Query<VisualElement>().ToList())
                    {
                        if (part == card || !IsShown(part, card))
                        {
                            continue;
                        }

                        string where = part.name + " (" + string.Join(" ", part.GetClasses()) + ") in " + card.Q<Label>(OrdersScreen.CardMerchantName).text;
                        Assert.That(Inside(part.worldBound, card.worldBound), Is.True, where + " crosses the card's edge: " + part.worldBound + " in " + card.worldBound);
                        if (part is TextElement words && !string.IsNullOrEmpty(words.text))
                        {
                            Vector2 needed = words.MeasureTextSize(words.text, words.contentRect.width, VisualElement.MeasureMode.AtMost, 0f, VisualElement.MeasureMode.Undefined);
                            Assert.That(needed.x, Is.LessThanOrEqualTo(words.contentRect.width + Slack), where + ": \"" + words.text + "\" is wider than its box");
                            Assert.That(needed.y, Is.LessThanOrEqualTo(words.contentRect.height + Slack), where + ": \"" + words.text + "\" is taller than its box");
                        }
                    }
                }
            }
            finally
            {
                Loc.SetLanguage(previous);
            }
        }
    }
}
