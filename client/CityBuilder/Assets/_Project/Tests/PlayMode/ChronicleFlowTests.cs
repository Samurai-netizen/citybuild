#nullable enable

using System;
using System.Collections;
using System.IO;
using System.Threading;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Client.Presentation.Research;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.PlayMode
{
    /// <summary>
    /// The Chronicle end to end in a running scene (M1-04), with the real city store, command sender and screen over a transport that answers
    /// when the test says. The city is the recorded one whose cottage completed <c>c1_cottage</c>: the tracker shows the first unfinished goal,
    /// the tracker opens the panel, Claim sends one <c>claim-goal-reward</c> however often it is pressed, the answer shows the goal claimed and
    /// plays the claim moment once, and the screen takes part in the menu group (owner directive OD-16) with the research screen.
    /// </summary>
    public sealed class ChronicleFlowTests
    {
        /// <summary>The object everything is made under.</summary>
        private GameObject _host = null!;

        /// <summary>The network; answers when the test says.</summary>
        private ControllableTransport _transport = null!;

        /// <summary>The city store the sender hands snapshots to and the flow follows.</summary>
        private ClientCityStore _store = null!;

        /// <summary>The command sender Claim uses.</summary>
        private CommandSender _sender = null!;

        /// <summary>The screen under test.</summary>
        private ChronicleScreen _screen = null!;

        /// <summary>The flow under test.</summary>
        private ChronicleFlow _flow = null!;

        /// <summary>The research screen, joined with the Chronicle in one group.</summary>
        private ResearchScreen _research = null!;

        /// <summary>The claim moment's hooks, which count their calls.</summary>
        private CountingHooks _hooks = null!;

        /// <summary>Cancels commands still open at the end of a test.</summary>
        private CancellationTokenSource _cancel = null!;

        /// <summary>Before each test: a client with the recorded city and a flow over it; waits a frame for the screen's tree.</summary>
        [UnitySetUp]
        public IEnumerator CreateFlow()
        {
            ContentResponseDto contentDto = new ApiJson().Deserialize<ContentResponseDto>(Fixture("content.json"))!;
            GameContentResult built = GameContentFactory.Create(ContentMapper.ToData(contentDto));
            Assert.That(built.IsValid, Is.True);
            GameContent content = built.Content!;

            _host = new GameObject("Test chronicle host");
            _store = new ClientCityStore();
            var snapshotDto = new ApiJson().Deserialize<CitySnapshotDto>(Fixture("snapshot-city-goal-completed.json"))!;
            Assert.That(_store.Apply(SnapshotMapper.ToSnapshot(snapshotDto).Value!), Is.True);
            _transport = new ControllableTransport();
            _sender = new CommandSender(new ApiClient("http://localhost:8080", 30, _transport, allowInsecureHttp: true), _store, CommandPolicy.Default);
            _cancel = new CancellationTokenSource();
            _hooks = new CountingHooks();
            _screen = ChronicleScreen.Create(_host.transform)!;
            _flow = new ChronicleFlow(content, _sender, _store, _screen, _hooks, _cancel.Token);
            _research = ResearchScreen.Create(_host.transform)!;
            var researchFlow = new ResearchFlow(content, _sender, _research, _cancel.Token);
            var menus = new MenuGroup();
            _screen.Opened += menus.Join(_flow.Close).NotifyOpened;
            _research.Opened += menus.Join(researchFlow.Close).NotifyOpened;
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

        /// <summary>The text of a file in <c>Tests/Fixtures</c>.</summary>
        private static string Fixture(string name)
        {
            return File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Tests/Fixtures", name));
        }

        /// <summary>The card of the goal <paramref name="goalId"/>: its Claim button sits in the card's side column.</summary>
        private VisualElement GoalCard(string goalId)
        {
            return _screen.ClaimButton(goalId)!.parent.parent;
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

        /// <summary>The tracker shows the first unfinished goal (the town has no name yet) and one reward ready; it opens and closes the panel.</summary>
        [Test]
        public void TheTracker_ShowsTheNextGoal_AndOpensThePanel()
        {
            Assert.That(Q<Label>(ChronicleScreen.TrackerTitleName).text, Is.EqualTo("Name the town"));
            Assert.That(Q<Label>(ChronicleScreen.TrackerBadgeName).text, Is.EqualTo("1"));
            Assert.That(_screen.IsOpen, Is.False);

            _screen.SetOpen(true);

            Assert.That(Q<VisualElement>(ChronicleScreen.PanelName).ClassListContains(UiKit.Hidden), Is.False);
            Assert.That(_screen.ClaimButton("c1_cottage")!.enabledSelf, Is.True);
            Assert.That(_screen.ClaimButton("c1_logs")!.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(GoalCard("c1_cottage").ClassListContains("card--done"), Is.True, "a goal met is the kit's done card");
            Assert.That(GoalCard("c1_logs").ClassListContains("card--done"), Is.False);
        }

        /// <summary>
        /// Claim sends one command whatever the taps, its button is off while it is on its way, and the server's answer shows the goal claimed
        /// and plays the claim moment once.
        /// </summary>
        [UnityTest]
        public IEnumerator Claim_SendsOnce_AndTheAnswerShowsItClaimed()
        {
            _screen.SetOpen(true);
            yield return null;

            Assert.That(_screen.PressClaim("c1_cottage"), Is.True);
            Assert.That(_screen.PressClaim("c1_cottage"), Is.False, "the second press finds the button off");
            Assert.That(_screen.PressClaim("c1_logs"), Is.False, "an open goal has no Claim");
            yield return WaitUntil(() => _transport.OpenCount == 1);
            Assert.That(_transport.Requests.Count, Is.EqualTo(1));
            Assert.That(_transport.Requests[0].Url, Does.EndWith("/commands/claim-goal-reward"));
            Assert.That(_transport.Requests[0].JsonBody, Does.Contain("\"goalId\":\"c1_cottage\""));

            _transport.Respond(200, Fixture("snapshot-command-claim-goal-reward.json"));
            yield return WaitUntil(() => _hooks.Effects == 1);

            Assert.That(_screen.Model!.Chapters[0].Goals[1].Status, Is.EqualTo(GoalStatus.Claimed));
            Assert.That(_screen.ClaimButton("c1_cottage")!.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(GoalCard("c1_cottage").ClassListContains("card--done"), Is.True, "a claimed goal stays done");
            Assert.That((_hooks.Effects, _hooks.Sounds), Is.EqualTo((1, 1)));
            Assert.That(Q<Label>(ChronicleScreen.TrackerBadgeName).style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        /// <summary>Opening the Chronicle closes the research screen, and opening the research screen closes the Chronicle (OD-16).</summary>
        [Test]
        public void TheMenuGroup_OneOpenAtATime()
        {
            _research.SetOpen(true);

            _screen.SetOpen(true);
            Assert.That((_screen.IsOpen, _research.IsOpen), Is.EqualTo((true, false)));

            _research.SetOpen(true);
            Assert.That((_screen.IsOpen, _research.IsOpen), Is.EqualTo((false, true)));
        }

        /// <summary>Hooks that count their calls.</summary>
        private sealed class CountingHooks : IClaimMomentHooks
        {
            /// <summary>How often the effect ran.</summary>
            public int Effects { get; private set; }

            /// <summary>How often the sound ran.</summary>
            public int Sounds { get; private set; }

            /// <inheritdoc/>
            public void PlayEffect(GoalId goal)
            {
                Effects++;
            }

            /// <inheritdoc/>
            public void PlaySound(GoalId goal)
            {
                Sounds++;
            }
        }
    }
}
