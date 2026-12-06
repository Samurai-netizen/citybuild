#nullable enable

using System;
using System.Collections;
using System.IO;
using System.Threading;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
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
            Assert.That(Q<VisualElement>(OrdersScreen.PanelName).ClassListContains("orders-panel--hidden"), Is.True);

            _screen.SetOpen(true);

            Assert.That(Q<VisualElement>(OrdersScreen.PanelName).ClassListContains("orders-panel--hidden"), Is.False);
            Assert.That(Q<Label>(OrdersScreen.TitleName).text, Is.EqualTo(OrdersScreen.TitleText));
            Assert.That(Q<VisualElement>(OrdersScreen.CardsName).Query<VisualElement>(OrdersScreen.CardName).ToList().Count, Is.EqualTo(4));
            Assert.That(Q<Label>(OrdersScreen.NextCaravanName).text, Does.StartWith("Next caravan in "));
            Assert.That(_screen.FulfilButton(0)!.enabledSelf, Is.False, "card 0 lacks planks");
            Assert.That(_screen.FulfilButton(1)!.enabledSelf, Is.True);
            _screen.SetOpen(false);
            Assert.That(Q<VisualElement>(OrdersScreen.PanelName).ClassListContains("orders-panel--hidden"), Is.True);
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
    }
}
