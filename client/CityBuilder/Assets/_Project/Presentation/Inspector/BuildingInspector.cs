#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Inspector
{
    /// <summary>
    /// The building inspector on the screen (M0-51): a thin component over a <see cref="BuildingInspectorModel"/>. It loads <c>UI/Inspector</c>
    /// from <c>Resources</c>, writes the model's words into the elements by name, enables the stepper's two buttons and the upgrade button by
    /// what the model allows, builds a courier station's deliveries with their Cancel buttons, and shows the panel while there is a model
    /// (<see cref="Show"/> with null hides it; <see cref="Opened"/> and <see cref="Closed"/> say when that changes). A press on a button only
    /// raises <see cref="MinusRequested"/>, <see cref="PlusRequested"/>, <see cref="UpgradeRequested"/>, <see cref="CancelLineRequested"/>,
    /// <see cref="CancelAllRequested"/> or <see cref="CloseRequested"/>: what
    /// they send, and when, is the flow's, and nothing here decides or calls the server. <c>GameRoot</c> creates it once the start has connected,
    /// with <see cref="Create"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildingInspector : MonoBehaviour
    {
        /// <summary>The inspector layout (UXML), loaded by name from <c>Assets/_Project/Resources</c>.</summary>
        private const string LayoutPath = "UI/Inspector";

        /// <summary>The panel settings the UI shares with the other screens.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>The root's padding in panel units before the safe area is added.</summary>
        private const float BasePadding = 8f;

        /// <summary>Drawn over the HUD (0.5) and under the build menu (1), so an open sheet covers the inspector and not the other way round.</summary>
        private const float SortingOrder = 0.8f;

        /// <summary>The name of the root element in <c>Inspector.uxml</c>.</summary>
        public const string RootName = "inspector-root";

        /// <summary>The name of the panel that is shown and hidden.</summary>
        public const string PanelName = "inspector-panel";

        /// <summary>The name of the element that holds the building's picture.</summary>
        public const string IconName = "inspector-icon";

        /// <summary>The name of the building's name label.</summary>
        public const string NameName = "inspector-name";

        /// <summary>The name of the level label.</summary>
        public const string LevelName = "inspector-level";

        /// <summary>The name of the status label.</summary>
        public const string StatusName = "inspector-status";

        /// <summary>The name of the stall explainer container (M1-10 part B).</summary>
        public const string StallBoxName = "inspector-stall";

        /// <summary>The name of the stall explanation label (M1-10 part B).</summary>
        public const string StallTextName = "inspector-stall-text";

        /// <summary>The name of the stall fix action button (M1-10 part B).</summary>
        public const string StallFixName = "inspector-stall-fix";

        /// <summary>The name of the time label.</summary>
        public const string TimeName = "inspector-time";

        /// <summary>The name of the timer: the time label over the progress bar, shown while the building's job has an end.</summary>
        public const string TimerName = "inspector-timer";

        /// <summary>The name of the timer's progress bar.</summary>
        public const string ProgressName = "inspector-progress";

        /// <summary>The name of the recipe label.</summary>
        public const string RecipeName = "inspector-recipe";

        /// <summary>The name of the rates label.</summary>
        public const string RatesName = "inspector-rates";

        /// <summary>The name of the building store label (CR-0008).</summary>
        public const string StoreName = "inspector-store";

        /// <summary>The name of the project needs label (CR-0008).</summary>
        public const string NeedsName = "inspector-needs";

        /// <summary>The button for using local stock on the waiting upgrade.</summary>
        public const string LocalUpgradeStockName = "inspector-local-upgrade-stock";

        /// <summary>The name of the running trips label (CR-0008).</summary>
        public const string TripsName = "inspector-trips";

        /// <summary>The name of the courier lines label of a courier station (CR-0008).</summary>
        public const string CouriersName = "inspector-couriers";

        /// <summary>The name of the column of a courier station's couriers, shown only on a courier station (CR-0008 D22).</summary>
        public const string CourierColumnName = "inspector-courier-column";

        /// <summary>The name of the element that holds each courier's deliveries with their Cancel buttons (CR-0008 amendment 1).</summary>
        public const string QueuesName = "inspector-queues";

        /// <summary>The name of the note under Edit routes: why it is off (CR-0008 D15).</summary>
        public const string RoutesNoteName = "inspector-routes-note";

        /// <summary>The USS class of one courier's deliveries.</summary>
        public const string QueueClass = "inspector-queue";

        /// <summary>The USS class of a delivery line's Cancel button.</summary>
        public const string QueueCancelClass = "inspector-queue-cancel";

        /// <summary>Every class of a delivery line's Cancel button: a compact quiet kit button in the line's row.</summary>
        public static readonly IReadOnlyList<string> QueueCancelClasses = new[] { "btn", "btn--sm", "btn--quiet", QueueCancelClass };

        /// <summary>The USS class of a courier's Cancel all button.</summary>
        public const string QueueCancelAllClass = "inspector-queue-cancel-all";

        /// <summary>The name of the Edit routes button of a courier station (CR-0008).</summary>
        public const string EditRoutesName = "inspector-edit-routes";

        /// <summary>The name of the Re-energize couriers button.</summary>
        public const string ReenergizeName = "inspector-reenergize";

        /// <summary>The name of the Pause / Resume button (CR-0008 D23).</summary>
        public const string PauseName = "inspector-pause";

        /// <summary>The name of the label under it: what the pause does now (CR-0008 D24).</summary>
        public const string PauseNoteName = "inspector-pause-note";

        /// <summary>The name of the Send trip button (CR-0008).</summary>
        public const string SendTripName = "inspector-send-trip";

        /// <summary>The name of the Order board button of a Trading Post (M1-05).</summary>
        public const string OrderBoardName = "inspector-order-board";

        /// <summary>The Trading Post's sale-mode controls within its stock section.</summary>
        private const string SaleModeName = "inspector-sale-mode";

        /// <summary>The option that keeps ordinary sales running when inputs are available.</summary>
        private const string SellImmediatelyName = "inspector-sell-immediately";

        /// <summary>The option that waits for full input stock between sales.</summary>
        private const string StockpileName = "inspector-stockpile";

        /// <summary>The sale input's current stock and effective limit.</summary>
        private const string SaleStockName = "inspector-sale-stock";

        /// <summary>The player-facing explanation of Stockpile mode.</summary>
        private const string SaleHelpName = "inspector-sale-help";

        /// <summary>The name of the Move button (M1-06).</summary>
        public const string MoveName = "inspector-move";

        /// <summary>The name of the Demolish button (M1-06).</summary>
        public const string DemolishName = "inspector-demolish";

        /// <summary>The name of the row that holds the worker stepper.</summary>
        public const string StepperName = "inspector-stepper";

        /// <summary>The name of the box around the stepper; hidden for a building that takes no workers (CR-0008-T3).</summary>
        public const string WorkersBoxName = "inspector-workers-box";

        /// <summary>The name of the scroll view around the body; it goes back to the top for another building.</summary>
        public const string ScrollName = "inspector-scroll";

        /// <summary>The name of the stepper's − button.</summary>
        public const string MinusName = "inspector-minus";

        /// <summary>The name of the stepper's value label.</summary>
        public const string WorkersName = "inspector-workers";

        /// <summary>The name of the stepper's + button.</summary>
        public const string PlusName = "inspector-plus";

        /// <summary>The name of the preview label (the rates at the pending value).</summary>
        public const string PreviewName = "inspector-preview";

        /// <summary>The name of the note under the stepper.</summary>
        public const string StepperNoteName = "inspector-stepper-note";

        /// <summary>The name of the upgrade section's title label.</summary>
        public const string UpgradeTitleName = "inspector-upgrade-title";

        /// <summary>The name of the upgrade cost label.</summary>
        public const string UpgradeCostName = "inspector-upgrade-cost";

        /// <summary>The name of the upgrade time label.</summary>
        public const string UpgradeTimeName = "inspector-upgrade-time";

        /// <summary>The name of the upgrade gain label.</summary>
        public const string UpgradeGainName = "inspector-upgrade-gain";

        /// <summary>The name of the upgrade note label (why the button is off).</summary>
        public const string UpgradeNoteName = "inspector-upgrade-note";

        /// <summary>The name of the Upgrade button.</summary>
        public const string UpgradeName = "inspector-upgrade";

        /// <summary>The name of the close button.</summary>
        public const string CloseName = "inspector-close";

        /// <summary>The UI document of the inspector; null before <see cref="Create"/> made it.</summary>
        private UIDocument? _document;

        /// <summary>What the screen shows now, or null for nothing.</summary>
        private BuildingInspectorModel? _model;

        /// <summary>The id of the building the panel shows; 0 while hidden.</summary>
        private int _shownBuildingId;

        /// <summary>The elements the inspector writes to; null until <c>Start</c> found them.</summary>
        private Elements? _elements;

        /// <summary>Raised when the player presses − (only while the model allows it).</summary>
        public event Action? MinusRequested;

        /// <summary>Raised when the player presses + (only while the model allows it).</summary>
        public event Action? PlusRequested;

        /// <summary>Raised when the player presses Upgrade (only while the model allows it).</summary>
        public event Action? UpgradeRequested;

        /// <summary>Raised when the player presses Use local stock.</summary>
        public event Action? LocalUpgradeStockRequested;

        /// <summary>Raised when the player presses Send trip (only while the model allows it; CR-0008).</summary>
        public event Action? SendTripRequested;

        /// <summary>Raised with the building's id when the player presses Order board (only on a finished Trading Post; M1-05).</summary>
        public event Action<int>? OrderBoardRequested;

        /// <summary>Raised when the player presses Edit routes (only on a courier station with couriers; CR-0008).</summary>
        public event Action? EditRoutesRequested;

        /// <summary>Raised when the player presses Cancel on a delivery line: the courier's slot and the line's id (CR-0008 D18).</summary>
        public event Action<int, int>? CancelLineRequested;

        /// <summary>Raised when the player presses Cancel all on a courier: its slot (CR-0008 D18).</summary>
        public event Action<int>? CancelAllRequested;

        /// <summary>Raised when the player presses Pause or Resume: true to pause, false to resume (CR-0008 D23).</summary>
        public event Action<bool>? PauseRequested;

        /// <summary>Raised when the player chooses a different ordinary sale mode.</summary>
        public event Action<bool>? SaleModeRequested;

        /// <summary>Raised when the player presses Re-energize couriers (CR-0008-T2 part E).</summary>
        public event Action? ReenergizeRequested;

        /// <summary>Raised when the player presses the close button.</summary>
        public event Action? CloseRequested;

        /// <summary>Raised when the player presses Move, with the shown building's id (M1-06).</summary>
        public event Action<int>? MoveRequested;

        /// <summary>Raised when the player presses Demolish, with the shown building's id (M1-06).</summary>
        public event Action<int>? DemolishRequested;

        /// <summary>Raised when the panel goes from hidden to shown (not when a shown panel gets another model), so the other menus can close (<see cref="MenuGroup"/>).</summary>
        public event Action? Opened;

        /// <summary>Raised when the panel goes from shown to hidden, so the dock's buttons come back (CR-0008 D22).</summary>
        public event Action? Closed;

        /// <summary>The root of the inspector's element tree; null when the layout was not loaded.</summary>
        public VisualElement? Root => _document == null ? null : _document.rootVisualElement;

        /// <summary>The native sell action the tutorial can highlight while stockpiling.</summary>
        public Button? SellImmediatelyButton => Root?.Q<Button>(SellImmediatelyName);

        /// <summary>What the screen shows now; null while the panel is hidden.</summary>
        public BuildingInspectorModel? Model => _model;

        /// <summary>Whether the panel is shown: there is a model and the elements exist.</summary>
        public bool IsShown => _elements != null && !_elements.Panel.ClassListContains(UiKit.Hidden);

        /// <summary>
        /// Makes the inspector: a child object of <paramref name="parent"/> with a <see cref="UIDocument"/> of the shared panel settings. The
        /// elements are found in <c>Start</c>, before the first frame, when the document's tree exists. Returns null, after logging one error
        /// that names the assets, when one is missing.
        /// </summary>
        /// <param name="parent">The object the inspector's object goes under.</param>
        public static BuildingInspector? Create(Transform parent)
        {
            var panelSettings = Resources.Load<PanelSettings>(PanelSettingsPath);
            var layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            if (panelSettings == null || layout == null)
            {
                ClientLog.Error(
                    "BuildingInspector: cannot show the inspector, an asset is missing under Assets/_Project/Resources: " +
                    $"{PanelSettingsPath} {(panelSettings == null ? "missing" : "found")}, " +
                    $"{LayoutPath} {(layout == null ? "missing" : "found")}.");
                return null;
            }

            // A UIDocument builds its tree when it is enabled, so it gets its settings while the object is still inactive.
            var inspectorObject = new GameObject("Building Inspector");
            inspectorObject.transform.SetParent(parent, false);
            inspectorObject.SetActive(false);
            var inspector = inspectorObject.AddComponent<BuildingInspector>();
            inspector._document = inspectorObject.AddComponent<UIDocument>();
            inspector._document.panelSettings = panelSettings;
            inspector._document.visualTreeAsset = layout;
            inspector._document.sortingOrder = SortingOrder;
            inspectorObject.SetActive(true);
            return inspector;
        }

        /// <summary>
        /// Shows <paramref name="model"/>, or hides the panel for null. A model equal to the one shown changes nothing, so the once-a-second
        /// refresh costs nothing while the words stay the same.
        /// </summary>
        /// <param name="model">What to show, or null for nothing.</param>
        public void Show(BuildingInspectorModel? model)
        {
            if (Equals(_model, model))
            {
                return;
            }

            _model = model;
            Refresh();
        }

        /// <summary>The player pressed −: what a finger on the button does, as a call. Does nothing unless the model allows it.</summary>
        public void PressMinus()
        {
            if (_model != null && _model.MinusEnabled)
            {
                MinusRequested?.Invoke();
            }
        }

        /// <summary>The player pressed +: what a finger on the button does, as a call. Does nothing unless the model allows it.</summary>
        public void PressPlus()
        {
            if (_model != null && _model.PlusEnabled)
            {
                PlusRequested?.Invoke();
            }
        }

        /// <summary>Requests a local stock contribution while the inspector permits it.</summary>
        private void PressLocalUpgradeStock()
        {
            if (_model?.CanSupplyUpgradeFromLocalStock == true)
            {
                LocalUpgradeStockRequested?.Invoke();
            }
        }

        /// <summary>The player pressed Upgrade: what a finger on the button does, as a call. Does nothing unless the model allows it.</summary>
        public void PressUpgrade()
        {
            if (_model != null && _model.CanUpgrade)
            {
                UpgradeRequested?.Invoke();
            }
        }

        /// <summary>Raised when the stall explainer's fix button asks to open the Build menu (M1-10 part B).</summary>
        public event Action? OpenBuildRequested;

        /// <summary>The player pressed the stall explainer's fix button (M1-10 part B).</summary>
        public void PressStallFix()
        {
            StallExplainerModel? stall = _model?.StallExplainer;
            if (stall == null)
            {
                return;
            }

            switch (stall.Action)
            {
                case StallFixAction.AssignWorker:
                    PressPlus();
                    break;
                case StallFixAction.OpenBuildMenu:
                    OpenBuildRequested?.Invoke();
                    break;
                case StallFixAction.SendDelivery:
                    PressSendTrip();
                    break;
                case StallFixAction.Resume:
                    PressPause();
                    break;
            }
        }

        /// <summary>The player pressed Order board: what a finger on the button does, as a call. Does nothing unless the model has the button (M1-05).</summary>
        public void PressOrderBoard()
        {
            if (_model != null && _model.HasOrderBoard)
            {
                OrderBoardRequested?.Invoke(_model.BuildingId);
            }
        }

        /// <summary>The player pressed Move: what a finger on the button does, as a call. Does nothing unless the model allows it (M1-06).</summary>
        public void PressMove()
        {
            if (_model != null && _model.CanMove)
            {
                MoveRequested?.Invoke(_model.BuildingId);
            }
        }

        /// <summary>The player pressed Demolish: what a finger on the button does, as a call. Does nothing unless the model allows it (M1-06).</summary>
        public void PressDemolish()
        {
            if (_model != null && _model.CanDemolish)
            {
                DemolishRequested?.Invoke(_model.BuildingId);
            }
        }

        /// <summary>The player pressed Send trip: what a finger on the button does, as a call. Does nothing unless the model allows it (CR-0008).</summary>
        public void PressSendTrip()
        {
            if (_model != null && _model.CanSendTrip)
            {
                SendTripRequested?.Invoke();
            }
        }

        /// <summary>The player pressed Edit routes: what a finger on the button does, as a call. Does nothing unless the model allows it (CR-0008).</summary>
        public void PressEditRoutes()
        {
            if (_model != null && _model.CanEditRoutes)
            {
                EditRoutesRequested?.Invoke();
            }
        }

        /// <summary>The player pressed Cancel on line <paramref name="lineId"/> of courier <paramref name="slot"/>: what a finger does, as a call. Does nothing for a line the model doesn't show.</summary>
        public void PressCancelLine(int slot, int lineId)
        {
            if (_model == null)
            {
                return;
            }

            foreach (CourierQueueModel queue in _model.Queues)
            {
                if (queue.Slot != slot)
                {
                    continue;
                }

                foreach (CourierQueueLine line in queue.Lines)
                {
                    if (line.LineId == lineId)
                    {
                        CancelLineRequested?.Invoke(slot, lineId);
                        return;
                    }
                }
            }
        }

        /// <summary>The player pressed Cancel all on courier <paramref name="slot"/>: what a finger does, as a call. Does nothing for a courier the model doesn't show.</summary>
        public void PressCancelAll(int slot)
        {
            if (_model == null)
            {
                return;
            }

            foreach (CourierQueueModel queue in _model.Queues)
            {
                if (queue.Slot == slot)
                {
                    CancelAllRequested?.Invoke(slot);
                    return;
                }
            }
        }

        /// <summary>Selects immediate sales when that would change the current confirmed mode.</summary>
        private void PressSellImmediately() => PressSaleMode(false);

        /// <summary>Selects stockpiling when that would change the current confirmed mode.</summary>
        private void PressStockpile() => PressSaleMode(true);

        /// <summary>Requests a changed mode when the inspector can send a command for the Trading Post.</summary>
        private void PressSaleMode(bool stockpile)
        {
            if (_model != null && _model.CanSetSaleMode && _model.IsStockpiling != stockpile)
            {
                SaleModeRequested?.Invoke(stockpile);
            }
        }

        /// <summary>The player pressed Pause or Resume: what a finger on the button does, as a call. Does nothing unless the model allows it.</summary>
        public void PressPause()
        {
            if (_model != null && _model.HasPause && _model.CanPause)
            {
                PauseRequested?.Invoke(!_model.IsPaused);
            }
        }

        /// <summary>The player pressed Re-energize couriers: what a finger on the button does, as a call. Does nothing unless the model shows it.</summary>
        public void PressReenergize()
        {
            if (_model != null && _model.HasReenergize)
            {
                ReenergizeRequested?.Invoke();
            }
        }

        /// <summary>The player pressed the close button: what a finger on the button does, as a call.</summary>
        public void PressClose()
        {
            CloseRequested?.Invoke();
        }

        /// <summary>
        /// Whether a screen position (pixels, origin bottom left) is over the panel. The ground ignores a press there. False before the UI
        /// exists and while the panel is hidden.
        /// </summary>
        public bool IsOverUi(Vector2 screenPosition)
        {
            return UiRoot.IsOver(Root, screenPosition);
        }

        /// <summary>Unity calls it before the first frame: the document's tree exists now, so the elements are found and the model is shown.</summary>
        private void Start()
        {
            VisualElement? root = Root;
            Elements? elements = root == null ? null : Elements.Find(root);
            if (root == null || elements == null)
            {
                ClientLog.Error("BuildingInspector: the layout lacks one of its elements (" + RootName + ", " + PanelName + ", ... see the name constants).");
                return;
            }

            _elements = elements;
            elements.Minus.clicked += PressMinus;
            elements.Plus.clicked += PressPlus;
            elements.Upgrade.clicked += PressUpgrade;
            elements.LocalUpgradeStock.clicked += PressLocalUpgradeStock;
            elements.SendTrip.clicked += PressSendTrip;
            elements.OrderBoard.clicked += PressOrderBoard;
            elements.EditRoutes.clicked += PressEditRoutes;
            elements.Reenergize.clicked += PressReenergize;
            elements.Pause.clicked += PressPause;
            elements.SellImmediately.clicked += PressSellImmediately;
            elements.Stockpile.clicked += PressStockpile;
            elements.StallFix.clicked += PressStallFix;
            elements.Close.clicked += PressClose;
            elements.Move.clicked += PressMove;
            elements.Demolish.clicked += PressDemolish;
            UiRoot.BindAndPadBySafeArea(root, BasePadding);
            Refresh();
        }

        /// <summary>Writes the model's words into the elements, enables the buttons by what the model allows, and shows the panel while there is a model.</summary>
        private void Refresh()
        {
            Elements? e = _elements;
            if (e == null)
            {
                return;
            }

            BuildingInspectorModel? model = _model;
            if (model != null && (model.BuildingId != _shownBuildingId || e.Panel.ClassListContains(UiKit.Hidden)))
            {
                // Another building, or the panel opening: its body starts at the top, so its first boxes and buttons are in view.
                e.Scroll.scrollOffset = Vector2.zero;
            }

            _shownBuildingId = model?.BuildingId ?? 0;
            bool wasHidden = e.Panel.ClassListContains(UiKit.Hidden);
            // Show the inspector immediately. Animating opacity after the first visible frame makes the panel flash.
            e.Panel.EnableInClassList(UiKit.Hidden, model == null);
            if (model == null)
            {
                if (!wasHidden)
                {
                    Closed?.Invoke();
                }

                return;
            }

            UiIcons.Show(e.Icon, UiIcons.ForBuilding(model.TypeId));
            e.Name.text = model.Name;
            e.Level.text = model.LevelText;
            SetLine(e.Status, model.StatusText);
            e.Time.text = model.TimeText;
            UiKit.SetShown(e.Timer, model.ProgressPermille.HasValue);
            UiKit.SetProgress(e.Progress, model.ProgressPermille ?? 0, 1000);
            UiKit.SetShown(e.Work, model.HasStepper || model.HasPause || model.StallExplainer != null || model.RecipeText.Length > 0 || model.RatesText.Length > 0);
            UiKit.SetShown(e.StallBox, model.StallExplainer != null);
            if (model.StallExplainer != null)
            {
                e.StallText.text = model.StallExplainer.ExplanationText;
                e.StallFix.text = model.StallExplainer.ActionText;
            }
            UiKit.SetShown(e.Stock, model.HasSendTrip || model.HasOrderBoard || model.StoreText.Length > 0
                || model.NeedsText.Length > 0 || model.TripsText.Length > 0);
            SetLine(e.Recipe, model.RecipeText);
            SetLine(e.Rates, model.RatesText);
            SetLine(e.Store, model.StoreText);
            SetLine(e.Needs, model.NeedsText);
            UiKit.SetShown(e.LocalUpgradeStock, model.HasLocalUpgradeStock);
            e.LocalUpgradeStock.SetEnabled(model.CanSupplyUpgradeFromLocalStock);
            SetLine(e.Trips, model.TripsText);
            SetLine(e.Couriers, model.CouriersText);
            bool station = model.CouriersText.Length > 0 || model.HasRouteEditor || model.HasReenergize || model.Queues.Count > 0;
            e.CourierColumn.style.display = station ? DisplayStyle.Flex : DisplayStyle.None;
            FillQueues(e.Queues, model);
            e.EditRoutes.style.display = model.HasRouteEditor ? DisplayStyle.Flex : DisplayStyle.None;
            e.EditRoutes.SetEnabled(model.CanEditRoutes);
            SetLine(e.RoutesNote, model.RoutesNote);
            e.Reenergize.style.display = model.HasReenergize ? DisplayStyle.Flex : DisplayStyle.None;
            e.Pause.style.display = model.HasPause ? DisplayStyle.Flex : DisplayStyle.None;
            e.Pause.text = model.PauseText;
            e.Pause.SetEnabled(model.CanPause);
            SetLine(e.PauseNote, model.PauseNote);
            e.SendTrip.style.display = model.HasSendTrip ? DisplayStyle.Flex : DisplayStyle.None;
            e.SendTrip.SetEnabled(model.CanSendTrip);
            UiKit.SetShown(e.SaleMode, model.HasOrderBoard);
            ApplySaleButton(e.SellImmediately, !model.IsStockpiling, model.CanSetSaleMode);
            ApplySaleButton(e.Stockpile, model.IsStockpiling, model.CanSetSaleMode);
            SetLine(e.SaleStock, model.SaleStockText);
            SetLine(e.SaleHelp, model.SaleHelp);
            e.OrderBoard.style.display = model.HasOrderBoard ? DisplayStyle.Flex : DisplayStyle.None;
            e.Stepper.style.display = model.HasStepper ? DisplayStyle.Flex : DisplayStyle.None;
            e.WorkersBox.style.display = model.HasStepper ? DisplayStyle.Flex : DisplayStyle.None;
            e.Workers.text = model.WorkersText;
            e.Minus.SetEnabled(model.MinusEnabled);
            e.Plus.SetEnabled(model.PlusEnabled);
            SetLine(e.Preview, model.PreviewText);
            SetLine(e.StepperNote, model.StepperNote);
            SetLine(e.UpgradeTitle, model.UpgradeTitle);
            SetLine(e.UpgradeCost, model.UpgradeCostText);
            SetLine(e.UpgradeTime, model.UpgradeTimeText);
            SetLine(e.UpgradeGain, model.UpgradeGainText);
            SetLine(e.UpgradeNote, model.UpgradeNote);
            e.Upgrade.SetEnabled(model.CanUpgrade);
            e.Move.SetEnabled(model.CanMove);
            e.Demolish.SetEnabled(model.CanDemolish);
            // At the highest level there is nothing to press: the title says so.
            e.Upgrade.style.display = model.UpgradeCostText.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            if (wasHidden)
            {
                Opened?.Invoke();
            }
        }

        /// <summary>Highlights the confirmed sale mode and displays whether a new selection can be sent.</summary>
        private static void ApplySaleButton(Button button, bool selected, bool enabled)
        {
            button.EnableInClassList("btn--primary", selected);
            button.EnableInClassList("btn--secondary", !selected);
            button.SetEnabled(enabled);
        }

        /// <summary>
        /// Rebuilds the couriers' deliveries: per courier with work a light box with its heading, one row per delivery line (its words and a
        /// Cancel button) and a Cancel all button (CR-0008 D18). The buttons call <see cref="PressCancelLine"/> and <see cref="PressCancelAll"/>.
        /// </summary>
        private void FillQueues(VisualElement holder, BuildingInspectorModel model)
        {
            holder.Clear();
            foreach (CourierQueueModel queue in model.Queues)
            {
                int slot = queue.Slot;
                var box = new VisualElement();
                box.AddToClassList(QueueClass);
                box.AddToClassList("box");
                box.AddToClassList("box--light");
                var title = new Label(queue.Title);
                title.AddToClassList("inspector-queue-title");
                title.AddToClassList("t-small");
                box.Add(title);
                foreach (CourierQueueLine line in queue.Lines)
                {
                    int lineId = line.LineId;
                    var row = new VisualElement();
                    row.AddToClassList("inspector-queue-row");
                    var text = new Label(line.Text);
                    text.AddToClassList("inspector-queue-text");
                    text.AddToClassList("t-small");
                    row.Add(text);
                    var cancel = new Button(() => PressCancelLine(slot, lineId)) { text = Loc.Get("common.cancel") };
                    foreach (string css in QueueCancelClasses)
                    {
                        cancel.AddToClassList(css);
                    }

                    row.Add(cancel);
                    box.Add(row);
                }

                var cancelAll = new Button(() => PressCancelAll(slot)) { text = queue.Lines.Count == 0 ? Loc.Get("routes.clear") : Loc.Get("inspector.cancel_all") };
                cancelAll.AddToClassList("btn");
                cancelAll.AddToClassList("btn--danger");
                cancelAll.AddToClassList(QueueCancelAllClass);
                box.Add(cancelAll);
                BookSurface.Apply(box);
                holder.Add(box);
            }
        }

        /// <summary>Sets a label's text and hides the label when the text is empty, so an empty line takes no room.</summary>
        private static void SetLine(Label label, string text)
        {
            label.text = text;
            label.style.display = text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// <summary>The elements of the layout the inspector writes to, found by name once.</summary>
        private sealed class Elements
        {
            /// <summary>The panel that is shown and hidden.</summary>
            public VisualElement Panel = null!;

            /// <summary>Optional work and inventory sections collapse when no rows apply.</summary>
            public VisualElement Work = null!, Stock = null!;

            /// <summary>The element that holds the building's picture.</summary>
            public VisualElement Icon = null!;

            /// <summary>The element that holds the worker stepper, and the box around it.</summary>
            public VisualElement Stepper = null!, WorkersBox = null!, StallBox = null!;

            /// <summary>The scroll view around the body.</summary>
            public ScrollView Scroll = null!;

            /// <summary>The timer (the time over the bar) and its progress bar.</summary>
            public VisualElement Timer = null!, Progress = null!;

            /// <summary>The courier station's column, and the element that holds the couriers' deliveries.</summary>
            public VisualElement CourierColumn = null!, Queues = null!;

            /// <summary>The labels the inspector writes.</summary>
            public Label Name = null!, Level = null!, Status = null!, StallText = null!, Time = null!, Recipe = null!, Rates = null!, Store = null!, Needs = null!,
                Trips = null!, Couriers = null!, RoutesNote = null!, Workers = null!, Preview = null!, StepperNote = null!, UpgradeTitle = null!, UpgradeCost = null!, UpgradeTime = null!,
                UpgradeGain = null!, UpgradeNote = null!, PauseNote = null!;

            /// <summary>The button that contributes eligible stock to the waiting upgrade.</summary>
            public Button LocalUpgradeStock = null!;

            /// <summary>The buttons.</summary>
            public Button Minus = null!, Plus = null!, Upgrade = null!, SendTrip = null!, OrderBoard = null!, EditRoutes = null!, Reenergize = null!, Pause = null!, StallFix = null!, Close = null!, Move = null!, Demolish = null!;

            /// <summary>The sale mode controls, visible only for a finished Trading Post.</summary>
            public VisualElement SaleMode = null!;

            /// <summary>The two ordinary sale modes.</summary>
            public Button SellImmediately = null!, Stockpile = null!;

            /// <summary>Capacity progress and help for the sale modes.</summary>
            public Label SaleStock = null!, SaleHelp = null!;

            /// <summary>Finds every element in <paramref name="root"/>; null when one is missing.</summary>
            public static Elements? Find(VisualElement root)
            {
                var found = new Elements
                {
                    Panel = root.Q<VisualElement>(PanelName),
                    Icon = root.Q<VisualElement>(IconName),
                    Stepper = root.Q<VisualElement>(StepperName),
                    Work = root.Q<VisualElement>("inspector-work"),
                    Stock = root.Q<VisualElement>("inspector-stock"),
                    WorkersBox = root.Q<VisualElement>(WorkersBoxName),
                    Scroll = root.Q<ScrollView>(ScrollName),
                    CourierColumn = root.Q<VisualElement>(CourierColumnName),
                    Queues = root.Q<VisualElement>(QueuesName),
                    RoutesNote = root.Q<Label>(RoutesNoteName),
                    Name = root.Q<Label>(NameName),
                    Level = root.Q<Label>(LevelName),
                    Status = root.Q<Label>(StatusName),
                    Time = root.Q<Label>(TimeName),
                    Timer = root.Q<VisualElement>(TimerName),
                    Progress = root.Q<VisualElement>(ProgressName),
                    Recipe = root.Q<Label>(RecipeName),
                    Rates = root.Q<Label>(RatesName),
                    Store = root.Q<Label>(StoreName),
                    Needs = root.Q<Label>(NeedsName),
                    LocalUpgradeStock = root.Q<Button>(LocalUpgradeStockName),
                    Trips = root.Q<Label>(TripsName),
                    Couriers = root.Q<Label>(CouriersName),
                    Workers = root.Q<Label>(WorkersName),
                    Preview = root.Q<Label>(PreviewName),
                    StepperNote = root.Q<Label>(StepperNoteName),
                    UpgradeTitle = root.Q<Label>(UpgradeTitleName),
                    UpgradeCost = root.Q<Label>(UpgradeCostName),
                    UpgradeTime = root.Q<Label>(UpgradeTimeName),
                    UpgradeGain = root.Q<Label>(UpgradeGainName),
                    UpgradeNote = root.Q<Label>(UpgradeNoteName),
                    Minus = root.Q<Button>(MinusName),
                    Plus = root.Q<Button>(PlusName),
                    Upgrade = root.Q<Button>(UpgradeName),
                    SendTrip = root.Q<Button>(SendTripName),
                    OrderBoard = root.Q<Button>(OrderBoardName),
                    SaleMode = root.Q<VisualElement>(SaleModeName),
                    SellImmediately = root.Q<Button>(SellImmediatelyName),
                    Stockpile = root.Q<Button>(StockpileName),
                    SaleStock = root.Q<Label>(SaleStockName),
                    SaleHelp = root.Q<Label>(SaleHelpName),
                    EditRoutes = root.Q<Button>(EditRoutesName),
                    Reenergize = root.Q<Button>(ReenergizeName),
                    Pause = root.Q<Button>(PauseName),
                    PauseNote = root.Q<Label>(PauseNoteName),
                    StallBox = root.Q<VisualElement>(StallBoxName),
                    StallText = root.Q<Label>(StallTextName),
                    StallFix = root.Q<Button>(StallFixName),
                    Close = root.Q<Button>(CloseName),
                    Move = root.Q<Button>(MoveName),
                    Demolish = root.Q<Button>(DemolishName),
                };
                bool complete = found.Panel != null && found.Icon != null && found.Stepper != null && found.Name != null && found.Level != null
                    && found.Status != null && found.Time != null && found.Timer != null && found.Progress != null && found.Recipe != null && found.Rates != null && found.Store != null
                    && found.Needs != null && found.LocalUpgradeStock != null && found.Trips != null && found.Couriers != null && found.Workers != null && found.Preview != null && found.StepperNote != null
                    && found.UpgradeTitle != null && found.UpgradeCost != null && found.UpgradeTime != null && found.UpgradeGain != null
                    && found.UpgradeNote != null && found.Minus != null && found.Plus != null && found.Upgrade != null
                    && found.SaleMode != null && found.SellImmediately != null && found.Stockpile != null && found.SaleStock != null && found.SaleHelp != null
                    && found.SendTrip != null && found.OrderBoard != null && found.EditRoutes != null && found.Reenergize != null && found.Pause != null && found.PauseNote != null && found.Close != null
                    && found.Move != null && found.Demolish != null
                    && found.Work != null && found.Stock != null && found.CourierColumn != null && found.Queues != null && found.RoutesNote != null && found.WorkersBox != null && found.Scroll != null
                    && found.StallBox != null && found.StallText != null && found.StallFix != null;
                return complete ? found : null;
            }
        }
    }
}
