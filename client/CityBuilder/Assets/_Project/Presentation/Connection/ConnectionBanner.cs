#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Connection
{
    /// <summary>
    /// Renders the illustrated loading and reconnect screen, or the update-required dialog. Each action raises an event,
    /// leaving startup and connection recovery to their existing flows.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ConnectionBanner : MonoBehaviour
    {
        /// <summary>The layout (UXML), loaded by name from <c>Assets/_Project/Resources</c>.</summary>
        private const string LayoutPath = "UI/ConnectionBanner";

        /// <summary>The panel settings the UI shares with the other screens.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>The padding in panel units before the safe area is added.</summary>
        private const float BasePadding = 8f;

        /// <summary>Drawn over every other screen, the welcome-back report (2.5) and the toasts (3) included: a game that does not match the server shows nothing true.</summary>
        private const float SortingOrder = 4f;

        /// <summary>The name of the root element in <c>ConnectionBanner.uxml</c>.</summary>
        public const string RootName = "connection-root";

        /// <summary>The illustrated screen that absorbs all input behind the safe-area controls.</summary>
        private const string ScreenName = "connection-screen";

        /// <summary>The number of startup stages, including building the town after fetching it.</summary>
        private const int StartupStageCount = 4;

        /// <summary>The width of the moving segment in a reconnect progress track, as a percentage.</summary>
        private const float ReconnectSegmentWidth = 28f;

        /// <summary>The name of the status card on the illustrated screen.</summary>
        public const string BannerName = "connection-banner";

        /// <summary>The name of the banner's message label.</summary>
        public const string MessageName = "connection-message";

        /// <summary>The name of the label with the age of the last sync.</summary>
        public const string SyncedName = "connection-synced";

        /// <summary>The name of the banner's action button.</summary>
        public const string ActionName = "connection-action";

        /// <summary>The name of the full-screen scrim of the blocking screen.</summary>
        public const string BlockerName = "connection-blocker";

        /// <summary>The name of the blocking screen's title label.</summary>
        public const string BlockerTitleName = "connection-blocker-title";

        /// <summary>The name of the blocking screen's message label.</summary>
        public const string BlockerMessageName = "connection-blocker-message";

        /// <summary>The name of the blocking screen's button.</summary>
        public const string BlockerActionName = "connection-blocker-action";

        /// <summary>The name of the blocking screen's store button (M1-14).</summary>
        public const string BlockerStoreName = "connection-blocker-store";

        /// <summary>The UI document; null before <see cref="Create"/> made it.</summary>
        private UIDocument? _document;

        /// <summary>The elements the component writes to; null until <c>Start</c> found them.</summary>
        private Elements? _elements;

        /// <summary>Moves the indeterminate progress segment while a reconnect poll is pending.</summary>
        private IVisualElementScheduledItem? _reconnectAnimation;

        /// <summary>What is shown; null before the first <see cref="Show"/>.</summary>
        private ConnectionBannerModel? _model;

        /// <summary>What the component shows now; null before the first <see cref="Show"/>.</summary>
        public ConnectionBannerModel? Model => _model;

        /// <summary>Raised when the player presses the action of the banner or of the blocking screen, and the action works.</summary>
        public event Action? ActionRequested;

        /// <summary>Raised when the player presses the store button on the blocking screen (M1-14).</summary>
        public event Action? StoreRequested;

        /// <summary>The root of the element tree; null when the layout was not loaded.</summary>
        public VisualElement? Root => _document == null ? null : _document.rootVisualElement;

        /// <summary>
        /// Makes the component: a child object of <paramref name="parent"/> with a <see cref="UIDocument"/> of the shared panel settings. The elements
        /// are found in <c>Start</c>, when the document's tree exists. Returns null, after logging one error that names the assets, when one is missing.
        /// </summary>
        /// <param name="parent">The object the component's object goes under.</param>
        public static ConnectionBanner? Create(Transform parent)
        {
            var panelSettings = Resources.Load<PanelSettings>(PanelSettingsPath);
            var layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            if (panelSettings == null || layout == null)
            {
                ClientLog.Error(
                    "ConnectionBanner: cannot show the connection state, an asset is missing under Assets/_Project/Resources: " +
                    $"{PanelSettingsPath} {(panelSettings == null ? "missing" : "found")}, " +
                    $"{LayoutPath} {(layout == null ? "missing" : "found")}.");
                return null;
            }

            // A UIDocument builds its tree when it is enabled, so it gets its settings while the object is still inactive.
            var bannerObject = new GameObject("Connection Banner");
            bannerObject.transform.SetParent(parent, false);
            bannerObject.SetActive(false);
            var banner = bannerObject.AddComponent<ConnectionBanner>();
            banner._document = bannerObject.AddComponent<UIDocument>();
            banner._document.panelSettings = panelSettings;
            banner._document.visualTreeAsset = layout;
            banner._document.sortingOrder = SortingOrder;
            bannerObject.SetActive(true);
            return banner;
        }

        /// <summary>Shows <paramref name="model"/>: the banner, the blocking screen or neither. The same model again changes nothing.</summary>
        /// <param name="model">What to show.</param>
        /// <exception cref="ArgumentNullException"><paramref name="model"/> is null.</exception>
        public void Show(ConnectionBannerModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            if (model.Equals(_model))
            {
                return;
            }

            _model = model;
            Refresh();
        }

        /// <summary>The player pressed the action: what a finger on either button does, as a call. Does nothing when nothing is shown or the action is off.</summary>
        public void PressAction()
        {
            ConnectionBannerModel? model = _model;
            if (model != null && model.IsAnythingShown && model.ActionEnabled)
            {
                ActionRequested?.Invoke();
            }
        }

        /// <summary>The player pressed the store button on the blocking screen (M1-14).</summary>
        public void PressStore()
        {
            ConnectionBannerModel? model = _model;
            if (model != null && model.IsBlocking && model.HasStoreButton)
            {
                StoreRequested?.Invoke();
            }
        }

        /// <summary>
        /// Whether either screen occupies this position (pixels, origin bottom left). Each takes the whole viewport while shown.
        /// </summary>
        public bool IsOverUi(Vector2 screenPosition)
        {
            return _model?.IsAnythingShown == true && Root?.panel != null
                && new Rect(0f, 0f, Screen.width, Screen.height).Contains(screenPosition);
        }

        /// <summary>Unity calls it before the first frame: the document's tree exists now, so the elements are found and the state is shown.</summary>
        private void Start()
        {
            VisualElement? root = Root;
            Elements? elements = root == null ? null : Elements.Find(root);
            if (root == null || elements == null)
            {
                ClientLog.Error("ConnectionBanner: the layout lacks one of its elements (" + RootName + ", " + BannerName + ", ... see the name constants).");
                return;
            }

            _elements = elements;
            elements.Action.clicked += PressAction;
            elements.BlockerAction.clicked += PressAction;
            if (elements.BlockerStore != null)
            {
                elements.BlockerStore.clicked += PressStore;
            }

            ApplyArtwork(elements);
            elements.Version.text = AppInfo.Version;
            UiRoot.BindAndPadBySafeArea(elements.SafeArea, BasePadding);
            UiRoot.BindAndPadBySafeArea(elements.Blocker, BasePadding);
            _reconnectAnimation = elements.Fill.schedule.Execute(MoveReconnectSegment).Every(33);
            _reconnectAnimation.Pause();
            Refresh();
        }

        /// <summary>Loads the delivered illustration and wordmark, leaving a solid backdrop and text title if missing.</summary>
        private static void ApplyArtwork(Elements elements)
        {
            var backdrop = Resources.Load<Texture2D>("UI/Loading/feature_graphic");
            if (backdrop != null)
            {
                elements.Screen.style.backgroundImage = new StyleBackground(backdrop);
            }
            else
            {
                ClientLog.Warning("Loading illustration is missing: UI/Loading/feature_graphic.");
            }

            var wordmark = Resources.Load<Texture2D>("UI/Loading/logo_ru");
            if (wordmark != null)
            {
                elements.Logo.style.backgroundImage = new StyleBackground(wordmark);
                UiKit.SetShown(elements.Title, false);
            }
            else
            {
                ClientLog.Warning("Loading wordmark is missing: UI/Loading/logo_ru.");
                UiKit.SetShown(elements.Logo, false);
            }
        }

        /// <summary>Moves the progress segment back and forth while a request with unknown duration is pending.</summary>
        private void MoveReconnectSegment()
        {
            if (_elements != null)
            {
                float offset = Mathf.PingPong(Time.realtimeSinceStartup * 85f, 100f - ReconnectSegmentWidth);
                _elements.Fill.style.left = Length.Percent(offset);
            }
        }

        /// <summary>Writes the model into the elements; does nothing before the elements exist (<c>Start</c> calls it again).</summary>
        private void Refresh()
        {
            Elements? e = _elements;
            ConnectionBannerModel? model = _model;
            if (e == null || model == null)
            {
                return;
            }

            UiKit.SetShown(e.Screen, model.IsBannerShown);
            // Loading and recovery feedback must be legible from the first frame.
            e.Banner.EnableInClassList(UiKit.Hidden, !model.IsBannerShown);
            bool hasRecoveryAction = model.IsBannerShown && model.ActionText.Length > 0;
            e.Banner.EnableInClassList("connection-banner--recovery", hasRecoveryAction);
            UiKit.SetShown(e.Blocker, model.IsBlocking);
            UiKit.SetShown(e.Synced, model.SyncedText.Length > 0 && !model.IsReconnecting);
            UiKit.SetShown(e.Action, hasRecoveryAction);
            UiKit.SetShown(e.Progress, model.StartupStepsCompleted.HasValue || model.IsReconnecting);

            if (model.IsReconnecting)
            {
                e.Fill.style.width = Length.Percent(ReconnectSegmentWidth);
                MoveReconnectSegment();
                _reconnectAnimation?.Resume();
            }
            else
            {
                _reconnectAnimation?.Pause();
                e.Fill.style.left = 0f;
                UiKit.SetProgress(e.Progress, model.StartupStepsCompleted.GetValueOrDefault(), StartupStageCount);
            }

            e.Message.text = model.Message;
            e.Synced.text = model.SyncedText;
            e.Action.text = model.IsBannerShown ? model.ActionText : e.Action.text;
            e.Action.SetEnabled(model.ActionEnabled);
            e.BlockerTitle.text = model.BlockingTitleText;
            e.BlockerMessage.text = model.BlockingMessageText;
            e.BlockerAction.text = model.IsBlocking ? model.ActionText : e.BlockerAction.text;
            e.BlockerAction.SetEnabled(model.ActionEnabled);
            if (e.BlockerStore != null)
            {
                UiKit.SetShown(e.BlockerStore, model.IsBlocking && model.HasStoreButton);
                if (model.HasStoreButton)
                {
                    e.BlockerStore.text = model.StoreButtonText;
                }
            }
        }

        /// <summary>The elements of the layout the component writes to, found by name once.</summary>
        private sealed class Elements
        {
            /// <summary>The full-screen backdrop and its inset controls, including the logo and progress bar.</summary>
            public VisualElement Screen = null!, SafeArea = null!, Logo = null!, Progress = null!, Fill = null!;

            /// <summary>The status card and the full-screen scrim of the blocking screen, which are shown and hidden.</summary>
            public VisualElement Banner = null!, Blocker = null!;

            /// <summary>The labels the component writes.</summary>
            public Label Message = null!, Synced = null!, BlockerTitle = null!, BlockerMessage = null!, Title = null!, Version = null!;

            /// <summary>The banner's button and the blocking screen's action and optional store buttons.</summary>
            public Button Action = null!, BlockerAction = null!;

            /// <summary>The blocking screen's store button (M1-14); optional for backward compatibility with minimal test layouts.</summary>
            public Button? BlockerStore;

            /// <summary>Finds every element in <paramref name="root"/>; null when one is missing.</summary>
            public static Elements? Find(VisualElement root)
            {
                var found = new Elements
                {
                    Screen = root.Q<VisualElement>(ScreenName),
                    SafeArea = root.Q<VisualElement>("connection-screen-safe"),
                    Logo = root.Q<VisualElement>("connection-logo"),
                    Progress = root.Q<VisualElement>("connection-progress"),
                    Fill = root.Q<VisualElement>("connection-progress-fill"),
                    Title = root.Q<Label>("connection-title"),
                    Version = root.Q<Label>("connection-version"),
                    Banner = root.Q<VisualElement>(BannerName),
                    Blocker = root.Q<VisualElement>(BlockerName),
                    Message = root.Q<Label>(MessageName),
                    Synced = root.Q<Label>(SyncedName),
                    BlockerTitle = root.Q<Label>(BlockerTitleName),
                    BlockerMessage = root.Q<Label>(BlockerMessageName),
                    Action = root.Q<Button>(ActionName),
                    BlockerAction = root.Q<Button>(BlockerActionName),
                    BlockerStore = root.Q<Button>(BlockerStoreName),
                };
                bool complete = found.Banner != null && found.Blocker != null && found.Message != null && found.Synced != null
                    && found.BlockerTitle != null && found.BlockerMessage != null && found.Action != null && found.BlockerAction != null
                    && found.Screen != null && found.SafeArea != null && found.Logo != null && found.Progress != null
                    && found.Fill != null && found.Title != null && found.Version != null;
                return complete ? found : null;
            }
        }
    }
}
