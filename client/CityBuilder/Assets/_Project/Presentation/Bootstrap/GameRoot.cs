#nullable enable

using System;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Audio;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Connection;
using CityBuilder.Client.Presentation.Feedback;
using CityBuilder.Client.Presentation.Hud;
using CityBuilder.Client.Presentation.Inspector;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Moments;
using CityBuilder.Client.Presentation.Notifications;
using CityBuilder.Client.Presentation.Orders;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Client.Presentation.Research;
using CityBuilder.Client.Presentation.Roads;
using CityBuilder.Client.Presentation.Routes;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Client.Presentation.Town;
using CityBuilder.Client.Presentation.Trips;
using CityBuilder.Client.Presentation.Tutorial;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Client.Presentation.WelcomeBack;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Bootstrap
{
    /// <summary>
    /// The composition root: the one place that builds the client's services by hand and hands them to the views
    /// (core-instructions/09, "Runtime structure"). <see cref="GameBootstrap"/> creates exactly one when the Bootstrap scene loads.
    /// It builds the API client from the settings asset, runs <see cref="StartupFlow"/> (login, content, city) and has the <see cref="ConnectionStatusView"/> show how it ended:
    /// "Connected" with the era and the coins, a message when the server cannot be used, or the fatal error screen when the server's content is invalid. Once connected it owns the city store, keeps the display city up to date for the views and builds the command sender they use.
    /// It creates the city's camera first (<see cref="CityWorld"/>, so the screen is cleared at once) and, once connected, shows the ground for the grid size of the rules and the buildings of the displayed city (<see cref="CityView"/>).
    /// It shows the top HUD (<see cref="HudView"/>) over the displayed city and the connection state.
    /// It also shows the build menu (<see cref="BuildMenu"/>), whose cards follow the displayed city, and tells the ground that a press on the menu or on the placement bar is not its own.
    /// It joins the menu, the ground, the placement bar and the command sender into the placement flow (<see cref="PlacementFlow"/>).
    /// The menus the player opens and closes (the build menu's sheet, the inspector, the research screen, the welcome-back report) are one <see cref="MenuGroup"/>: opening one closes the others.
    /// It also shows the building inspector (<see cref="BuildingInspector"/>) for the building on the tapped tile and joins it to the command sender (<see cref="InspectorFlow"/>).
    /// It also shows the research screen (<see cref="ResearchScreen"/>) for the city's era and joins it to the command sender (<see cref="ResearchFlow"/>); it is one more member of the menu group.
    /// It also shows the order board (<see cref="OrdersScreen"/>, <see cref="OrdersFlow"/>, M1-05): the Orders button with its badge and the sheet of merchant cards; a Trading Post's inspector opens it, and it is one more member of the menu group.
    /// It also shows the Chronicle (<see cref="ChronicleScreen"/>, <see cref="ChronicleFlow"/>, M1-04): the goal tracker under the HUD and the sheet of chapters and goals with their Claim buttons; it is one more member of the menu group.
    /// It also shows the welcome-back report (<see cref="WelcomeBackPanel"/>, <see cref="WelcomeBackFlow"/>) for any snapshot that settled five minutes or more, the first one included; the panel is one more member of the menu group.
    /// It also drives the connection monitor: it polls the city, goes quiet while the app is paused, and the status view says how the connection stands.
    /// The illustrated screen covers the town during loading or a lost connection. An incompatible version gets the update screen (<see cref="ConnectionBanner"/>, <see cref="ConnectionFlow"/>).
    /// Whenever the connection changes it tells the placement flow, the inspector and the research screen whether a command may be sent (<see cref="CommandAvailability"/>), so their buttons go off with the reason.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameRoot : MonoBehaviour
    {
        /// <summary>The API client settings asset, loaded by name from <c>Assets/_Project/Resources/Config</c>.</summary>
        private const string SettingsPath = "Config/ApiClientSettings";

        /// <summary>The connection status on the screen; null when an asset is missing and nothing is shown.</summary>
        private ConnectionStatusView? _status;

        /// <summary>Holds the last snapshot; the flow and, later, the command sender and the polling give it to this one store.</summary>
        private readonly ClientCityStore _cityStore = new ClientCityStore();

        /// <summary>The predicted city; null until the start has connected.</summary>
        private DisplayCity? _displayCity;

        /// <summary>The API client the start flow and the command sender share; null until the settings were read.</summary>
        private ApiClient? _api;

        /// <summary>The way every view gives the server a command; null until the start has connected.</summary>
        private CommandSender? _commandSender;

        /// <summary>The development login service (Editor and development builds only); null in release builds.</summary>
        private AuthService? _auth;

        /// <summary>The silent guest auth service used in release builds (M1-12, M1-14); null in development builds.</summary>
        private GuestAuthService? _guestAuth;

        /// <summary>The content the start loaded; the status words and the monitor's content version come from it. Null until connected.</summary>
        private GameContent? _content;

        /// <summary>Fetches new content before a snapshot of it is applied and announces it (M0-58); null until connected.</summary>
        private ContentSync? _sync;

        /// <summary>The dev player's name from the settings, for a new login; empty until the settings were read.</summary>
        private string _displayName = string.Empty;

        /// <summary>Privacy policy URL read from <see cref="ApiClientSettings"/> (filled in M1-17).</summary>
        private string _privacyPolicyUrl = string.Empty;

        /// <summary>Support URL read from <see cref="ApiClientSettings"/> (filled in M1-17).</summary>
        private string _supportUrl = string.Empty;

        /// <summary>App store URL read from <see cref="ApiClientSettings"/> for the M0-58 update gate (M1-14).</summary>
        private string _storeUrl = string.Empty;

        /// <summary>Last startup failure shown on the startup retry banner; null once connected.</summary>
        private ApiError? _startupError;

        /// <summary>Whether a startup retry is currently in progress.</summary>
        private bool _retryingStartup;

        /// <summary>Player settings persisted across restarts (M1-07 part C).</summary>
        private SettingsModel? _settings;

        /// <summary>The settings screen (M1-07 part C); null until the start has connected, or when its assets are missing.</summary>
        private SettingsScreen? _settingsScreen;

        /// <summary>The Chapter 1 tutorial advisor guide overlay (M1-10 part B); null until connected or when its assets are missing.</summary>
        private TutorialOverlay? _tutorialOverlay;

        /// <summary>The first-run premise/naming overlay and notification pre-prompt (M1-10 part C).</summary>
        private FirstRunOverlay? _firstRunOverlay;

        /// <summary>State machine for the opening 3 premise cards and town-naming moment (M1-10 part C).</summary>
        private FirstRunFlowModel? _firstRunFlow;

        /// <summary>Platform notification permission hook (M1-10 part C; native OS call wired in M1-11).</summary>
        private INotificationPermissionPrompt _notificationPrompt = NullNotificationPermissionPrompt.Instance;

        /// <summary>OS local notification platform adapter (M1-11 part B); persists across content reloads.</summary>
        private ILocalNotificationPlatform? _notificationPlatform;

        /// <summary>Coordinates notification planning, pause/resume scheduling, and tap routing (M1-11 part B).</summary>
        private NotificationCoordinator? _notifications;

        /// <summary>Transient tutorial step whose advisor banner the player dismissed in this session (M1-10 part B).</summary>
        private TutorialStepId _dismissedTutorialStep = TutorialStepId.None;

        /// <summary>Polls the city and tracks the connection state; null until the start has connected.</summary>
        private ConnectionMonitor? _monitor;

        /// <summary>The city's camera, light and ground; made in <c>Awake</c>, its ground once the content's grid size is known.</summary>
        private CityWorld? _world;

        /// <summary>The top HUD; null until the start has connected, or when its assets are missing.</summary>
        private HudView? _hud;

        /// <summary>The menus the player opens and closes as one group: opening one closes the others (owner directive OD-16).</summary>
        private MenuGroup _menus = new MenuGroup();

        /// <summary>The build menu; null until the start has connected, or when its assets are missing.</summary>
        private BuildMenu? _buildMenu;

        /// <summary>The placement bar; null until the start has connected, or when its assets are missing.</summary>
        private PlacementBar? _placementBar;

        /// <summary>The placement flow (pick a card, a tile, confirm); null until the start has connected, or when the menu or the bar is missing.</summary>
        private PlacementFlow? _placement;

        /// <summary>The building inspector; null until the start has connected, or when its assets are missing.</summary>
        private BuildingInspector? _inspector;

        /// <summary>Joins the tile selection, the inspector and the command sender; null until the start has connected, or when the inspector is missing.</summary>
        private InspectorFlow? _inspectorFlow;

        /// <summary>The manual trip flow state (CR-0008); null until the start has connected.</summary>
        private TripFlowModel? _trips;

        /// <summary>The manual trip bar (CR-0008); null until the start has connected, or when its assets are missing.</summary>
        private TripBar? _tripBar;

        /// <summary>Joins the inspector's Send trip button, the map selection, the trip bar and the command sender (CR-0008).</summary>
        private TripFlow? _tripFlow;

        /// <summary>The courier route editor state (CR-0008); null until the start has connected, or when its assets are missing.</summary>
        private RouteEditorModel? _routes;

        /// <summary>The courier route editor sheet (CR-0008); null until the start has connected, or when its assets are missing.</summary>
        private RouteEditorScreen? _routeScreen;

        /// <summary>Joins the inspector's Edit routes button, the map selection, the route editor sheet and the command sender (CR-0008).</summary>
        private RouteEditorFlow? _routeFlow;

        /// <summary>The road mode flow state (CR-0008); null until the start has connected.</summary>
        private RoadFlowModel? _roads;

        /// <summary>The road bar (CR-0008); null until the start has connected, or when its assets are missing.</summary>
        private RoadBar? _roadBar;

        /// <summary>Joins the build menu's Roads button, the map selection, the road bar and the command sender (CR-0008).</summary>
        private RoadFlow? _roadFlow;

        /// <summary>The research screen; null until the start has connected, or when its assets are missing.</summary>
        private ResearchScreen? _researchScreen;

        /// <summary>Joins the displayed city, the command sender and the research screen; null until the start has connected, or when the screen is missing.</summary>
        private ResearchFlow? _researchFlow;

        /// <summary>The Chronicle's sheet and goal tracker (M1-04); null until the start has connected, or when its assets are missing.</summary>
        private ChronicleScreen? _chronicleScreen;

        /// <summary>Joins the city store, the command sender and the Chronicle (M1-04); null until the start has connected, or when the screen is missing.</summary>
        private ChronicleFlow? _chronicleFlow;

        /// <summary>The order board's sheet and the Orders button (M1-05); null until the start has connected, or when its assets are missing.</summary>
        private OrdersScreen? _ordersScreen;

        /// <summary>Joins the city store, the command sender and the order board (M1-05); null until the start has connected, or when the screen is missing.</summary>
        private OrdersFlow? _ordersFlow;

        /// <summary>The welcome-back report; null until the start has connected, or when its assets are missing.</summary>
        private WelcomeBackPanel? _welcomePanel;

        /// <summary>Shows the welcome-back report for the snapshots the store takes; null until the start has connected, or when the panel is missing.</summary>
        private WelcomeBackFlow? _welcomeFlow;

        /// <summary>The re-energize popup (M0-C-5); null until the start has connected, or when its assets are missing.</summary>
        private ReenergizePrompt? _reenergizePrompt;

        /// <summary>Opens the re-energize popup for the delivery and route flows and sends its command; null while the popup is missing.</summary>
        private ReenergizePromptFlow? _reenergizeFlow;

        /// <summary>The town dialog (M1-06): demolish, cancel research, put away, name; null until the start has connected, or when its assets are missing.</summary>
        private TownDialog? _townDialog;

        /// <summary>Fills the town dialog and sends its commands (M1-06); null while the dialog is missing.</summary>
        private TownFlow? _townFlow;

        /// <summary>The connection banner and the blocking screen; null until the start has connected, or when its assets are missing.</summary>
        private ConnectionBanner? _connectionBanner;

        /// <summary>Joins the monitor, the city store and the banner; null until the start has connected, or when the banner is missing.</summary>
        private ConnectionFlow? _connectionFlow;

        /// <summary>The toasts on the screen; null until the start has connected.</summary>
        private ToastQueue? _toasts;

        /// <summary>Shows the toasts; null until the start has connected, or when its assets are missing.</summary>
        private ToastHost? _toastHost;

        /// <summary>Turns every command result into a toast; null until the start has connected.</summary>
        private CommandFeedback? _feedback;

        /// <summary>Client audio service (M1-08 part A), persists across content reloads.</summary>
        private AudioService? _audio;

        /// <summary>Bridges command outcomes and city snapshot diffs to audio effects (M1-08 part A).</summary>
        private AudioEventBridge? _audioBridge;

        /// <summary>Plays ambient work sounds for nearby working producer buildings (M1-08 part A).</summary>
        private ProductionAudioEmitter? _productionAudio;

        /// <summary>Last placement tile echoed through audio so unchanged refreshes stay silent.</summary>
        private GridCoordinate? _lastAudioPlacementTile;

        /// <summary>Haptics controller gated by player settings (M1-08 part B).</summary>
        private HapticsController? _haptics;

        /// <summary>Sequential celebration moment queue (M1-08 part B).</summary>
        private MomentQueue? _momentQueue;

        /// <summary>Celebration banner and fly-to-HUD view (M1-08 part B).</summary>
        private MomentBannerView? _momentBanner;

        /// <summary>Detects finished events and enqueues celebration moments (M1-08 part B).</summary>
        private MomentDetector? _momentDetector;

        /// <summary>Whether the application is currently paused in the background (M1-14: nothing runs while paused).</summary>
        private bool _isPaused;

        /// <summary>The audio service (M1-08 part A); null only before <c>Awake</c> has run.</summary>
        internal AudioService? Audio => _audio;

        /// <summary>The text the screen shows now, for tests and logs.</summary>
        public string CurrentStatusText { get; private set; } = string.Empty;

        /// <summary>The command sender the views use (<c>09</c> Commands); null until the start has connected.</summary>
        internal CommandSender? CommandSender => _commandSender;

        /// <summary>The connection monitor the views read the state from (<c>09</c> Polling); null until the start has connected.</summary>
        internal ConnectionMonitor? Connection => _monitor;

        /// <summary>The toasts (<c>09</c> Feedback); null until the start has connected.</summary>
        internal ToastQueue? Toasts => _toasts;

        /// <summary>The toast screen (<c>09</c> Feedback); null until the start has connected, or when its assets are missing.</summary>
        internal ToastHost? ToastHost => _toastHost;

        /// <summary>The top HUD (<c>09</c> HUD); null until the start has connected, or when its assets are missing.</summary>
        internal HudView? Hud => _hud;

        /// <summary>The build menu (<c>09</c> Build menu); null until the start has connected, or when its assets are missing.</summary>
        internal BuildMenu? BuildMenu => _buildMenu;

        /// <summary>The placement flow (<c>09</c> Placement); null until the start has connected, or when the menu or the bar is missing.</summary>
        internal PlacementFlow? Placement => _placement;

        /// <summary>The placement bar (<c>09</c> Placement); null until the start has connected, or when its assets are missing.</summary>
        internal PlacementBar? PlacementBar => _placementBar;

        /// <summary>The building inspector (<c>09</c> Building inspector); null until the start has connected, or when its assets are missing.</summary>
        internal BuildingInspector? Inspector => _inspector;

        /// <summary>The inspector's flow (<c>09</c> Building inspector); null until the start has connected, or when the inspector is missing.</summary>
        internal InspectorFlow? InspectorFlow => _inspectorFlow;

        /// <summary>The manual trip bar (CR-0008); null until the start has connected, or when its assets are missing.</summary>
        internal TripBar? TripBar => _tripBar;

        /// <summary>The manual trip flow (CR-0008); null until the start has connected, or when the bar or inspector is missing.</summary>
        internal TripFlow? TripFlow => _tripFlow;

        /// <summary>The courier route editor state (CR-0008); null until the start has connected, or when its assets are missing.</summary>
        internal RouteEditorModel? RouteEditor => _routes;

        /// <summary>The courier route editor sheet (CR-0008); null until the start has connected, or when its assets are missing.</summary>
        internal RouteEditorScreen? RouteEditorScreen => _routeScreen;

        /// <summary>The road bar (CR-0008); null until the start has connected, or when its assets are missing.</summary>
        internal RoadBar? RoadBar => _roadBar;

        /// <summary>The road flow (CR-0008); null until the start has connected, or when the bar or build menu is missing.</summary>
        internal RoadFlow? RoadFlow => _roadFlow;

        /// <summary>The research screen (<c>09</c> Research screen); null until the start has connected, or when its assets are missing.</summary>
        internal ResearchScreen? ResearchScreen => _researchScreen;

        /// <summary>The research screen's flow (<c>09</c> Research screen); null until the start has connected, or when the screen is missing.</summary>
        internal ResearchFlow? ResearchFlow => _researchFlow;

        /// <summary>The town dialog (M1-06), for tests; null while it is missing.</summary>
        internal TownDialog? TownDialog => _townDialog;

        /// <summary>The Chronicle (<c>09</c> Chronicle, M1-04); null until the start has connected, or when its assets are missing.</summary>
        internal ChronicleScreen? ChronicleScreen => _chronicleScreen;

        /// <summary>The Chronicle's flow (M1-04); null until the start has connected, or when the screen is missing.</summary>
        internal ChronicleFlow? ChronicleFlow => _chronicleFlow;

        /// <summary>The order board (<c>09</c> Order board, M1-05); null until the start has connected, or when its assets are missing.</summary>
        internal OrdersScreen? OrdersScreen => _ordersScreen;

        /// <summary>The order board's flow (M1-05); null until the start has connected, or when the screen is missing.</summary>
        internal OrdersFlow? OrdersFlow => _ordersFlow;

        /// <summary>The welcome-back panel (<c>09</c> Welcome-back report); null until the start has connected, or when its assets are missing.</summary>
        internal WelcomeBackPanel? WelcomePanel => _welcomePanel;

        /// <summary>The welcome-back flow (<c>09</c> Welcome-back report); null until the start has connected, or when the panel is missing.</summary>
        internal WelcomeBackFlow? WelcomeFlow => _welcomeFlow;

        /// <summary>The connection banner (<c>09</c> Connection states); null until the start has connected, or when its assets are missing.</summary>
        internal ConnectionBanner? ConnectionBanner => _connectionBanner;

        /// <summary>Player settings model (M1-07 part C).</summary>
        internal SettingsModel? Settings => _settings;

        /// <summary>The settings screen (M1-07 part C); null until the start has connected, or when its assets are missing.</summary>
        internal SettingsScreen? SettingsScreen => _settingsScreen;

        /// <summary>The Chapter 1 tutorial overlay (M1-10 part B); null until connected or when its assets are missing.</summary>
        internal TutorialOverlay? TutorialOverlay => _tutorialOverlay;

        /// <summary>The city's camera and ground (<c>09</c> City view); null only before <c>Awake</c> has run.</summary>
        internal CityWorld? World => _world;

        /// <summary>Whether the fatal error screen is up.</summary>
        public bool IsFatalErrorShown { get; private set; }

        /// <summary>Unity calls it once, right after the component is created: it creates the city's camera and the connection status.</summary>
        private void Awake()
        {
            // Cap mobile frame rate at 30 fps and suspend all work in the background to protect battery (M1-14, 09).
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = PerformanceBudgets.TargetFrameRate;
            Application.runInBackground = false;
            _settings = new SettingsModel(new PlayerPrefsSettingsStore());
            _settings.ApplyLanguage();
            // The camera comes first: it clears the screen, so an earlier text never shows through the status label.
            var worldObject = new GameObject("World");
            worldObject.transform.SetParent(transform, false);
            _world = worldObject.AddComponent<CityWorld>();
            _world.IsInputBlocked = () => _monitor?.State != ConnectionState.Connected;
            _audio = AudioService.Create(transform, _settings, _world.Camera, deferMusicStart: true);
            _haptics = new HapticsController(_settings, new UnityHapticsPlatform(), MomentConfig.Default, () => Time.realtimeSinceStartupAsDouble);
            _notificationPlatform = Application.platform == RuntimePlatform.Android
                ? (ILocalNotificationPlatform)new AndroidLocalNotificationPlatform()
                : NullLocalNotificationPlatform.Instance;
            _notificationPlatform.Initialize();
            _status = ConnectionStatusView.Create(transform);
            _connectionBanner = ConnectionBanner.Create(transform);
            if (_connectionBanner != null)
            {
                _connectionBanner.ActionRequested += OnStartupRetryRequested;
                _connectionBanner.StoreRequested += OnStartupStoreRequested;
                _connectionBanner.Show(ConnectionBannerModel.Loading(0));
            }
        }

        /// <summary>
        /// Unity calls it before the first frame: builds the services and runs the startup flow. <c>async void</c> because this is a Unity
        /// event method; nothing escapes it: the flow's problems are outcomes, a cancel (the object was destroyed) is the normal end, and
        /// anything else is logged.
        /// </summary>
        private async void Start()
        {
            await RunStartupAsync();
        }

        /// <summary>Runs or retries the startup flow; on recoverable failure or 426 shows the retry/store banner (M1-14 part C).</summary>
        private async System.Threading.Tasks.Task RunStartupAsync()
        {
            try
            {
                _retryingStartup = true;
                bool retrying = _startupError != null;
                bool updateGate = _startupError?.Code == ApiErrorCodes.UnsupportedClientVersion;
                if (updateGate)
                {
                    _connectionBanner?.Show(ConnectionBannerModel.ForStartupFailure(_startupError!, true, _storeUrl));
                }
                else
                {
                    ShowProgress(0);
                }

                // The document has built its tree by now (it does so when enabled), so the label can be set.
                Show(ConnectionStatusModel.Connecting());
                StartupFlow? flow = BuildStartupFlow();
                if (flow == null)
                {
                    _retryingStartup = false;
                    HideStartupScreen();
                    return;
                }

                StartupOutcome outcome = await flow.RunAsync(destroyCancellationToken, ShowProgress);
                _retryingStartup = false;
                Show(ConnectionStatusModel.From(outcome));
                if (outcome.Kind == StartupResultKind.Connected)
                {
                    _startupError = null;
                    // One sync for the sender and the monitor, so an answer of other content from either is fetched before it is applied (M0-58).
                    _sync = new ContentSync(new ContentService(_api!), outcome.Content!.ContentVersion);
                    _sync.ContentReplacing += TearDownContentParts;
                    _sync.ContentReplaced += BuildContentParts;
                    _commandSender = new CommandSender(
                        _api!, _cityStore, CommandPolicy.Default, _sync, () => _monitor?.State == ConnectionState.Connected);
                    CreateFeedback();
                    BuildContentParts(outcome.Content!, outcome.TimeScale);
                    var pollScheduler = new PollScheduler(
                        () => Time.realtimeSinceStartupAsDouble,
                        () => Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork
                            ? PollScheduler.MobileDataIntervalSeconds
                            : PollScheduler.DefaultIntervalSeconds);
                    Func<bool> isReachable = () => Application.internetReachability != NetworkReachability.NotReachable;
                    _monitor = _guestAuth != null
                        ? new ConnectionMonitor(_api!, _guestAuth, _cityStore, outcome.Content!.ContentVersion, pollScheduler, isReachable, _sync)
                        : new ConnectionMonitor(_api!, _auth!, _cityStore, outcome.Content!.ContentVersion, _displayName, pollScheduler, isReachable, _sync);
                    CreateConnectionBanner();
                    _monitor.StateChanged += OnConnectionChanged;
                    _commandSender.Completed += OnCommandCompleted;
                    // The label names the coins, which change with every snapshot, not only when the connection state does.
                    _cityStore.SnapshotChanged += OnConnectionChanged;
                }
                else
                {
                    // A failed connection is expected when no server runs: a warning, so a scene test or a player's log is not an error.
                    string reason = outcome.Error != null ? outcome.Error.ToString() : outcome.ContentErrors.Count + " content error(s)";
                    ClientLog.Warning("GameRoot: startup did not connect: " + reason);
                    if (outcome.Error != null)
                    {
                        _startupError = outcome.Error;
                        _connectionBanner?.Show(ConnectionBannerModel.ForStartupFailure(outcome.Error, false, _storeUrl));
                    }
                    else
                    {
                        HideStartupScreen();
                    }
                }

                // Keep the update gate in place during its retry.
                void ShowProgress(int completedSteps)
                {
                    if (!updateGate)
                    {
                        _connectionBanner?.Show(ConnectionBannerModel.Loading(completedSteps, retrying));
                    }
                }
            }
            catch (OperationCanceledException)
            {
                _retryingStartup = false;
                // The object was destroyed while a request was open (the scene reloaded or the app closed): nothing to show.
            }
            catch (Exception exception)
            {
                _retryingStartup = false;
                ClientLog.Exception(exception);
                HideStartupScreen();
                Show(ConnectionStatusModel.BadSettings("an unexpected error, see the log"));
            }
        }

        /// <summary>Reveals the fatal status view when startup cannot be retried.</summary>
        private void HideStartupScreen()
        {
            _connectionBanner?.Show(ConnectionBannerModel.Create(ConnectionState.Connected, 0, false));
        }

        /// <summary>Retries startup when the player taps Retry or Check again on the startup banner (M1-14 part C).</summary>
        private void OnStartupRetryRequested()
        {
            if (!_retryingStartup && _monitor == null)
            {
                _ = RunStartupAsync();
            }
        }

        /// <summary>Opens the configured app store page from the startup update-required blocker (M1-14 part C).</summary>
        private void OnStartupStoreRequested()
        {
            if (!string.IsNullOrWhiteSpace(_storeUrl))
            {
                Application.OpenURL(_storeUrl);
            }
        }

        /// <summary>
        /// Builds everything that is made of the game content: the displayed city and its prediction watch, the ground for the content's grid, the HUD,
        /// the build menu with the placement flow, the inspector, the research screen and the welcome-back report. It runs at the start and again
        /// whenever <see cref="ContentSync"/> has fetched other content (M0-58), after <see cref="TearDownContentParts"/> and with the new
        /// snapshot already in the city store. The command sender, the toasts, the monitor and the banner are not made of content and stay.
        /// </summary>
        private void BuildContentParts(GameContent content, int timeScale)
        {
            _content = content;
            var displayClock = new DisplayClock(_cityStore, timeScale);
            _displayCity = new DisplayCity(_cityStore, displayClock, content);
            if (Debug.isDebugBuild && _commandSender != null)
            {
                CommandSender sender = _commandSender;
                _ = new PredictionWatch(_cityStore, _displayCity, content, () => sender.Pending.Count > 0, ClientLog.Warning);
            }

            _world!.ShowGrid(new CityGrid(content.Rules.GridWidth, content.Rules.GridHeight), content.Map);
            _world.DisplayNow = () => displayClock.PreciseNow;
            _displayCity.Changed += ShowBuildings;
            Loc.LanguageChanged += OnLanguageChanged;
            CreateHud(content);
            CreateBuildMenu(content);
            CreatePlacement(content);
            CreateInspector(content);
            CreateResearchScreen(content);
            CreateTown(content);
            CreateChronicle(content);
            CreateOrders(content);
            CreateWelcomeBack(content, timeScale);
            CreateSettings(content);
            CreateNotifications(content, timeScale);
            CreateTutorial();
            AttachUiAudio();
            if (_commandSender != null)
            {
                _audioBridge = new AudioEventBridge(_commandSender, _cityStore, content, id => _audio?.PlaySfx(id));
            }

            _productionAudio = new ProductionAudioEmitter(AudioConfig.Default, (id, vol) => _audio?.PlayScaledSfx(id, vol));
            _momentQueue = new MomentQueue(MomentConfig.Default);
            _momentQueue.MomentStarted += OnMomentStarted;
            _momentBanner = MomentBannerView.Create(transform, _momentQueue);
            if (_commandSender != null)
            {
                _momentDetector = new MomentDetector(_commandSender, _cityStore, content, _momentQueue, timeScale);
                _momentDetector.BuildingFinished += OnBuildingFinished;
                _momentDetector.RewardEarned += OnRewardEarned;
            }

            ShowBuildings();
            // The label and the buttons follow the monitor's state; before the monitor exists (the start) this does nothing.
            OnConnectionChanged();
            _notifications?.RoutePendingLaunchNotification();
            if (_welcomePanel == null || !_welcomePanel.IsOpen)
            {
                _audio?.ScheduleMusicStart();
            }
        }

        /// <summary>
        /// Lets go of everything <see cref="BuildContentParts"/> made, because other content is about to replace the content they were made of
        /// (M0-58): the flows stop listening, the display city stops predicting, the screens are destroyed, and the menu group starts again. The
        /// ground and its building views are replaced by the next <see cref="CityWorld.ShowGrid"/>. Until the new parts exist nothing reads the store
        /// with the old content: <see cref="_content"/> is null, which the connection label takes as "nothing to show".
        /// </summary>
        private void TearDownContentParts()
        {
            _placement?.Dispose();
            _tripFlow?.Dispose();
            _routeFlow?.Dispose();
            _roadFlow?.Dispose();
            _inspectorFlow?.Dispose();
            _researchFlow?.Dispose();
            _chronicleFlow?.Dispose();
            _ordersFlow?.Dispose();
            _welcomeFlow?.Dispose();
            _reenergizeFlow?.Dispose();
            _townFlow?.Dispose();
            TearDownNotifications();
            _audioBridge?.Dispose();
            _audioBridge = null;
            _momentDetector?.Dispose();
            _momentDetector = null;
            if (_momentQueue != null)
            {
                _momentQueue.MomentStarted -= OnMomentStarted;
                _momentQueue.Clear();
                _momentQueue = null;
            }

            _productionAudio = null;
            _lastAudioPlacementTile = null;
            Loc.LanguageChanged -= OnLanguageChanged;
            if (_displayCity != null)
            {
                _displayCity.Changed -= ShowBuildings;
                _displayCity.Dispose();
            }

            DestroyView(_hud);
            DestroyView(_buildMenu);
            DestroyView(_placementBar);
            DestroyView(_tripBar);
            DestroyView(_routeScreen);
            DestroyView(_roadBar);
            DestroyView(_inspector);
            DestroyView(_researchScreen);
            DestroyView(_chronicleScreen);
            DestroyView(_ordersScreen);
            DestroyView(_welcomePanel);
            DestroyView(_reenergizePrompt);
            DestroyView(_townDialog);
            DestroyView(_settingsScreen);
            DestroyView(_tutorialOverlay);
            DestroyView(_firstRunOverlay);
            DestroyView(_momentBanner);
            _momentBanner = null;
            _settingsScreen = null;
            _tutorialOverlay = null;
            _firstRunOverlay = null;
            _firstRunFlow = null;
            _townDialog = null;
            _townFlow = null;
            _placement = null;
            _trips = null;
            _tripBar = null;
            _tripFlow = null;
            _routes = null;
            _routeScreen = null;
            _routeFlow = null;
            _roads = null;
            _roadBar = null;
            _roadFlow = null;
            _inspectorFlow = null;
            _researchFlow = null;
            _chronicleFlow = null;
            _ordersFlow = null;
            _welcomeFlow = null;
            _reenergizePrompt = null;
            _reenergizeFlow = null;
            _displayCity = null;
            _hud = null;
            _buildMenu = null;
            _placementBar = null;
            _inspector = null;
            _researchScreen = null;
            _chronicleScreen = null;
            _ordersScreen = null;
            _welcomePanel = null;
            _menus = new MenuGroup();
            _content = null;
        }

        /// <summary>Destroys the object of a screen when it was made; Unity removes it at the end of the frame.</summary>
        private static void DestroyView(Component? view)
        {
            if (view != null)
            {
                Destroy(view.gameObject);
            }
        }

        /// <summary>
        /// Unity calls it every frame: the display city predicts again when a whole second has passed, and the connection monitor polls the
        /// city when its schedule says so. Both do nothing on most frames.
        /// </summary>
        private void Update()
        {
            if (_isPaused)
            {
                return;
            }

            _displayCity?.Refresh();
            if (_monitor?.State == ConnectionState.Connected && _displayCity?.TakeChronicleRefreshRequest() == true)
            {
                _monitor.RequestPoll();
            }

            _ = _monitor?.TickAsync(destroyCancellationToken);
            _momentQueue?.Tick(Time.unscaledDeltaTime);
            if (_audio != null && _displayCity?.Current != null && _content != null && _world?.Rig != null)
            {
                Vector2 focus = _world.Rig.Model.Focus;
                int? inspectedId = _inspector != null && _inspector.IsShown ? _inspector.Model?.BuildingId : (int?)null;
                _productionAudio?.Tick(
                    _displayCity.Current,
                    _content,
                    focus.x,
                    focus.y,
                    _world.Rig.Model.Distance,
                    Time.realtimeSinceStartupAsDouble,
                    inspectedId);
                _audio.IsNearRiver = IsFocusNearWater(_content, focus.x, focus.y, AudioConfig.Default.ProductionSoundRadiusTiles);
            }
        }

        /// <summary>Unity calls it when the app goes to the background (<paramref name="pauseStatus"/> true) or comes back: no polling in the background, a poll at once on return.</summary>
        private void OnApplicationPause(bool pauseStatus)
        {
            _isPaused = pauseStatus;
            if (_world != null)
            {
                _world.enabled = !pauseStatus;
            }

            _monitor?.SetPaused(pauseStatus);
            _notifications?.OnApplicationPause(pauseStatus);
        }

        /// <summary>Unity calls it when the object is destroyed: the placement flow and the monitor no longer report to a screen that is gone.</summary>
        private void OnDestroy()
        {
            _placement?.Dispose();
            _tripFlow?.Dispose();
            _routeFlow?.Dispose();
            _roadFlow?.Dispose();
            _inspectorFlow?.Dispose();
            _researchFlow?.Dispose();
            _chronicleFlow?.Dispose();
            _welcomeFlow?.Dispose();
            _reenergizeFlow?.Dispose();
            _townFlow?.Dispose();
            TearDownNotifications();
            _audioBridge?.Dispose();
            _momentDetector?.Dispose();
            if (_momentQueue != null)
            {
                _momentQueue.MomentStarted -= OnMomentStarted;
            }

            _connectionFlow?.Dispose();
            _feedback?.Dispose();
            Loc.LanguageChanged -= OnLanguageChanged;
            if (_displayCity != null)
            {
                _displayCity.Changed -= ShowBuildings;
            }

            if (_sync != null)
            {
                _sync.ContentReplacing -= TearDownContentParts;
                _sync.ContentReplaced -= BuildContentParts;
            }

            if (_monitor != null)
            {
                _monitor.StateChanged -= OnConnectionChanged;
                if (_commandSender != null)
                {
                    _commandSender.Completed -= OnCommandCompleted;
                }

                _cityStore.SnapshotChanged -= OnConnectionChanged;
            }
        }

        /// <summary>The displayed city changed (a new snapshot, or a whole second of prediction): the building views follow it.</summary>
        private void ShowBuildings()
        {
            CityState? city = _displayCity?.Current;
            if (city != null)
            {
                _world!.ShowCity(city, _content);
                if (_content != null)
                {
                    _world.ShowCaravan(CaravanMarker.TileFor(city, _content, _cityStore.Snapshot?.Orders?.Caravan != null));
                }

                _hud?.Model?.Update(city, _monitor?.State ?? ConnectionState.Connected);
                _hud?.Model?.SetNextEvent(_notifications != null ? NextEventStripModel.Format(_notifications.Schedule.Events, city.Clock) : string.Empty);
                _buildMenu?.Model?.Update(city);
                _placement?.Update(city);
                _trips?.Update(city);
                _routes?.Update(city);
                _roads?.Update(city);
                _inspectorFlow?.Update(city);
                _researchFlow?.Update(city);
                _townFlow?.Update(city);
                _researchScreen?.SetCanCancel(city.ActiveResearch != null);
                if (_content != null)
                {
                    _buildMenu?.ShowDecorations(DecorationsTabModel.Create(_content, city));
                }

                _ordersFlow?.SetDisplayCity(city);
                _connectionFlow?.Update();
                RefreshTutorial(city);
            }
        }

        /// <summary>Re-localizes every active UI document and refreshes every view-model when the player switches language (M1-07).</summary>
        private void OnLanguageChanged(Language _)
        {
            UIDocument[] docs = GetComponentsInChildren<UIDocument>(true);
            for (int i = 0; i < docs.Length; i++)
            {
                UxmlLocalizer.Apply(docs[i].rootVisualElement);
            }

            ShowBuildings();
            OnConnectionChanged();
            _buildMenu?.RefreshLanguage();
            _placementBar?.RefreshLanguage();
            _researchScreen?.RefreshLanguage();
            _hud?.RefreshLanguage();
            _ordersScreen?.RefreshLanguage();
            _chronicleFlow?.Refresh();
            _chronicleScreen?.RefreshLanguage();
            _reenergizePrompt?.RefreshLanguage();
            _settingsScreen?.Refresh();
            _notifications?.OnSettingsChanged();
        }

        /// <summary>Creates the Settings screen and registers it with the shared <see cref="MenuGroup"/> (M1-07 part C).</summary>
        private void CreateSettings(GameContent content)
        {
            _settings ??= new SettingsModel(new PlayerPrefsSettingsStore());
            _settings.SetInfo(_displayName, Application.version, content.ContentVersion, _privacyPolicyUrl, _supportUrl);
            SettingsScreen? screen = _settingsScreen = SettingsScreen.Create(transform, _settings, _hud?.Model);
            if (screen != null)
            {
                screen.Opened += _menus.Join(screen.ClosePages).NotifyOpened;
                screen.RestartRequested += () => _ = RestartTownAsync(screen);
                screen.Opened += NotifyMenuAudio;
            }
        }

        /// <summary>Await the confirmed restart, then load the fresh town with the same account.</summary>
        private async Task RestartTownAsync(SettingsScreen screen)
        {
            if (_commandSender == null)
            {
                return;
            }

            screen.SetRestartBusy(true);
            try
            {
                CommandOutcome outcome = await _commandSender.SendAsync(CommandIntent.RestartCity(), destroyCancellationToken);
                if (outcome.IsSuccess && this != null)
                {
                    _settings?.SetTutorialSkipped(false);
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                }
            }
            catch (OperationCanceledException) when (destroyCancellationToken.IsCancellationRequested)
            {
                // Leaving the scene cancels the local wait. The server still owns the outcome.
            }
            finally
            {
                if (screen != null)
                {
                    screen.SetRestartBusy(false);
                }
            }
        }

        /// <summary>Creates the local notification coordinator and wires snapshot, settings, and permission hooks (M1-11 part B).</summary>
        private void CreateNotifications(GameContent content, int timeScale)
        {
            _settings ??= new SettingsModel(new PlayerPrefsSettingsStore());
            ILocalNotificationPlatform platform = _notificationPlatform ?? NullLocalNotificationPlatform.Instance;
            _notifications = new NotificationCoordinator(platform, new GameRootNotificationRouter(this), content, _settings, timeScale);
            _notificationPrompt = _notifications;
            _cityStore.SnapshotChanged += OnNotificationSnapshotChanged;
            _settings.Changed += OnNotificationSettingsChanged;
            if (_cityStore.Snapshot != null)
            {
                _notifications.OnSnapshot(_cityStore.Snapshot);
            }
        }

        /// <summary>Unsubscribes and clears the local notification coordinator on content reload or destroy.</summary>
        private void TearDownNotifications()
        {
            _cityStore.SnapshotChanged -= OnNotificationSnapshotChanged;
            if (_settings != null)
            {
                _settings.Changed -= OnNotificationSettingsChanged;
            }

            _notifications = null;
            _notificationPrompt = NullNotificationPermissionPrompt.Instance;
        }

        /// <summary>Updates the notification schedule whenever a new server snapshot arrives.</summary>
        private void OnNotificationSnapshotChanged()
        {
            if (_cityStore.Snapshot != null)
            {
                _notifications?.OnSnapshot(_cityStore.Snapshot);
                CityState? city = _displayCity?.Current;
                if (city != null && _notifications != null)
                {
                    _hud?.Model?.SetNextEvent(NextEventStripModel.Format(_notifications.Schedule.Events, city.Clock));
                }
            }
        }

        /// <summary>Updates the notification schedule whenever player notification settings change.</summary>
        private void OnNotificationSettingsChanged()
        {
            _notifications?.OnSettingsChanged();
        }

        /// <summary>Routes tapped local notifications to the right in-game screen (M1-11 part B).</summary>
        private sealed class GameRootNotificationRouter : INotificationRouter
        {
            /// <summary>Owning composition root.</summary>
            private readonly GameRoot _root;

            /// <summary>Creates a router bound to <paramref name="root"/>.</summary>
            public GameRootNotificationRouter(GameRoot root)
            {
                _root = root;
            }

            /// <inheritdoc/>
            public void OpenResearch()
            {
                _root._researchScreen?.SetOpen(true);
            }

            /// <inheritdoc/>
            public void OpenBuilding(int? buildingId)
            {
                CityState? city = _root._displayCity?.Current;
                if (city == null || !buildingId.HasValue)
                {
                    return;
                }

                if (city.TryGetBuilding(buildingId.Value, out Building? building))
                {
                    _root._world?.Selection?.Tap(new GridCoordinate(building.X, building.Y));
                }
            }

            /// <inheritdoc/>
            public void OpenCouriers(int? buildingId)
            {
                CityState? city = _root._displayCity?.Current;
                if (city == null)
                {
                    return;
                }

                if (buildingId.HasValue && city.TryGetBuilding(buildingId.Value, out Building? requested))
                {
                    _root._world?.Selection?.Tap(new GridCoordinate(requested.X, requested.Y));
                    return;
                }

                if (city.Couriers.Count > 0 && city.TryGetBuilding(city.Couriers[0].StationId, out Building? station))
                {
                    _root._world?.Selection?.Tap(new GridCoordinate(station.X, station.Y));
                }
            }

            /// <inheritdoc/>
            public void OpenOrders()
            {
                _root._ordersScreen?.SetOpen(true);
            }
        }

        /// <summary>
        /// Makes the toast queue and its screen, and the feedback that fills it from the command sender, so every command result is shown
        /// (<c>09</c> UX rules). The feedback works without the screen: a missing asset logs an error and the queue still fills.
        /// </summary>
        private void CreateFeedback()
        {
            _toasts = new ToastQueue();
            _toastHost = ToastHost.Create(transform, _toasts);
            _feedback = new CommandFeedback(_commandSender!, _toasts, ToastHost.NowMilliseconds);
        }

        /// <summary>
        /// Shows the top HUD for the displayed city. The indicator begins at the monitor's state, or at connected at the start (the monitor does not exist yet); the monitor's
        /// state replaces it from then on. Does nothing when there is no displayed city yet; the HUD logs an error and stays null when
        /// its assets are missing.
        /// </summary>
        private void CreateHud(GameContent content)
        {
            CityState? city = _displayCity?.Current;
            if (city == null)
            {
                return;
            }

            _hud = HudView.Create(transform, new HudModel(content, city, _monitor?.State ?? ConnectionState.Connected));
            if (_hud != null)
            {
                _hud.AnimateCounters = true;
            }
        }

        /// <summary>
        /// Shows the build menu for the displayed city and makes the ground leave a press on the menu to it. Does nothing when there is no
        /// displayed city yet; the menu logs an error and stays null when its assets are missing.
        /// </summary>
        private void CreateBuildMenu(GameContent content)
        {
            CityState? city = _displayCity?.Current;
            if (city == null)
            {
                return;
            }

            BuildMenu? menu = _buildMenu = BuildMenu.Create(transform, new BuildMenuModel(content, city));
            if (menu != null)
            {
                _world!.IsPointerOverUi = IsOverUi;
                menu.Opened += _menus.Join(() => menu.SetOpen(false)).NotifyOpened;
                menu.Opened += NotifyMenuAudio;
            }
        }

        /// <summary>
        /// Makes the placement flow over the menu, the ground and the command sender, with its bar. Does nothing when there is no build menu
        /// (its assets are missing: it logged an error) or the bar cannot be shown (it logged one too).
        /// </summary>
        private void CreatePlacement(GameContent content)
        {
            CityState? city = _displayCity?.Current;
            if (_buildMenu == null || _buildMenu.Model == null || city == null || _commandSender == null || _world!.Grid == null)
            {
                return;
            }

            var model = new PlacementFlowModel(content, _world.Grid);
            model.Update(city);
            PlacementBar? bar = PlacementBar.Create(transform, model);
            if (bar == null)
            {
                return;
            }

            _placementBar = bar;
            BuildMenu menu = _buildMenu;
            _placement = new PlacementFlow(
                model,
                menu.Model!,
                () => menu.SetOpen(false),
                _world,
                _commandSender,
                bar,
                () => _displayCity!.Current!.Era,
                destroyCancellationToken);
            model.Changed += () =>
            {
                GridCoordinate? tile = model.Tile;
                if (tile.HasValue && tile != _lastAudioPlacementTile)
                {
                    _lastAudioPlacementTile = tile;
                    _audio?.PlayUi(model.HintAt(tile.Value) == TileHint.Free ? UiAudioAction.PlaceOk : UiAudioAction.PlaceBad);
                }
                else if (!tile.HasValue)
                {
                    _lastAudioPlacementTile = null;
                }
            };
        }

        /// <summary>
        /// Shows the building inspector and joins it to the ground's tile selection, the placement flow's state and the command sender, and
        /// makes the ground leave a press on it to it. Does nothing when there is no command sender yet; the inspector logs an error and
        /// stays null when its assets are missing.
        /// </summary>
        private void CreateInspector(GameContent content)
        {
            CityState? city = _displayCity?.Current;
            if (_commandSender == null || _world!.Grid == null)
            {
                return;
            }

            _inspector = BuildingInspector.Create(transform);
            if (_inspector == null)
            {
                return;
            }

            _inspector.OpenBuildRequested += () => _buildMenu?.SetOpen(true);

            _reenergizePrompt = ReenergizePrompt.Create(transform);
            if (_reenergizePrompt != null)
            {
                _reenergizeFlow = new ReenergizePromptFlow(_reenergizePrompt, _commandSender, destroyCancellationToken);
            }

            if (city != null)
            {
                var trips = new TripFlowModel(content, _world.Grid);
                trips.Update(city);
                TripBar? tripBar = TripBar.Create(transform, trips);
                if (tripBar != null)
                {
                    _trips = trips;
                    _tripBar = tripBar;
                    _tripFlow = new TripFlow(trips, _world, _commandSender, tripBar, _inspector, destroyCancellationToken);
                    _tripFlow.ReenergizeNeeded += AskReenergize;
                    _ = _menus.Join(trips.Cancel);
                }

                var routes = new RouteEditorModel(content, _world.Grid);
                routes.Update(city);
                RouteEditorScreen? routeScreen = RouteEditorScreen.Create(transform);
                if (routeScreen != null)
                {
                    _routes = routes;
                    _routeScreen = routeScreen;
                    _routeFlow = new RouteEditorFlow(routes, _world, _commandSender, routeScreen, _inspector, destroyCancellationToken);
                    _routeFlow.ReenergizeNeeded += AskReenergize;
                    routeScreen.Opened += _menus.Join(_routeFlow.Close).NotifyOpened;
                    routeScreen.Opened += RefreshDock;
                    routes.Changed += RefreshDock;
                }

                if (_buildMenu != null)
                {
                    var roads = new RoadFlowModel(content, _world.Grid);
                    roads.Update(city);
                    RoadBar? roadBar = RoadBar.Create(transform, roads);
                    if (roadBar != null)
                    {
                        _roads = roads;
                        _roadBar = roadBar;
                        _roadFlow = new RoadFlow(roads, _world, _commandSender, roadBar, _buildMenu, _placement?.Model, _trips, destroyCancellationToken);
                        _ = _menus.Join(roads.Cancel);
                        if (_buildMenu.Model != null)
                        {
                            _buildMenu.Model.SelectionChanged += () =>
                            {
                                if (_buildMenu.Model.Selected.HasValue)
                                {
                                    roads.Cancel();
                                }
                            };
                        }
                    }
                }
            }

            var flow = _inspectorFlow = new InspectorFlow(content, _world, _commandSender, _inspector, _placement?.Model, destroyCancellationToken, _trips, _roads, _routes);
            _inspector.Opened += _menus.Join(flow.Close).NotifyOpened;
            _inspector.Opened += NotifyMenuAudio;
            _inspector.Opened += RefreshDock;
            _inspector.Closed += RefreshDock;
            _world.IsPointerOverUi = IsOverUi;
        }

        /// <summary>
        /// Hides the dock's Build and Research buttons while a building's menu is open (the inspector or the route editor) and brings them back
        /// when none is (CR-0008 D22, the owner's playtest point 4; gone, not faded, since playtest round 4).
        /// </summary>
        private void RefreshDock()
        {
            bool hidden = (_inspector != null && _inspector.IsShown) || (_routeScreen != null && _routeScreen.IsOpen)
                || (_ordersScreen != null && _ordersScreen.IsOpen);
            _buildMenu?.SetDockHidden(hidden);
            _chronicleScreen?.SetDockHidden(hidden);
            _ordersScreen?.SetDockHidden(hidden);
        }

        /// <summary>
        /// Shows the research screen, joins it to the command sender and to the menu group, and makes the ground leave a press on it to it. Does
        /// nothing when there is no command sender yet; the screen logs an error and stays null when its assets are missing.
        /// </summary>
        private void CreateResearchScreen(GameContent content)
        {
            if (_commandSender == null)
            {
                return;
            }

            _researchScreen = ResearchScreen.Create(transform);
            if (_researchScreen == null)
            {
                return;
            }

            var flow = _researchFlow = new ResearchFlow(content, _commandSender, _researchScreen, destroyCancellationToken);
            _researchScreen.Opened += _menus.Join(flow.Close).NotifyOpened;
            _researchScreen.Opened += NotifyMenuAudio;
            if (_hud != null)
            {
                _hud.ResearchRequested += () => _researchScreen?.SetOpen(true);
            }
            _world!.IsPointerOverUi = IsOverUi;
        }

        /// <summary>
        /// Makes the town dialog and its flow (M1-06) and joins them to the screens that ask: the inspector's Demolish and a tap on a decoration,
        /// the research screen's Cancel research, the build sheet's Rename town; the build menu's decorations start the placement's decoration mode. Does
        /// nothing when there is no command sender yet; the dialog logs an error and stays null when its assets are missing.
        /// </summary>
        private void CreateTown(GameContent content)
        {
            if (_commandSender != null)
            {
                _townDialog = TownDialog.Create(transform);
            }

            if (_townDialog != null && _commandSender != null)
            {
                TownFlow flow = _townFlow = new TownFlow(content, _townDialog, _commandSender, destroyCancellationToken);
                CityState? city = _displayCity?.Current;
                if (city != null)
                {
                    flow.Update(city);
                }

                if (_inspectorFlow != null)
                {
                    _inspectorFlow.DemolishAsked += flow.AskDemolish;
                    _inspectorFlow.DecorationTapped += tile => flow.AskPutAway(tile);
                }

                if (_researchScreen != null)
                {
                    _researchScreen.CancelResearchRequested += flow.AskCancelResearch;
                }

                if (_buildMenu != null)
                {
                    _buildMenu.RenameRequested += flow.AskRename;
                }
            }

            if (_buildMenu != null)
            {
                _buildMenu.DecorationPicked += decoration => _placement?.StartDecoration(decoration);
            }

            _world!.IsPointerOverUi = IsOverUi;
        }

        /// <summary>
        /// Shows the Chronicle (M1-04), joins it to the command sender, the city store and the menu group (OD-16), and makes the ground leave a
        /// press on it to it. The claim moment plays placeholders until M1-08. Does nothing when there is no command sender yet; the screen logs
        /// an error and stays null when its assets are missing.
        /// </summary>
        private void CreateChronicle(GameContent content)
        {
            if (_commandSender == null)
            {
                return;
            }

            _chronicleScreen = ChronicleScreen.Create(transform);
            if (_chronicleScreen == null)
            {
                return;
            }

            var flow = _chronicleFlow = new ChronicleFlow(content, _commandSender, _cityStore, _chronicleScreen, new AudioClaimHooks(id => _audio?.PlaySfx(id), OnGoalClaimEffect), destroyCancellationToken);
            _chronicleScreen.Opened += _menus.Join(flow.Close).NotifyOpened;
            _chronicleScreen.Opened += NotifyMenuAudio;
            _world!.IsPointerOverUi = IsOverUi;
        }

        /// <summary>
        /// Shows the order board (M1-05), joins it to the command sender, the city store and the menu group (OD-16), lets the inspector of a
        /// Trading Post open it for that post, and makes a Send on a missing good start a delivery to the Trading Post in the trip flow (the board
        /// closes so the trip bar shows). Does nothing when there is no command sender yet; the screen logs an error and stays null when its
        /// assets are missing.
        /// </summary>
        private void CreateOrders(GameContent content)
        {
            if (_commandSender == null)
            {
                return;
            }

            _ordersScreen = OrdersScreen.Create(transform);
            if (_ordersScreen == null)
            {
                return;
            }

            var flow = _ordersFlow = new OrdersFlow(content, _commandSender, _cityStore, _ordersScreen, destroyCancellationToken);
            _ordersScreen.Opened += _menus.Join(flow.Close).NotifyOpened;
            _ordersScreen.Opened += NotifyMenuAudio;
            _ordersScreen.Opened += RefreshDock;
            _ordersScreen.Closed += RefreshDock;
            _ordersScreen.SendGoodsRequested += StartOrderDelivery;
            if (_inspector != null)
            {
                _inspector.OrderBoardRequested += flow.OpenFor;
            }

            _world!.IsPointerOverUi = IsOverUi;
        }

        /// <summary>A Send on an order card's missing good (M1-05): the board closes and the trip flow opens ready to confirm the delivery.</summary>
        private void StartOrderDelivery(int sourceId, int targetId, string itemId)
        {
            _ordersFlow?.Close();
            _trips?.StartDelivery(sourceId, targetId, new CityBuilder.Simulation.ItemId(itemId));
        }

        /// <summary>
        /// Shows the welcome-back panel, joins it to the menu group and then makes the flow over the city store, so a report for the snapshot the
        /// start stored (the answer after a long absence) opens the panel through the group. Does nothing when its assets are missing: the panel
        /// logs an error and stays null.
        /// </summary>
        private void CreateWelcomeBack(GameContent content, int timeScale)
        {
            WelcomeBackPanel? panel = _welcomePanel = WelcomeBackPanel.Create(transform);
            if (panel == null)
            {
                return;
            }

            panel.Opened += _menus.Join(panel.Dismiss).NotifyOpened;
            panel.Opened += NotifyMenuAudio;
            panel.Dismissed += OnWelcomeBackDismissed;
            _welcomeFlow = new WelcomeBackFlow(content, _cityStore, panel, timeScale, _commandSender, destroyCancellationToken);
            _world!.IsPointerOverUi = IsOverUi;
        }

        /// <summary>Schedules background music startup after the welcome-back report is dismissed.</summary>
        private void OnWelcomeBackDismissed()
        {
            _audio?.ScheduleMusicStart();
        }

        /// <summary>
        /// Shows the connection banner and the blocking screen and joins them to the monitor and the city store. Does nothing when the monitor
        /// does not exist yet; the banner logs an error and stays null when its assets are missing.
        /// </summary>
        private void CreateConnectionBanner()
        {
            if (_monitor == null)
            {
                return;
            }

            if (_connectionBanner != null)
            {
                _connectionBanner.ActionRequested -= OnStartupRetryRequested;
                _connectionBanner.StoreRequested -= OnStartupStoreRequested;
                _connectionFlow = new ConnectionFlow(_monitor, _cityStore, _connectionBanner, _storeUrl);
                _world!.IsPointerOverUi = IsOverUi;
            }
        }

        /// <summary>Whether a screen position (pixels, origin bottom left) is over the build menu, the placement bar, the building inspector, the research screen, the welcome-back report or the connection banner (the whole screen while the blocking screen is up): a press there is the UI's, not the ground's.</summary>
        private bool IsOverUi(Vector2 screenPosition)
        {
            return (_hud != null && _hud.IsOverUi(screenPosition))
                || (_buildMenu != null && _buildMenu.IsOverUi(screenPosition))
                || (_placementBar != null && _placementBar.IsOverUi(screenPosition))
                || (_tripBar != null && _tripBar.IsOverUi(screenPosition))
                || (_routeScreen != null && _routeScreen.IsOverUi(screenPosition))
                || (_roadBar != null && _roadBar.IsOverUi(screenPosition))
                || (_inspector != null && _inspector.IsOverUi(screenPosition))
                || (_researchScreen != null && _researchScreen.IsOverUi(screenPosition))
                || (_chronicleScreen != null && _chronicleScreen.IsOverUi(screenPosition))
                || (_ordersScreen != null && _ordersScreen.IsOverUi(screenPosition))
                || (_welcomePanel != null && _welcomePanel.IsOverUi(screenPosition))
                || (_reenergizePrompt != null && _reenergizePrompt.IsOverUi(screenPosition))
                || (_townDialog != null && _townDialog.IsOverUi(screenPosition))
                || (_settingsScreen != null && _settingsScreen.IsOverUi(screenPosition))
                || (_tutorialOverlay != null && _tutorialOverlay.IsOverUi(screenPosition))
                || (_firstRunOverlay != null && _firstRunOverlay.IsOverUi(screenPosition))
                || (_momentBanner != null && _momentBanner.IsOverUi(screenPosition))
                || (_connectionBanner != null && _connectionBanner.IsOverUi(screenPosition));
        }

        /// <summary>Creates the Chapter 1 tutorial overlay (M1-10 part B) and subscribes to dismiss and settings changes.</summary>
        private void CreateTutorial()
        {
            _tutorialOverlay = TutorialOverlay.Create(transform);
            if (_tutorialOverlay == null)
            {
                return;
            }

            _tutorialOverlay.Dismissed += step =>
            {
                _dismissedTutorialStep = step;
                if (_displayCity?.Current != null)
                {
                    RefreshTutorial(_displayCity.Current);
                }
            };

            if (_settings != null)
            {
                _settings.Changed += () =>
                {
                    if (_displayCity?.Current != null)
                    {
                        RefreshTutorial(_displayCity.Current);
                    }
                };
            }

            if (_displayCity?.Current != null)
            {
                RefreshTutorial(_displayCity.Current);
            }

            _firstRunFlow = new FirstRunFlowModel();
            _firstRunOverlay = FirstRunOverlay.Create(transform, _firstRunFlow);
            if (_firstRunOverlay != null)
            {
                _firstRunOverlay.TownNameSubmitted += name =>
                {
                    if (_commandSender != null)
                    {
                        _ = _commandSender.SendAsync(CommandIntent.RenameCity(name), destroyCancellationToken);
                    }
                };
                _firstRunOverlay.NotificationsAllowed += () =>
                {
                    _settings?.MarkNotificationPromptAsked();
                    _notificationPrompt.RequestPermission();
                };
                _firstRunOverlay.NotificationsDeferred += () => _settings?.MarkNotificationPromptAsked();
                if (_displayCity?.Current != null && _content != null)
                {
                    _firstRunOverlay.SetTownContext(_content, _displayCity.Current);
                    _firstRunFlow.TryStart(
                        _content,
                        _displayCity.Current,
                        _cityStore?.Snapshot?.Chronicle,
                        _settings != null && _settings.TutorialSkipped);
                }
            }
        }

        /// <summary>Recomputes the snapshot-only tutorial guide model and pushes it to <see cref="_tutorialOverlay"/>.</summary>
        private void RefreshTutorial(CityState city)
        {
            if (_tutorialOverlay == null || _content == null)
            {
                return;
            }

            bool skipped = _settings != null && _settings.TutorialSkipped;
            TutorialGuideModel model = TutorialGuideModel.Create(
                _content,
                city,
                _cityStore?.Snapshot?.Chronicle,
                skipped,
                _dismissedTutorialStep);
            _tutorialOverlay.Show(model);

            if (_firstRunOverlay != null)
            {
                bool asked = _settings != null && _settings.NotificationPromptAsked;
                if (NotificationPromptModel.ShouldPrompt(_content, city, asked))
                {
                    _settings?.MarkNotificationPromptAsked();
                    _firstRunOverlay.ShowNotificationPrompt();
                }
            }
        }

        /// <summary>A delivery or a route needs a resting courier: opens the re-energize popup (M0-C-5).</summary>
        private void AskReenergize()
        {
            _reenergizeFlow?.Ask();
        }

        /// <summary>A command ended: the monitor hears its error, because a refused token needs a new login.</summary>
        private void OnCommandCompleted(CommandOutcome outcome)
        {
            if (outcome.Error != null)
            {
                _monitor?.ReportCommandError(outcome.Error);
            }
        }

        /// <summary>The monitor's state or error changed: the screen says how the connection stands now.</summary>
        private void OnConnectionChanged()
        {
            if (_monitor == null || _content == null)
            {
                return;
            }

            Show(ConnectionStatusModel.ForConnection(_monitor.State, _monitor.LastError, _content, _cityStore.Snapshot));
            CommandAvailability availability = CommandAvailability.For(_monitor.State);
            _placement?.Model.SetCommandAvailability(availability);
            _trips?.SetCommandAvailability(availability);
            _routes?.SetCommandAvailability(availability);
            _roads?.SetCommandAvailability(availability);
            _inspectorFlow?.SetCommandAvailability(availability);
            _researchFlow?.SetCommandAvailability(availability);
            _chronicleFlow?.SetCommandAvailability(availability);
            _ordersFlow?.SetCommandAvailability(availability);
            CityState? city = _displayCity?.Current;
            if (city != null)
            {
                _hud?.Model?.Update(city, _monitor.State);
            }
        }

        /// <summary>
        /// Builds the Net services from the settings asset and the flow over them. A missing asset or a setting the client refuses is shown
        /// as a fatal screen and logged as an error; the method then returns null.
        /// </summary>
        private StartupFlow? BuildStartupFlow()
        {
            var settings = Resources.Load<ApiClientSettings>(SettingsPath);
            if (settings == null)
            {
                ClientLog.Error($"GameRoot: the settings asset is missing: Assets/_Project/Resources/{SettingsPath}.asset.");
                Show(ConnectionStatusModel.BadSettings("the asset " + SettingsPath + " is missing"));
                return null;
            }

            ApiClient api;
            try
            {
                // The asset's address, or the player's -server-url option (M0-82, docs/BUILD.md). Plain http only in the Editor and
                // development players (07, M0-60): a release build sends its token over https only.
                string baseUrl = ServerAddress.Resolve(Environment.GetCommandLineArgs(), settings.BaseUrl);
                ClientLog.Info("GameRoot: server " + baseUrl);
                api = _api = new ApiClient(
                    baseUrl, settings.RequestTimeoutSeconds, new UnityWebRequestTransport(), allowInsecureHttp: Debug.isDebugBuild);
            }
            catch (ArgumentException exception)
            {
                ClientLog.Error("GameRoot: " + exception.Message);
                Show(ConnectionStatusModel.BadSettings(exception.Message));
                return null;
            }

            _displayName = settings.DevDisplayName;
            _privacyPolicyUrl = settings.PrivacyPolicyUrl;
            _supportUrl = settings.SupportUrl;
            _storeUrl = settings.StoreUrl;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Only the Editor and development players use dev-login and keep the dev token on the device (M0-38, M1-14).
            var auth = _auth = new AuthService(api, AccessTokenStores.For(Debug.isDebugBuild));
            return new StartupFlow(auth, new ContentService(api), api, _displayName, _cityStore);
#else
            // Release builds never contain dev-login: they authenticate via silent guest credentials (M1-12, M1-14).
            var guestAuth = _guestAuth = new GuestAuthService(api, new LocalFileGuestCredentialStore());
            return new StartupFlow(guestAuth, new ContentService(api), api, _cityStore);
#endif
        }

        /// <summary>Attaches click-audio listeners to every active UI document root (M1-08 part A).</summary>
        private void AttachUiAudio()
        {
            if (_audio == null)
            {
                return;
            }

            UIDocument[] docs = GetComponentsInChildren<UIDocument>(true);
            for (int i = 0; i < docs.Length; i++)
            {
                UiAudioHooks.Attach(docs[i].rootVisualElement, action => _audio?.PlayUi(action));
                UiMotionHooks.Attach(docs[i].rootVisualElement, strength => _haptics?.Trigger(strength));
            }
        }

        /// <summary>Triggers haptic feedback when a celebration moment starts (M1-08 part B).</summary>
        private void OnMomentStarted(MomentItem moment)
        {
            _haptics?.Trigger(moment.IsGrand ? HapticStrength.Celebration : HapticStrength.Medium);
        }

        /// <summary>Plays building completion rise, FX burst, and haptic feedback (M1-08 part B).</summary>
        private void OnBuildingFinished(int buildingId, bool isUpgrade)
        {
            _world?.CelebrateBuildingFinished(buildingId, isUpgrade);
            _haptics?.Trigger(HapticStrength.Medium);
        }

        /// <summary>Spawns a fly-to-HUD token when the player earns currency (M1-08 part B).</summary>
        private void OnRewardEarned(CityBuilder.Simulation.ItemId item, long amount)
        {
            if (_hud != null && _momentBanner != null && _hud.TryGetChipCenter(item, out Vector2 target))
            {
                _momentBanner.SpawnFlyToHud(item, amount, target);
            }
        }

        /// <summary>Plays visual and haptic celebration feedback when a Chronicle goal reward is claimed (M1-08 part B).</summary>
        private void OnGoalClaimEffect(CityBuilder.Simulation.GoalId goal)
        {
            _ = goal;
            _haptics?.Trigger(HapticStrength.Celebration);
            if (_world?.Rig != null)
            {
                Vector2 focus = _world.Rig.Model.Focus;
                _world.EmitBurst(FxTextureKind.Sparkle, new Vector3(focus.x, 0f, focus.y));
            }
        }

        /// <summary>Plays menu-open feedback without restarting music playback (M1-08 part A).</summary>
        private void NotifyMenuAudio()
        {
            _audio?.PlayUi(UiAudioAction.OpenMenu);
            _audio?.NotifyMenuChanged();
        }

        /// <summary>Returns whether any water tile lies within <paramref name="radiusTiles"/> of the camera focus.</summary>
        private static bool IsFocusNearWater(GameContent content, float focusX, float focusZ, float radiusTiles)
        {
            if (content.Map == null)
            {
                return false;
            }

            int r = Mathf.CeilToInt(radiusTiles);
            int minX = Mathf.Max(0, Mathf.FloorToInt(focusX) - r);
            int maxX = Mathf.Min(content.Rules.GridWidth - 1, Mathf.CeilToInt(focusX) + r);
            int minY = Mathf.Max(0, Mathf.FloorToInt(focusZ) - r);
            int maxY = Mathf.Min(content.Rules.GridHeight - 1, Mathf.CeilToInt(focusZ) + r);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (content.Map.TerrainAt(x, y) == CityBuilder.Simulation.Content.Terrain.Water)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Remembers what <paramref name="status"/> says, for tests and logs, and has the status view show it.</summary>
        private void Show(ConnectionStatusModel status)
        {
            CurrentStatusText = status.Headline;
            IsFatalErrorShown = status.IsFatal;
            if (_status != null)
            {
                _status.Show(status);
            }
        }
    }
}
