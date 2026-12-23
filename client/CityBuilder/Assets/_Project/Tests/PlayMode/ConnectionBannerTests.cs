#nullable enable

using System.Collections;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Connection;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.PlayMode
{
    /// <summary>
    /// The connection banner and the blocking screen in a running scene (M0-55): the real <c>UI/ConnectionBanner</c> layout over a
    /// <see cref="ConnectionBannerModel"/>. The banner shows its words for the offline, server-error and signed-out states, the blocker covers the
    /// screen for an incompatible version, a connected client shows neither, and a press on the action only raises the event, and only when it works.
    /// </summary>
    public sealed class ConnectionBannerTests
    {
        /// <summary>The object the banner is made under.</summary>
        private GameObject _parent = null!;

        /// <summary>The component under test.</summary>
        private ConnectionBanner _banner = null!;

        /// <summary>How many times the action was requested.</summary>
        private int _requested;

        /// <summary>Before each test: a banner that has shown nothing yet; waits a frame for the document's tree.</summary>
        [UnitySetUp]
        public IEnumerator CreateBanner()
        {
            _parent = new GameObject("Test connection parent");
            _banner = ConnectionBanner.Create(_parent.transform)!;
            _requested = 0;
            _banner.ActionRequested += () => _requested++;
            yield return null;
        }

        /// <summary>After each test: destroys everything.</summary>
        [TearDown]
        public void Destroy()
        {
            Object.DestroyImmediate(_parent);
        }

        /// <summary>Whether the banner strip is shown (not hidden by its class).</summary>
        private bool BannerShown() => !Element(ConnectionBanner.BannerName).ClassListContains(UiKit.Hidden);

        /// <summary>Whether the blocking screen is shown.</summary>
        private bool BlockerShown() => !Element(ConnectionBanner.BlockerName).ClassListContains(UiKit.Hidden);

        /// <summary>An element of the tree by name.</summary>
        private VisualElement Element(string name) => _banner.Root!.Q<VisualElement>(name);

        /// <summary>A label of the tree by name.</summary>
        private Label LabelOf(string name) => _banner.Root!.Q<Label>(name);

        /// <summary>A button of the tree by name.</summary>
        private Button ButtonOf(string name) => _banner.Root!.Q<Button>(name);

        /// <summary>Before any model neither part is shown, and no screen position is the banner's.</summary>
        [UnityTest]
        public IEnumerator BeforeAnyModel_NothingIsShown()
        {
            yield return null;

            Assert.That(BannerShown(), Is.False);
            Assert.That(BlockerShown(), Is.False);
            Assert.That(_banner.IsOverUi(new Vector2(Screen.width / 2f, Screen.height / 2f)), Is.False);
        }

        /// <summary>Startup displays the shared assets, real app version, and progress for the work finished so far.</summary>
        [UnityTest]
        public IEnumerator Loading_ShowsArtworkAndVersionWithProgress()
        {
            _banner.Show(ConnectionBannerModel.Loading(2));
            yield return null;

            Assert.That(BannerShown(), Is.True);
            Assert.That(Element("connection-screen").style.backgroundImage.value.texture, Is.Not.Null);
            Assert.That(Element("connection-logo").style.backgroundImage.value.texture, Is.Not.Null);
            Assert.That(LabelOf("connection-version").text, Is.EqualTo(AppInfo.Version));
            Assert.That(Element("connection-progress-fill").style.width.value, Is.EqualTo(Length.Percent(50)));
            Assert.That(Element(ConnectionBanner.BannerName).ClassListContains("ui-motion"), Is.False,
                "Loading feedback should be visible immediately.");
            Assert.That(ButtonOf(ConnectionBanner.ActionName).ClassListContains(UiKit.Hidden), Is.True);
        }

        /// <summary>An offline model shows the banner with its message, the sync age and "Reconnect"; the blocker stays hidden.</summary>
        [UnityTest]
        public IEnumerator Offline_ShowsTheBannerWithItsWords()
        {
            _banner.Show(ConnectionBannerModel.Create(ConnectionState.Offline, 200, false));
            yield return null;

            Assert.That(BannerShown(), Is.True);
            Assert.That(BlockerShown(), Is.False);
            Assert.That(LabelOf(ConnectionBanner.MessageName).text, Is.EqualTo(ConnectionBannerModel.OfflineMessage));
            Assert.That(LabelOf(ConnectionBanner.SyncedName).text, Is.EqualTo("Last synced 3m ago"));
            Assert.That(ButtonOf(ConnectionBanner.ActionName).text, Is.EqualTo("Reconnect"));
            Assert.That(ButtonOf(ConnectionBanner.ActionName).enabledSelf, Is.True);
        }

        /// <summary>The illustrated recovery screen takes input at the edges as well as over its controls.</summary>
        [UnityTest]
        public IEnumerator Offline_TakesTheWholeScreen()
        {
            _banner.Show(ConnectionBannerModel.Create(ConnectionState.Offline, 30, false));
            yield return null;
            yield return null;

            VisualElement screen = Element("connection-screen");
            Assert.That(screen.worldBound, Is.EqualTo(_banner.Root!.worldBound));
            Assert.That(screen.panel.Pick(screen.worldBound.min + Vector2.one), Is.SameAs(screen));
            Assert.That(_banner.IsOverUi(new Vector2(2f, 2f)), Is.True);
            Assert.That(_banner.IsOverUi(new Vector2(Screen.width - 2f, Screen.height - 2f)), Is.True);
        }

        /// <summary>Retry shows a progress track that continues blocking input and ignores extra presses.</summary>
        [UnityTest]
        public IEnumerator Retrying_ShowsProgressAndIgnoresPresses()
        {
            _banner.Show(ConnectionBannerModel.Create(ConnectionState.Offline, 30, true));
            yield return null;

            Assert.That(Element("connection-progress").ClassListContains(UiKit.Hidden), Is.False);
            _banner.PressAction();
            Assert.That(_requested, Is.Zero);
        }

        /// <summary>In-town recovery keeps the panel and button steady across a retry and failure.</summary>
        [UnityTest]
        public IEnumerator InTownRetry_KeepsPanelAndButtonBounds()
        {
            yield return CheckRetryBounds(ConnectionBannerModel.Create(ConnectionState.ServerError, 30, true));
        }

        /// <summary>Startup recovery keeps the same bounds while loading progress is reported.</summary>
        [UnityTest]
        public IEnumerator StartupRetry_KeepsPanelAndButtonBounds()
        {
            yield return CheckRetryBounds(ConnectionBannerModel.Loading(1, isRetrying: true));
        }

        /// <summary>Russian recovery copy keeps the panel and button steady through retry and failure.</summary>
        [UnityTest]
        public IEnumerator InTownRetry_Russian_KeepsPanelAndButtonBounds()
        {
            Language previousLanguage = Loc.CurrentLanguage;
            try
            {
                Loc.ResetToResources(Language.Ru);
                yield return CheckRetryBounds(
                    ConnectionBannerModel.Create(ConnectionState.ServerError, 30, true),
                    expectedIdleAction: "Переподключиться",
                    expectedPendingAction: "Пробуем…");
            }
            finally
            {
                Loc.ResetToResources(previousLanguage);
            }
        }

        /// <summary>Compares the real layout before, during and after a retry that fails.</summary>
        private IEnumerator CheckRetryBounds(
            ConnectionBannerModel pending,
            string? expectedIdleAction = null,
            string? expectedPendingAction = null)
        {
            var failure = ConnectionBannerModel.Create(ConnectionState.ServerError, 30, false, isMaintenance: true);
            _banner.Show(failure);
            yield return null;
            yield return null;

            VisualElement panel = Element(ConnectionBanner.BannerName);
            Button button = ButtonOf(ConnectionBanner.ActionName);
            Rect panelBounds = panel.worldBound;
            Rect buttonBounds = button.worldBound;
            Assert.That(buttonBounds.height, Is.EqualTo(48f).Within(1f));
            if (expectedIdleAction != null)
            {
                Assert.That(button.text, Is.EqualTo(expectedIdleAction));
            }

            // Ensure wrapped maintenance copy fits inside the reserved message row without clipping or overflowing.
            Label message = LabelOf(ConnectionBanner.MessageName);
            Vector2 measuredMessage = message.MeasureTextSize(
                message.text,
                message.contentRect.width,
                VisualElement.MeasureMode.AtMost,
                0f,
                VisualElement.MeasureMode.Undefined);
            Assert.That(measuredMessage.y, Is.LessThanOrEqualTo(message.contentRect.height + 1f),
                $"Status text '{message.text}' overflows its fixed row ({measuredMessage.y:F1} > {message.contentRect.height:F1}).");

            _banner.Show(pending);
            yield return null;
            yield return null;

            Assert.That(panel.worldBound, Is.EqualTo(panelBounds), "The panel should keep its size during a retry.");
            Assert.That(button.ClassListContains(UiKit.Hidden), Is.False);
            Assert.That(button.worldBound, Is.EqualTo(buttonBounds));
            Assert.That(button.enabledSelf, Is.False);
            Assert.That(Element("connection-progress").ClassListContains(UiKit.Hidden), Is.False);
            if (expectedPendingAction != null)
            {
                Assert.That(button.text, Is.EqualTo(expectedPendingAction));
            }

            _banner.Show(failure);
            yield return null;
            yield return null;

            Assert.That(panel.worldBound, Is.EqualTo(panelBounds));
            Assert.That(button.worldBound, Is.EqualTo(buttonBounds));
            Assert.That(button.enabledSelf, Is.True);
        }

        /// <summary>A signed-out model offers "Sign in again" on the banner.</summary>
        [UnityTest]
        public IEnumerator Unauthorized_OffersSignInAgain()
        {
            _banner.Show(ConnectionBannerModel.Create(ConnectionState.Unauthorized, 30, false));
            yield return null;

            Assert.That(BannerShown(), Is.True);
            Assert.That(ButtonOf(ConnectionBanner.ActionName).text, Is.EqualTo("Sign in again"));
        }

        /// <summary>An incompatible version shows the blocking screen with its title and message and hides the banner.</summary>
        [UnityTest]
        public IEnumerator IncompatibleVersion_ShowsTheBlockingScreen()
        {
            _banner.Show(ConnectionBannerModel.Create(ConnectionState.IncompatibleVersion, 30, false));
            yield return null;

            Assert.That(BlockerShown(), Is.True);
            Assert.That(BannerShown(), Is.False);
            Assert.That(LabelOf(ConnectionBanner.BlockerTitleName).text, Is.EqualTo("Update needed"));
            Assert.That(LabelOf(ConnectionBanner.BlockerMessageName).text, Is.EqualTo(ConnectionBannerModel.BlockingMessage));
            Assert.That(ButtonOf(ConnectionBanner.BlockerActionName).text, Is.EqualTo("Check again"));
        }

        /// <summary>While the blocking screen is up every position on the screen is the UI's, so the ground gets no press.</summary>
        [UnityTest]
        public IEnumerator TheBlockingScreen_TakesTheWholeScreen()
        {
            _banner.Show(ConnectionBannerModel.Create(ConnectionState.IncompatibleVersion, 30, false));
            yield return null;
            yield return null;

            Assert.That(_banner.IsOverUi(new Vector2(Screen.width / 2f, Screen.height / 2f)), Is.True);
            Assert.That(_banner.IsOverUi(new Vector2(2f, 2f)), Is.True);
        }

        /// <summary>A model that shows nothing (connected) hides both parts again after an outage, and the ground gets its presses back.</summary>
        [UnityTest]
        public IEnumerator Connected_HidesBothParts_AfterAnOutage()
        {
            _banner.Show(ConnectionBannerModel.Create(ConnectionState.IncompatibleVersion, 30, false));
            yield return null;

            _banner.Show(ConnectionBannerModel.Create(ConnectionState.Connected, 0, false));
            yield return null;
            yield return null;

            Assert.That(BannerShown(), Is.False);
            Assert.That(BlockerShown(), Is.False);
            Assert.That(_banner.IsOverUi(new Vector2(Screen.width / 2f, Screen.height / 2f)), Is.False);
        }

        /// <summary>A press on the action raises the event once; while a retry runs the button is off and a press raises nothing.</summary>
        [UnityTest]
        public IEnumerator PressAction_RaisesTheEvent_OnlyWhileTheActionWorks()
        {
            _banner.Show(ConnectionBannerModel.Create(ConnectionState.Offline, 30, false));
            yield return null;

            _banner.PressAction();
            Assert.That(_requested, Is.EqualTo(1));

            _banner.Show(ConnectionBannerModel.Create(ConnectionState.Offline, 30, true));
            yield return null;

            Assert.That(ButtonOf(ConnectionBanner.ActionName).text, Is.EqualTo("Trying…"));
            Assert.That(ButtonOf(ConnectionBanner.ActionName).enabledSelf, Is.False);
            _banner.PressAction();
            Assert.That(_requested, Is.EqualTo(1));
        }

        /// <summary>The same model again changes nothing on the screen (the banner is shown once a second and must not redraw for nothing).</summary>
        [UnityTest]
        public IEnumerator TheSameModelAgain_IsNotDrawnAgain()
        {
            ConnectionBannerModel first = ConnectionBannerModel.Create(ConnectionState.Offline, 61, false);
            _banner.Show(first);
            yield return null;

            _banner.Show(ConnectionBannerModel.Create(ConnectionState.Offline, 90, false));

            Assert.That(_banner.Model, Is.SameAs(first));
        }
    }
}
