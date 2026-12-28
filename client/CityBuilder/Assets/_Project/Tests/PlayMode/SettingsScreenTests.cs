#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.IO;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Orders;
using CityBuilder.Client.Presentation.Hud;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.PlayMode
{
    /// <summary>
    /// PlayMode tests for <see cref="SettingsScreen"/> (M1-07 part C): verifies <see cref="MenuGroup"/> integration, live language switching
    /// without restart across visible UI, audio and notification controls, external link dispatch, and player/version info display.
    /// </summary>
    public sealed class SettingsScreenTests
    {
        /// <summary>Parent host destroyed after each test.</summary>
        private GameObject _host = null!;

        /// <summary>In-memory settings store for the test.</summary>
        private InMemorySettingsStore _store = null!;

        /// <summary>Settings view-model under test.</summary>
        private SettingsModel _model = null!;

        /// <summary>Settings screen under test.</summary>
        private SettingsScreen _screen = null!;

        /// <summary>Language active before the test, restored on teardown.</summary>
        private Language _previousLanguage;

        /// <summary>Creates the screen and waits one frame for UI Toolkit to build the tree.</summary>
        [UnitySetUp]
        public IEnumerator CreateScreen()
        {
            _previousLanguage = Loc.CurrentLanguage;
            Loc.SetLanguage(Language.Ru);
            _host = new GameObject("Test settings host");
            _store = new InMemorySettingsStore();
            _model = new SettingsModel(_store);
            _model.SetInfo("player-99", "0.3.0", "2026.12.2", "https://example.com/privacy", "https://example.com/support");
            _screen = SettingsScreen.Create(_host.transform, _model)!;
            Assert.That(_screen, Is.Not.Null);
            yield return null;
        }

        /// <summary>Only the open warning and idle confirmation can request a restart.</summary>
        [Test]
        public void Restart_RequiresAnOpenConfirmationAndIgnoresBusyTaps()
        {
            int requested = 0;
            _screen.RestartRequested += () => requested++;
            _screen.SetOpen(true);
            _screen.PressRestartConfirm();
            Assert.That(requested, Is.Zero);

            _screen.ShowRestartConfirmation(true);
            _screen.SetRestartBusy(true);
            _screen.PressRestartConfirm();
            Assert.That(requested, Is.Zero);
            _screen.SetRestartBusy(false);
            _screen.PressRestartConfirm();
            Assert.That(requested, Is.EqualTo(1));
        }

        /// <summary>Destroys the host and restores the previous language.</summary>
        [TearDown]
        public void DestroyScreen()
        {
            Object.DestroyImmediate(_host);
            Loc.SetLanguage(_previousLanguage);
        }

        /// <summary>Loading, reconnect and other connection blockers cover the town controls.</summary>
        [UnityTest]
        public IEnumerator ConnectionBlocker_DrawsAboveTheTownControls()
        {
            var banner = CityBuilder.Client.Presentation.Connection.ConnectionBanner.Create(_host.transform)!;
            Assert.That(banner.GetComponent<UIDocument>().sortingOrder,
                Is.GreaterThan(_screen.GetComponent<UIDocument>().sortingOrder));
            yield return null;
        }

        /// <summary>The Settings sheet leaves the same gutter below the resource panel and on the other three edges.</summary>
        [UnityTest]
        public IEnumerator Settings_FillsTheSafeAreaBelowTheResourceHud()
        {
            _screen.SetOpen(true);
            yield return null;
            yield return null;

            VisualElement layer = _screen.Root!.Q(SettingsScreen.RootName);
            Rect sheet = layer.Q(SettingsScreen.PanelName).layout;
            Rect bounds = layer.contentRect;
            float hudHeight = layer.ClassListContains("narrow-hud") ? 96f : 64f;
            Assert.That(sheet.xMin - bounds.xMin, Is.EqualTo(0f).Within(1f));
            Assert.That(bounds.xMax - sheet.xMax, Is.EqualTo(0f).Within(1f));
            Assert.That(bounds.yMax - sheet.yMax, Is.EqualTo(0f).Within(1f));
            Assert.That(sheet.yMin - bounds.yMin, Is.EqualTo(hudHeight + 8f).Within(1f));
        }

        /// <summary>Opening the settings screen notifies <see cref="MenuGroup"/> and closes any other open menu.</summary>
        [UnityTest]
        public IEnumerator OpeningSettings_ClosesOtherMenuInMenuGroup()
        {
            var group = new MenuGroup();
            bool otherOpen = true;
            MenuGroup.Member other = group.Join(() => otherOpen = false);
            _screen.Opened += group.Join(() => _screen.SetOpen(false)).NotifyOpened;

            _screen.SetOpen(true);
            yield return null;

            Assert.That(_screen.IsOpen, Is.True);
            Assert.That(otherOpen, Is.False, "opening settings must close the other menu");

            other.NotifyOpened();
            Assert.That(_screen.IsOpen, Is.False, "opening another menu must close settings");
        }

        /// <summary>Switching language updates every visible text on the screen immediately without a restart.</summary>
        [UnityTest]
        public IEnumerator SwitchingLanguage_UpdatesVisibleTextsWithoutRestart()
        {
            _screen.SetOpen(true);
            yield return null;

            Label title = _screen.Root!.Q<Label>(SettingsScreen.TitleName);
            Label player = _screen.Root.Q<Label>(SettingsScreen.PlayerIdName);
            Assert.That(title.text, Is.EqualTo("Настройки"));
            Assert.That(player.text, Is.EqualTo("Игрок: player-99"));

            _model.SetLanguage(Language.En);
            yield return null;

            Assert.That(title.text, Is.EqualTo("Settings"));
            Assert.That(player.text, Is.EqualTo("Player: player-99"));
            Assert.That(_screen.Root.Q<Label>(SettingsScreen.AppVersionName).text, Is.EqualTo("App version: 0.3.0"));
            Assert.That(_screen.Root.Q<Label>(SettingsScreen.ContentVersionName).text, Is.EqualTo("Content version: 2026.12.2"));
        }

        /// <summary>Volume labels and notification toggles reflect model updates and configured links stay enabled.</summary>
        [UnityTest]
        public IEnumerator Controls_ReflectAudioNotificationsAndLinks()
        {
            _screen.SetOpen(true);
            yield return null;

            _model.StepMusicVolume(-0.1f);
            _model.StepSoundVolume(0.1f);
            _model.SetNotifyOrders(false);
            yield return null;

            Assert.That(_screen.Root!.Q<Label>(SettingsScreen.MusicValueName).text, Is.EqualTo("60 %"));
            Assert.That(_screen.Root.Q<Label>(SettingsScreen.SoundValueName).text, Is.EqualTo("90 %"));
            Assert.That(_screen.Root.Q<Button>(SettingsScreen.NotifyOrdersName).text, Is.EqualTo("Выкл"));
            Assert.That(_screen.Root.Q<Button>(SettingsScreen.PrivacyName).enabledSelf, Is.True);
            Assert.That(_screen.Root.Q<Button>(SettingsScreen.SupportName).enabledSelf, Is.True);
        }

        /// <summary>Switching language updates dock toggle buttons and sheet titles immediately without clicking them.</summary>
        [UnityTest]
        public IEnumerator SwitchingLanguage_UpdatesDockButtonsAndTitlesWithoutClicking()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Tests/Fixtures/content.json"));
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(json)!;
            GameContentResult built = GameContentFactory.Create(ContentMapper.ToData(dto));
            Assert.That(built.IsValid, Is.True);
            GameContent content = built.Content!;
            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 1,
                purse: 500,
                buildings: new List<Building>(),
                completedResearch: new List<ResearchId>(),
                activeResearch: null);

            BuildMenu buildMenu = BuildMenu.Create(_host.transform, new BuildMenuModel(content, city))!;
            var hud = HudView.Create(_host.transform, new HudModel(content, city, ConnectionState.Connected))!;
            OrdersScreen orders = OrdersScreen.Create(_host.transform)!;
            ChronicleScreen chronicle = ChronicleScreen.Create(_host.transform)!;
            yield return null;

            Assert.That(buildMenu.Root!.Q<Button>(BuildMenu.ToggleName).text, Is.EqualTo("Строить"));
            Assert.That(hud.Root!.Q<Button>("hud-open-research").tooltip, Is.EqualTo("Исследования"));
            Assert.That(orders.Root!.Q<Button>(OrdersScreen.ToggleName).text, Is.EqualTo("Заказы"));
            Assert.That(orders.Root.Q<Label>(OrdersScreen.TitleName).text, Is.EqualTo("Заказы купцов"));
            Assert.That(chronicle.Root!.Q<Label>(ChronicleScreen.TitleName).text, Is.EqualTo("Летопись"));

            _model.SetLanguage(Language.En);
            buildMenu.RefreshLanguage();
            hud.RefreshLanguage();
            orders.RefreshLanguage();
            chronicle.RefreshLanguage();
            yield return null;

            Assert.That(buildMenu.Root.Q<Button>(BuildMenu.ToggleName).text, Is.EqualTo("Build"));
            Assert.That(hud.Root.Q<Button>("hud-open-research").tooltip, Is.EqualTo("Research"));
            Assert.That(orders.Root.Q<Button>(OrdersScreen.ToggleName).text, Is.EqualTo("Orders"));
            Assert.That(orders.Root.Q<Label>(OrdersScreen.TitleName).text, Is.EqualTo("Merchant Orders"));
            Assert.That(chronicle.Root.Q<Label>(ChronicleScreen.TitleName).text, Is.EqualTo("Chronicle"));
        }
    }
}
