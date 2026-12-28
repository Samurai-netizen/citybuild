#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Presentation.Hud;
using CityBuilder.Simulation;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Settings
{
    /// <summary>
    /// The Settings screen (M1-07 part C): a gear toggle button top-right under the HUD and a parchment sheet that joins <see cref="MenuGroup"/>.
    /// Exposes language switching (live, without restart), music and sound volume steppers, notification toggles (used by M1-11),
    /// privacy policy and support links from config (filled in M1-17), and read-only player id, app version, and content version.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SettingsScreen : MonoBehaviour
    {
        /// <summary>The UI panel settings shared by every screen.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>The screen layout under <c>Assets/_Project/Resources</c>.</summary>
        private const string LayoutPath = "UI/Settings";

        /// <summary>Above the HUD and town sheets, below modal and blocking screens.</summary>
        private const float SortingOrder = 1.1f;

        /// <summary>Volume increment per stepper tap (10%).</summary>
        private const float VolumeStep = 0.1f;

        /// <summary>The screen's root element name.</summary>
        public const string RootName = "settings-root";

        /// <summary>The gear toggle button name.</summary>
        public const string ToggleName = "settings-toggle";

        /// <summary>The parchment panel name.</summary>
        public const string PanelName = "settings-panel";

        /// <summary>The sheet title label name.</summary>
        public const string TitleName = "settings-title";

        /// <summary>The round close button name.</summary>
        public const string CloseName = "settings-close";

        /// <summary>The Russian language button name.</summary>
        public const string LangRuName = "settings-lang-ru";

        /// <summary>The English language button name.</summary>
        public const string LangEnName = "settings-lang-en";

        /// <summary>The music volume decrease button name.</summary>
        public const string MusicMinusName = "settings-music-minus";

        /// <summary>The music volume value label name.</summary>
        public const string MusicValueName = "settings-music-value";

        /// <summary>The music volume increase button name.</summary>
        public const string MusicPlusName = "settings-music-plus";

        /// <summary>The sound volume decrease button name.</summary>
        public const string SoundMinusName = "settings-sound-minus";

        /// <summary>The sound volume value label name.</summary>
        public const string SoundValueName = "settings-sound-value";

        /// <summary>The sound volume increase button name.</summary>
        public const string SoundPlusName = "settings-sound-plus";

        /// <summary>The music mute toggle button name.</summary>
        public const string MusicMuteName = "settings-music-mute";

        /// <summary>The sound mute toggle button name.</summary>
        public const string SoundMuteName = "settings-sound-mute";

        /// <summary>The haptics toggle button name (M1-08 part B).</summary>
        public const string HapticsName = "settings-haptics";

        /// <summary>The orders notification toggle button name.</summary>
        public const string NotifyOrdersName = "settings-notify-orders";

        /// <summary>The research notification toggle button name.</summary>
        public const string NotifyResearchName = "settings-notify-research";

        /// <summary>The construction notification toggle button name.</summary>
        public const string NotifyConstructionName = "settings-notify-construction";

        /// <summary>The courier rest notification toggle button name (M1-11).</summary>
        public const string NotifyCouriersName = "settings-notify-couriers";

        /// <summary>The storage full notification toggle button name (M1-11).</summary>
        public const string NotifyStorageName = "settings-notify-storage";

        /// <summary>The quiet hours toggle button name (M1-11).</summary>
        public const string QuietHoursName = "settings-quiet-hours";

        /// <summary>The quiet hours range label name (M1-11).</summary>
        public const string QuietHoursRangeName = "settings-quiet-hours-range";

        /// <summary>The skip-tutorial toggle button name (M1-10 part B).</summary>
        public const string TutorialSkipName = "settings-tutorial-skip";

        /// <summary>The privacy policy link button name.</summary>
        public const string PrivacyName = "settings-privacy";

        /// <summary>The support link button name.</summary>
        public const string SupportName = "settings-support";

        /// <summary>The player id info label name.</summary>
        public const string PlayerIdName = "settings-player-id";

        /// <summary>The app version info label name.</summary>
        public const string AppVersionName = "settings-app-version";

        /// <summary>The content version info label name.</summary>
        public const string ContentVersionName = "settings-content-version";

        /// <summary>The UI document that owns this screen's tree.</summary>
        private UIDocument? _document;

        /// <summary>The settings view-model displayed and edited by this screen.</summary>
        private SettingsModel? _model;

        /// <summary>The read-only town page listens to the same snapshot as the inventory.</summary>
        private HudModel? _town;

        /// <summary>Whether the town page occupies the common menu slot.</summary>
        public bool AboutOpen { get; private set; }

        /// <summary>Switch the common top menu to the town page, closing Settings first.</summary>
        public void SetAboutOpen(bool open)
        {
            if (open == AboutOpen || Root == null || _town == null)
            {
                return;
            }

            if (open)
            {
                SetOpen(false);
            }

            AboutOpen = open;
            UiKit.SetShown(Root.Q("about-panel"), open);
            if (open)
            {
                RefreshTown();
                Opened?.Invoke();
            }
        }

        /// <summary>Another menu opened. Close either page without issuing a command.</summary>
        public void ClosePages()
        {
            SetOpen(false);
            SetAboutOpen(false);
        }

        /// <summary>Update the town register on a display or connection change.</summary>
        private void RefreshTown()
        {
            var root = Root;
            if (root == null || _town == null)
            {
                return;
            }

            root.Q<Label>("about-name").text = _town.TownName;
            root.Q<Label>(HudView.EraName).text = _town.EraName;
            root.Q<Label>(HudView.ConnectionTextName).text = _town.ConnectionText;
            VisualElement dot = root.Q(HudView.ConnectionDotName);
            dot.EnableInClassList(HudView.DotOkClass, _town.ConnectionLevel == ConnectionLevel.Ok);
            dot.EnableInClassList(HudView.DotPendingClass, _town.ConnectionLevel == ConnectionLevel.Pending);
            dot.EnableInClassList(HudView.DotProblemClass, _town.ConnectionLevel == ConnectionLevel.Problem);
            root.Q<Label>("about-workers").text = _town.WorkersText;
            root.Q<Label>("about-builders").text = _town.BuildersText;
            root.Q<Label>("about-buildings").text = _town.BuildingCount.ToString(CultureInfo.InvariantCulture);
            root.Q<Label>("about-resting").text = _town.RestingText;
            root.Q<Label>("about-progress").text = _town.Discoveries;
            var study = _town.Research;
            bool active = study.TimeLeftText.Length > 0;
            root.Q<Label>("about-current").text = active ? study.Name + " · " + study.TimeLeftText : study.Name;
            VisualElement bar = root.Q("about-bar");
            UiKit.SetShown(bar, active);
            UiKit.SetProgress(bar, study.Permille, IntegerMath.PermilleScale);
        }

        /// <summary>The top-right gear toggle button.</summary>
        private Button? _toggle;

        /// <summary>The parchment panel (hidden while closed).</summary>
        private VisualElement? _panel;

        /// <summary>The Russian language button.</summary>
        private Button? _langRu;

        /// <summary>The English language button.</summary>
        private Button? _langEn;

        /// <summary>The music volume percentage label.</summary>
        private Label? _musicValue;

        /// <summary>The sound volume percentage label.</summary>
        private Label? _soundValue;

        /// <summary>The music mute toggle button.</summary>
        private Button? _musicMute;

        /// <summary>The sound effects mute toggle button.</summary>
        private Button? _soundMute;

        /// <summary>The haptics toggle button (M1-08 part B).</summary>
        private Button? _haptics;

        /// <summary>The orders notification toggle button.</summary>
        private Button? _notifyOrders;

        /// <summary>The skip-tutorial toggle button (M1-10 part B).</summary>
        private Button? _tutorialSkip;

        /// <summary>The research notification toggle button.</summary>
        private Button? _notifyResearch;

        /// <summary>The construction notification toggle button.</summary>
        private Button? _notifyConstruction;

        /// <summary>The courier rest notification toggle button (M1-11).</summary>
        private Button? _notifyCouriers;

        /// <summary>The storage full notification toggle button (M1-11).</summary>
        private Button? _notifyStorage;

        /// <summary>The quiet hours toggle button (M1-11).</summary>
        private Button? _quietHours;

        /// <summary>The quiet hours range label (M1-11).</summary>
        private Label? _quietHoursRange;

        /// <summary>The privacy policy link button.</summary>
        private Button? _privacy;

        /// <summary>The support link button name.</summary>
        private Button? _support;

        /// <summary>The player id info label.</summary>
        private Label? _playerId;

        /// <summary>The app version info label.</summary>
        private Label? _appVersion;

        /// <summary>The content version info label.</summary>
        private Label? _contentVersion;

        /// <summary>Raised when the settings panel opens, so <see cref="MenuGroup"/> can close every other open sheet.</summary>
        public event Action? Opened;

        /// <summary>Raised after the player accepts the restart confirmation.</summary>
        public event Action? RestartRequested;

        /// <summary>Prevent duplicate confirmations while the command is in flight.</summary>
        public void SetRestartBusy(bool busy)
        {
            Root?.Q<Button>("settings-restart-city").SetEnabled(!busy);
            Root?.Q<Button>("settings-restart-confirm").SetEnabled(!busy);
            Root?.Q<Button>("settings-restart-cancel").SetEnabled(!busy);
        }

        /// <summary>Show or dismiss the confirmation inside Settings.</summary>
        public void ShowRestartConfirmation(bool show)
        {
            if (Root?.Q("settings-restart-confirmation") is VisualElement confirmation)
            {
                UiKit.SetShown(confirmation, show);
            }
        }

        /// <summary>Dispatch the action only from a visible confirmation.</summary>
        public void PressRestartConfirm()
        {
            if (IsOpen && Root?.Q<Button>("settings-restart-confirm") is Button confirm && confirm.enabledSelf
                && Root.Q("settings-restart-confirmation") is VisualElement panel && !panel.ClassListContains(UiKit.Hidden))
            {
                RestartRequested?.Invoke();
            }
        }

        /// <summary>Callback used to open external URLs; defaults to <see cref="Application.OpenURL"/>, replaceable in tests.</summary>
        public Action<string> OpenUrl { get; set; } = Application.OpenURL;

        /// <summary>The root element of this screen's UI tree; null before <see cref="Create"/> finishes.</summary>
        public VisualElement? Root => _document != null ? _document.rootVisualElement : null;

        /// <summary>Whether the settings panel is currently open.</summary>
        public bool IsOpen { get; private set; }

        /// <summary>Creates the Settings screen under <paramref name="parent"/> bound to <paramref name="model"/>.</summary>
        /// <param name="parent">Transform to parent the screen object under.</param>
        /// <param name="model">View-model backing the controls.</param>
        /// <param name="town">The displayed town, when available.</param>
        public static SettingsScreen? Create(Transform parent, SettingsModel model, HudModel? town = null)
        {
            PanelSettings? panelSettings = Resources.Load<PanelSettings>(PanelSettingsPath);
            VisualTreeAsset? layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            if (panelSettings == null || layout == null)
            {
                ClientLog.Error("SettingsScreen: missing UI/PanelSettings or UI/Settings asset.");
                return null;
            }

            var host = new GameObject("SettingsScreen");
            host.transform.SetParent(parent, false);
            host.SetActive(false);
            var screen = host.AddComponent<SettingsScreen>();
            screen._model = model;
            screen._town = town;
            screen._document = host.AddComponent<UIDocument>();
            screen._document.panelSettings = panelSettings;
            screen._document.visualTreeAsset = layout;
            screen._document.sortingOrder = SortingOrder;
            host.SetActive(true);
            screen.Bind();
            return screen;
        }

        /// <summary>Opens or closes the settings panel, notifying <see cref="Opened"/> when transitioning to open.</summary>
        /// <param name="open">Whether the panel should be open.</param>
        public void SetOpen(bool open)
        {
            if (IsOpen == open)
            {
                return;
            }

            if (open)
            {
                SetAboutOpen(false);
            }

            IsOpen = open;
            ShowRestartConfirmation(false);
            if (_panel != null)
            {
                UiKit.SetShown(_panel, open);
            }

            if (open)
            {
                Refresh();
                Opened?.Invoke();
            }
        }

        /// <summary>Whether <paramref name="screenPosition"/> (pixels, origin bottom-left) hits the gear button or the open settings panel.</summary>
        /// <param name="screenPosition">Pointer position in Unity screen pixels.</param>
        public bool IsOverUi(Vector2 screenPosition)
        {
            return UiRoot.IsOver(Root, screenPosition);
        }

        /// <summary>Re-applies all localized texts and model values onto the controls.</summary>
        public void Refresh()
        {
            if (_model == null || Root == null)
            {
                return;
            }

            UxmlLocalizer.Apply(Root);

            if (_langRu != null && _langEn != null)
            {
                bool isRu = _model.Language == Language.Ru;
                _langRu.EnableInClassList("btn--primary", isRu);
                _langRu.EnableInClassList("btn--quiet", !isRu);
                _langEn.EnableInClassList("btn--primary", !isRu);
                _langEn.EnableInClassList("btn--quiet", isRu);
            }

            if (_musicValue != null)
            {
                _musicValue.text = Loc.Format("settings.percent", _model.MusicPercent);
            }

            if (_soundValue != null)
            {
                _soundValue.text = Loc.Format("settings.percent", _model.SoundPercent);
            }

            UpdateMute(_musicMute, _model.MusicMuted);
            UpdateMute(_soundMute, _model.SoundMuted);
            UpdateToggle(_haptics, _model.HapticsEnabled);

            UpdateToggle(_notifyOrders, _model.NotifyOrders);
            UpdateToggle(_notifyResearch, _model.NotifyResearch);
            UpdateToggle(_notifyConstruction, _model.NotifyConstruction);
            UpdateToggle(_notifyCouriers, _model.NotifyCouriers);
            UpdateToggle(_notifyStorage, _model.NotifyStorage);
            UpdateToggle(_quietHours, _model.QuietHoursEnabled);
            if (_quietHoursRange != null)
            {
                _quietHoursRange.text = Loc.Format("settings.quiet_hours_range", _model.QuietStartHour, _model.QuietEndHour);
            }
            if (_tutorialSkip != null)
            {
                _tutorialSkip.text = Loc.Get(_model.TutorialSkipped ? "settings.tutorial_skipped" : "settings.skip_tutorial");
                _tutorialSkip.EnableInClassList("btn--primary", _model.TutorialSkipped);
                _tutorialSkip.EnableInClassList("btn--quiet", !_model.TutorialSkipped);
            }

            if (_privacy != null)
            {
                _privacy.SetEnabled(_model.HasPrivacyPolicyUrl);
            }

            if (_support != null)
            {
                _support.SetEnabled(_model.HasSupportUrl);
            }

            if (_playerId != null)
            {
                _playerId.text = Loc.Format("settings.player_id", _model.PlayerId);
            }

            if (_appVersion != null)
            {
                _appVersion.text = Loc.Format("settings.app_version", _model.AppVersion);
            }

            if (_contentVersion != null)
            {
                _contentVersion.text = Loc.Format("settings.content_version", _model.ContentVersion);
            }
        }

        /// <summary>Looks up all UXML controls, pads by the safe area, and subscribes to button and model events.</summary>
        private void Bind()
        {
            VisualElement? root = Root;
            if (root == null || _model == null)
            {
                return;
            }

            VisualElement? layer = root.Q<VisualElement>(RootName);
            if (layer != null)
            {
                UiRoot.BindAndPadBySafeArea(layer, 8f);
            }

            var about = root.Q<Button>("about-toggle");
            UiKit.SetShown(about, _town != null);
            if (_town != null)
            {
                about.clicked += () => SetAboutOpen(!AboutOpen);
                root.Q<Button>("about-close").clicked += () => SetAboutOpen(false);
                _town.Changed += RefreshTown;
                RefreshTown();
            }

            _toggle = root.Q<Button>(ToggleName);
            _panel = root.Q<VisualElement>(PanelName);
            _langRu = root.Q<Button>(LangRuName);
            _langEn = root.Q<Button>(LangEnName);
            _musicValue = root.Q<Label>(MusicValueName);
            _soundValue = root.Q<Label>(SoundValueName);
            _musicMute = root.Q<Button>(MusicMuteName);
            _soundMute = root.Q<Button>(SoundMuteName);
            _haptics = root.Q<Button>(HapticsName);
            _notifyOrders = root.Q<Button>(NotifyOrdersName);
            _notifyResearch = root.Q<Button>(NotifyResearchName);
            _notifyConstruction = root.Q<Button>(NotifyConstructionName);
            _notifyCouriers = root.Q<Button>(NotifyCouriersName);
            _notifyStorage = root.Q<Button>(NotifyStorageName);
            _quietHours = root.Q<Button>(QuietHoursName);
            _quietHoursRange = root.Q<Label>(QuietHoursRangeName);
            _tutorialSkip = root.Q<Button>(TutorialSkipName);
            root.Q<Button>("settings-restart-city").clicked += () => ShowRestartConfirmation(true);
            root.Q<Button>("settings-restart-cancel").clicked += () => ShowRestartConfirmation(false);
            root.Q<Button>("settings-restart-confirm").clicked += PressRestartConfirm;
            _privacy = root.Q<Button>(PrivacyName);
            _support = root.Q<Button>(SupportName);
            _playerId = root.Q<Label>(PlayerIdName);
            _appVersion = root.Q<Label>(AppVersionName);
            _contentVersion = root.Q<Label>(ContentVersionName);

            if (_toggle != null)
            {
                _toggle.clicked += () => SetOpen(!IsOpen);
            }

            Button? close = root.Q<Button>(CloseName);
            if (close != null)
            {
                close.clicked += () => SetOpen(false);
            }

            if (_langRu != null)
            {
                _langRu.clicked += () => _model.SetLanguage(Language.Ru);
            }

            if (_langEn != null)
            {
                _langEn.clicked += () => _model.SetLanguage(Language.En);
            }

            Button? musicMinus = root.Q<Button>(MusicMinusName);
            if (musicMinus != null)
            {
                musicMinus.clicked += () => _model.StepMusicVolume(-VolumeStep);
            }

            Button? musicPlus = root.Q<Button>(MusicPlusName);
            if (musicPlus != null)
            {
                musicPlus.clicked += () => _model.StepMusicVolume(VolumeStep);
            }

            Button? soundMinus = root.Q<Button>(SoundMinusName);
            if (soundMinus != null)
            {
                soundMinus.clicked += () => _model.StepSoundVolume(-VolumeStep);
            }

            Button? soundPlus = root.Q<Button>(SoundPlusName);
            if (soundPlus != null)
            {
                soundPlus.clicked += () => _model.StepSoundVolume(VolumeStep);
            }

            if (_musicMute != null)
            {
                _musicMute.clicked += () => _model.ToggleMusicMuted();
            }

            if (_soundMute != null)
            {
                _soundMute.clicked += () => _model.ToggleSoundMuted();
            }

            if (_haptics != null)
            {
                _haptics.clicked += () => _model.ToggleHaptics();
            }

            if (_notifyOrders != null)
            {
                _notifyOrders.clicked += () => _model.SetNotifyOrders(!_model.NotifyOrders);
            }

            if (_notifyResearch != null)
            {
                _notifyResearch.clicked += () => _model.SetNotifyResearch(!_model.NotifyResearch);
            }

            if (_notifyConstruction != null)
            {
                _notifyConstruction.clicked += () => _model.SetNotifyConstruction(!_model.NotifyConstruction);
            }

            if (_notifyCouriers != null)
            {
                _notifyCouriers.clicked += () => _model.SetNotifyCouriers(!_model.NotifyCouriers);
            }

            if (_notifyStorage != null)
            {
                _notifyStorage.clicked += () => _model.SetNotifyStorage(!_model.NotifyStorage);
            }

            if (_quietHours != null)
            {
                _quietHours.clicked += () => _model.SetQuietHoursEnabled(!_model.QuietHoursEnabled);
            }

            if (_tutorialSkip != null)
            {
                _tutorialSkip.clicked += () => _model.SetTutorialSkipped(!_model.TutorialSkipped);
            }

            if (_privacy != null)
            {
                _privacy.clicked += () =>
                {
                    if (_model.HasPrivacyPolicyUrl)
                    {
                        OpenUrl(_model.PrivacyPolicyUrl);
                    }
                };
            }

            if (_support != null)
            {
                _support.clicked += () =>
                {
                    if (_model.HasSupportUrl)
                    {
                        OpenUrl(_model.SupportUrl);
                    }
                };
            }

            _model.Changed += Refresh;
            Refresh();
        }

        /// <summary>Unsubscribes from the model when this component is destroyed.</summary>
        private void OnDestroy()
        {
            if (_town != null)
            {
                _town.Changed -= RefreshTown;
            }

            if (_model != null)
            {
                _model.Changed -= Refresh;
            }
        }

        /// <summary>Updates a mute toggle button's text and danger/quiet style.</summary>
        private static void UpdateMute(Button? button, bool muted)
        {
            if (button == null)
            {
                return;
            }

            button.text = Loc.Get(muted ? "settings.muted" : "settings.mute");
            button.EnableInClassList("btn--danger", muted);
            button.EnableInClassList("btn--quiet", !muted);
        }

        /// <summary>Updates a notification toggle button's text and primary/quiet style.</summary>
        private static void UpdateToggle(Button? button, bool enabled)
        {
            if (button == null)
            {
                return;
            }

            button.text = Loc.Get(enabled ? "settings.on" : "settings.off");
            button.EnableInClassList("btn--primary", enabled);
            button.EnableInClassList("btn--quiet", !enabled);
        }
    }
}
