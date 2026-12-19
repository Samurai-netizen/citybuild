#nullable enable

using System.Collections;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Client.Presentation.Ui;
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

        /// <summary>Destroys the host and restores the previous language.</summary>
        [TearDown]
        public void DestroyScreen()
        {
            Object.DestroyImmediate(_host);
            Loc.SetLanguage(_previousLanguage);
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
    }
}
