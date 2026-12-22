#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Moments;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Hud
{
    /// <summary>
    /// The top HUD on the screen (M0-49): a thin component over a <see cref="HudModel"/>. It loads <c>UI/Hud</c> and <c>UI/HudChip</c> from
    /// <c>Resources</c>, makes one chip per <see cref="ItemChipModel"/> and writes the model's texts into the labels by name. The running research
    /// fills the kit's gold progress bar from its permille (CR-0014-T2; it was a ring drawn with a painter). It refreshes only when the model says
    /// something changed (at most once a second, with the displayed city), never in <c>Update</c>, and it takes no pointer: a drag that starts on
    /// the HUD still pans the ground. It decides nothing and sends nothing. <c>GameRoot</c> creates it once the start has connected, with
    /// <see cref="Create"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudView : MonoBehaviour
    {
        /// <summary>The HUD layout (UXML), loaded by name from <c>Assets/_Project/Resources</c>.</summary>
        private const string LayoutPath = "UI/Hud";

        /// <summary>The layout of one item chip, cloned once per item.</summary>
        private const string ChipLayoutPath = "UI/HudChip";

        /// <summary>The panel settings the UI shares with the other screens.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>The root's padding in panel units before the safe area is added.</summary>
        private const float BasePadding = 8f;

        /// <summary>Drawn under the build menu (sort order 1), the placement bar (2) and the toasts (3).</summary>
        private const float SortingOrder = 0.5f;

        /// <summary>The name of the root element in <c>Hud.uxml</c>.</summary>
        public const string RootName = "hud-root";

        /// <summary>The name of the row the chips go into.</summary>
        public const string ChipListName = "hud-chips";

        /// <summary>The name of the label with the free and provided workers.</summary>
        public const string WorkersName = "hud-workers";

        /// <summary>The name of the label with the busy builders and the slots.</summary>
        public const string BuildersName = "hud-builders";

        /// <summary>The name of the workers icon.</summary>
        public const string WorkersIconName = "hud-workers-icon";

        /// <summary>The name of the builders icon.</summary>
        public const string BuildersIconName = "hud-builders-icon";

        /// <summary>The name of the box that holds the notice while couriers rest; hidden when none does.</summary>
        public const string RestingBoxName = "hud-resting-box";

        /// <summary>The name of the notice's picture.</summary>
        public const string RestingIconName = "hud-resting-icon";

        /// <summary>The name of the notice's text.</summary>
        public const string RestingName = "hud-resting";

        /// <summary>The name of the research's picture.</summary>
        public const string ResearchIconName = "hud-research-icon";

        /// <summary>The name of the running research's progress: the kit's gold bar, hidden while no research runs.</summary>
        public const string ResearchProgressName = "hud-research-progress";

        /// <summary>The name of the label with the running research's name.</summary>
        public const string ResearchNameName = "hud-research-name";

        /// <summary>The name of the label with the time left.</summary>
        public const string ResearchTimeName = "hud-research-time";

        /// <summary>The name of the era badge.</summary>
        public const string EraName = "hud-era";

        /// <summary>The name of the town's name label (M1-06).</summary>
        public const string TownName = "hud-town";

        /// <summary>The name of the passive "next" event strip label (M1-11 part C).</summary>
        public const string NextEventName = "hud-next";

        /// <summary>The name of the connection indicator's dot.</summary>
        public const string ConnectionDotName = "hud-connection-dot";

        /// <summary>The name of the connection indicator's word.</summary>
        public const string ConnectionTextName = "hud-connection-text";

        /// <summary>The name of a chip's root in <c>HudChip.uxml</c>.</summary>
        public const string ChipName = "hud-chip";

        /// <summary>The name of a chip's icon placeholder.</summary>
        public const string ChipIconName = "hud-chip-icon";

        /// <summary>The name of a chip's stock label.</summary>
        public const string ChipStockName = "hud-chip-stock";

        /// <summary>The name of a chip's cap label.</summary>
        public const string ChipCapName = "hud-chip-cap";

        /// <summary>The name of a chip's rate label.</summary>
        public const string ChipRateName = "hud-chip-rate";

        /// <summary>The USS class of a chip icon that shows a picture instead of the item's first letter.</summary>
        public const string ChipIconPictureClass = "hud-chip-icon--picture";

        /// <summary>The USS class of a chip whose item is at its cap.</summary>
        public const string ChipFullClass = "hud-chip--full";

        /// <summary>The USS class of a rate that rises.</summary>
        public const string RateRisingClass = "hud-rate--rising";

        /// <summary>The USS class of a rate that falls.</summary>
        public const string RateFallingClass = "hud-rate--falling";

        /// <summary>The USS class of the connection dot while connected.</summary>
        public const string DotOkClass = "dot--go";

        /// <summary>The USS class of the connection dot while starting.</summary>
        public const string DotPendingClass = "dot--warn";

        /// <summary>The USS class of the connection dot while the connection is down.</summary>
        public const string DotProblemClass = "dot--stop";

        /// <summary>The model the screen shows; null before <see cref="Create"/>.</summary>
        private HudModel? _model;

        /// <summary>The UI document of the HUD; null before <see cref="Create"/> made it.</summary>
        private UIDocument? _document;

        /// <summary>The chip layout to clone; null before <see cref="Create"/>.</summary>
        private VisualTreeAsset? _chipLayout;

        /// <summary>The row the chips go into; null until <c>Start</c> found it.</summary>
        private VisualElement? _chipList;

        /// <summary>The chips on the screen, in the model's order.</summary>
        private readonly List<ChipElements> _chips = new List<ChipElements>();

        /// <summary>The workers label.</summary>
        private Label? _workers;

        /// <summary>The builders label.</summary>
        private Label? _builders;

        /// <summary>The notice that couriers rest and the box around it.</summary>
        private Label? _resting;

        /// <summary>The box around the resting notice.</summary>
        private VisualElement? _restingBox;

        /// <summary>The running research's gold progress bar.</summary>
        private VisualElement? _researchProgress;

        /// <summary>The research name label.</summary>
        private Label? _researchName;

        /// <summary>The time-left label.</summary>
        private Label? _researchTime;

        /// <summary>The town's name label (M1-06); null when the layout lacks it.</summary>
        private Label? _town;

        /// <summary>The passive "next" upcoming event strip label (M1-11 part C); null when the layout lacks it.</summary>
        private Label? _nextEvent;

        /// <summary>The model the screen shows (<c>09</c> HUD); null before <see cref="Create"/>.</summary>
        public HudModel? Model => _model;

        /// <summary>Whether item chip stock counters animate smoothly toward new values (M1-08 part B). Defaults to false for deterministic tests.</summary>
        public bool AnimateCounters { get; set; }

        /// <summary>Finds the center of the chip displaying <paramref name="item"/> in panel coordinates.</summary>
        /// <param name="item">Item id to locate.</param>
        /// <param name="panelPoint">Center of the chip if found.</param>
        public bool TryGetChipCenter(ItemId item, out Vector2 panelPoint)
        {
            for (int index = 0; index < _chips.Count; index++)
            {
                if (_chips[index].Item.Equals(item))
                {
                    panelPoint = _chips[index].Root.worldBound.center;
                    return true;
                }
            }

            panelPoint = Vector2.zero;
            return false;
        }

        /// <summary>The root of the HUD's element tree; null when the layout was not loaded.</summary>
        public VisualElement? Root => _document == null ? null : _document.rootVisualElement;

        /// <summary>Raised when the research region of the HUD is pressed.</summary>
        public event Action? ResearchRequested;

        /// <summary>Whether this pointer hits the research button.</summary>
        public bool IsOverUi(Vector2 screenPosition) => UiRoot.IsOver(Root, screenPosition);

        /// <summary>Updates the button's description after a locale switch.</summary>
        public void RefreshLanguage()
        {
            if (Root?.Q<Button>("hud-open-research") is Button research)
            {
                research.tooltip = Loc.Get("research.title");
            }
        }

        /// <summary>Opens the research screen through its normal menu flow.</summary>
        public void PressResearch() => ResearchRequested?.Invoke();

        /// <summary>
        /// Makes the HUD: a child object of <paramref name="parent"/> with a <see cref="UIDocument"/> of the shared panel settings. The elements
        /// are found in <c>Start</c>, before the first frame, when the document's tree exists. Returns null, after logging one error that names
        /// the assets, when one is missing.
        /// </summary>
        /// <param name="parent">The object the HUD's object goes under.</param>
        /// <param name="model">The state the HUD shows.</param>
        public static HudView? Create(Transform parent, HudModel model)
        {
            var panelSettings = Resources.Load<PanelSettings>(PanelSettingsPath);
            var layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            var chipLayout = Resources.Load<VisualTreeAsset>(ChipLayoutPath);
            if (panelSettings == null || layout == null || chipLayout == null)
            {
                ClientLog.Error(
                    "HudView: cannot show the HUD, an asset is missing under Assets/_Project/Resources: " +
                    $"{PanelSettingsPath} {(panelSettings == null ? "missing" : "found")}, " +
                    $"{LayoutPath} {(layout == null ? "missing" : "found")}, " +
                    $"{ChipLayoutPath} {(chipLayout == null ? "missing" : "found")}.");
                return null;
            }

            // A UIDocument builds its tree when it is enabled, so it gets its settings while the object is still inactive.
            var hudObject = new GameObject("HUD");
            hudObject.transform.SetParent(parent, false);
            hudObject.SetActive(false);
            var view = hudObject.AddComponent<HudView>();
            view._document = hudObject.AddComponent<UIDocument>();
            view._document.panelSettings = panelSettings;
            view._document.visualTreeAsset = layout;
            view._document.sortingOrder = SortingOrder;
            view._chipLayout = chipLayout;
            view._model = model;
            hudObject.SetActive(true);
            return view;
        }

        /// <summary>Unity calls it before the first frame: the document's tree exists now, so the elements are found and the model is shown.</summary>
        private void Start()
        {
            VisualElement? root = Root;
            _chipList = root?.Q<VisualElement>(ChipListName);
            _workers = root?.Q<Label>(WorkersName);
            _builders = root?.Q<Label>(BuildersName);
            _resting = root?.Q<Label>(RestingName);
            _restingBox = root?.Q<VisualElement>(RestingBoxName);
            VisualElement? restingIcon = root?.Q<VisualElement>(RestingIconName);
            _researchProgress = root?.Q<VisualElement>(ResearchProgressName);
            VisualElement? workersIcon = root?.Q<VisualElement>(WorkersIconName);
            VisualElement? buildersIcon = root?.Q<VisualElement>(BuildersIconName);
            VisualElement? researchIcon = root?.Q<VisualElement>(ResearchIconName);
            _researchName = root?.Q<Label>(ResearchNameName);
            _researchTime = root?.Q<Label>(ResearchTimeName);
            _town = root?.Q<Label>(TownName);
            _nextEvent = root?.Q<Label>(NextEventName);
            if (_model == null || root == null || _chipList == null || _workers == null || _builders == null || _researchProgress == null
                || _researchName == null || _researchTime == null
                || workersIcon == null || buildersIcon == null || researchIcon == null || _resting == null || _restingBox == null || restingIcon == null)
            {
                ClientLog.Error("HudView: the layout lacks one of its named elements (see the names in HudView).");
                return;
            }

            UxmlLocalizer.Apply(root);
            root.Q<Button>("hud-open-research").clicked += PressResearch;
            RefreshLanguage();
            ShowFixedIcon(workersIcon, UiIcons.Workers);
            ShowFixedIcon(buildersIcon, UiIcons.Builders);
            ShowFixedIcon(researchIcon, UiIcons.Research);
            ShowFixedIcon(restingIcon, UiIcons.Couriers);
            VisualElement layer = root.Q(RootName);
            VisualElement panel = layer.Q("hud-panel");
            VisualElement surface = layer.Q("hud-surface");
            UiRoot.BindAndPadBySafeArea(layer, BasePadding);
            // The leather extends behind the cutout. Only the two rows observe the safe area.
            surface.style.height = panel.layout.yMax;
            panel.RegisterCallback<GeometryChangedEvent>(evt => surface.style.height = evt.newRect.yMax);
            _model.Changed += Refresh;
            Refresh();
        }

        /// <summary>Puts one of the fixed pictures on its element; an element whose picture is missing is hidden, so it leaves no empty square.</summary>
        private static void ShowFixedIcon(VisualElement element, Texture2D? icon)
        {
            UiIcons.Show(element, icon);
            UiKit.SetShown(element, icon != null);
        }

        /// <summary>Unity calls it when the object is destroyed: the model no longer reports to a screen that is gone.</summary>
        private void OnDestroy()
        {
            if (_model != null)
            {
                _model.Changed -= Refresh;
            }
        }

        /// <summary>Writes the model into the elements: the chips, the counters, the research and its bar, the era and the connection.</summary>
        private void Refresh()
        {
            if (_model == null || _chipList == null || _workers == null || _builders == null || _researchProgress == null || _researchName == null
                || _researchTime == null)
            {
                return;
            }

            ShowChips(_model.Chips);
            _workers.text = _model.WorkersText;
            _builders.text = _model.BuildersText;
            if (_resting != null && _restingBox != null)
            {
                _resting.text = _model.RestingText;
                UiKit.SetShown(_restingBox, _model.RestingText.Length > 0);
            }

            _researchName.text = _model.Research.Name;
            _researchTime.text = _model.Research.TimeLeftText;
            bool running = _model.Research.TimeLeftText.Length > 0;
            UiKit.SetShown(_researchTime, running);
            UiKit.SetShown(_researchProgress, running);
            UiKit.SetProgress(_researchProgress, _model.Research.Permille, IntegerMath.PermilleScale);
            if (_town != null)
            {
                _town.text = _model.TownName;
                UiKit.SetShown(_town, _model.TownName.Length > 0);
            }

            if (_nextEvent != null)
            {
                _nextEvent.text = _model.NextEventText;
                UiKit.SetShown(_nextEvent, _model.NextEventText.Length > 0);
            }
        }

        /// <summary>Makes the chips match <paramref name="models"/>: new elements only when the count differs, otherwise the texts are rewritten in place.</summary>
        private void ShowChips(IReadOnlyList<ItemChipModel> models)
        {
            if (_chips.Count != models.Count)
            {
                _chipList!.Clear();
                _chips.Clear();
                for (int index = 0; index < models.Count; index++)
                {
                    ChipElements chip = ChipElements.From(_chipLayout!.Instantiate());
                    _chipList.Add(chip.Root);
                    BookSurface.Apply(chip.Root);
                    _chips.Add(chip);
                }
            }

            for (int index = 0; index < models.Count; index++)
            {
                _chips[index].Show(models[index], AnimateCounters);
            }
        }

        /// <summary>Advances any animating chip stock counters; no-op when all counters are settled.</summary>
        private void Update()
        {
            if (!AnimateCounters)
            {
                return;
            }

            float delta = Time.unscaledDeltaTime;
            for (int index = 0; index < _chips.Count; index++)
            {
                _chips[index].Tick(delta);
            }
        }

        /// <summary>The elements of one chip on the screen, found once when the chip is made.</summary>
        private sealed class ChipElements
        {
            /// <summary>Creates the holder; use <see cref="From"/>.</summary>
            private ChipElements(VisualElement root, Label icon, Label stock, Label cap, Label rate)
            {
                Root = root;
                Icon = icon;
                Stock = stock;
                Cap = cap;
                Rate = rate;
                // Rotation changes the available width independently of the displayed values.
                Stock.parent.parent.RegisterCallback<GeometryChangedEvent>(_ => FitNumbers());
            }

            /// <summary>Five-digit amounts always have a row of their own, even while the counter animates.</summary>
            private const int StackedDigits = 5;

            /// <summary>Room for the inline gap and rounding at fractional panel scales.</summary>
            private const float NumberGap = 5f;

            /// <summary>Use one line for small amounts unless the localised rate would collide with them.</summary>
            private void FitNumbers()
            {
                float available = Stock.parent.parent.contentRect.width;
                if (!(available > 0f))
                {
                    return;
                }

                float stockWidth = FitNumber(Stock, available);
                float rateWidth = FitNumber(Rate, available);
                bool stack = Stock.text.Length >= StackedDigits || stockWidth + rateWidth + NumberGap > available;
                Root.EnableInClassList("hud-chip--stacked", stack);
            }

            /// <summary>Measure the full line because a constrained layout can retain its previous width after a tick.</summary>
            private static float FitNumber(Label label, float available)
            {
                Vector2 natural = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                float width = Mathf.Ceil(natural.x);
                float factor = ScaleToFit.Factor(width, available);
                label.style.width = width;
                label.style.scale = new Scale(new Vector2(factor, factor));
                return width;
            }

            /// <summary>The chip's root element.</summary>
            public VisualElement Root { get; }

            /// <summary>The item's picture; its first letter when the item has no picture.</summary>
            private Label Icon { get; }

            /// <summary>The stock label.</summary>
            private Label Stock { get; }

            /// <summary>The cap label, hidden when the item has none.</summary>
            private Label Cap { get; }

            /// <summary>The rate label.</summary>
            private Label Rate { get; }

            /// <summary>Finds the named elements under a freshly cloned chip.</summary>
            public static ChipElements From(VisualElement clone)
            {
                VisualElement root = clone.Q<VisualElement>(ChipName);
                return new ChipElements(
                    root,
                    clone.Q<Label>(ChipIconName),
                    clone.Q<Label>(ChipStockName),
                    clone.Q<Label>(ChipCapName),
                    clone.Q<Label>(ChipRateName));
            }

            /// <summary>Smooth integer ticker for this chip's displayed stock value (M1-08 part B).</summary>
            private readonly CounterTicker _ticker = new CounterTicker(MomentConfig.Default.CounterTickDurationSeconds);

            /// <summary>Whether this chip has received its initial value.</summary>
            private bool _initialized;

            /// <summary>Item currently displayed by this chip.</summary>
            public ItemId Item { get; private set; }

            /// <summary>Writes a chip model into the elements.</summary>
            public void Show(ItemChipModel chip, bool animateCounters)
            {
                Item = chip.Item;
                Texture2D? picture = UiIcons.ForItem(chip.Item);
                UiIcons.Show(Icon, picture);
                Icon.EnableInClassList(ChipIconPictureClass, picture != null);
                Icon.text = picture != null || chip.Name.Length == 0 ? string.Empty : chip.Name.Substring(0, 1);
                if (!animateCounters || !_initialized)
                {
                    _initialized = true;
                    _ticker.SetImmediate(chip.Stock);
                    Stock.text = chip.StockText;
                }
                else
                {
                    _ticker.SetTarget(chip.Stock);
                    if (!_ticker.IsAnimating)
                    {
                        Stock.text = chip.StockText;
                    }
                }
                Cap.text = chip.CapText.Length == 0 ? string.Empty : "/ " + chip.CapText;
                UiKit.SetShown(Cap, chip.CapText.Length > 0);
                Rate.text = chip.RateText;
                Rate.EnableInClassList(RateRisingClass, chip.Trend == RateTrend.Rising);
                Rate.EnableInClassList(RateFallingClass, chip.Trend == RateTrend.Falling);
                Root.EnableInClassList(ChipFullClass, chip.IsFull);
                FitNumbers();
            }

            /// <summary>Advances the stock counter animation when active.</summary>
            public void Tick(float deltaSeconds)
            {
                if (!_ticker.IsAnimating)
                {
                    return;
                }

                _ticker.Tick(deltaSeconds);
                Stock.text = _ticker.Current.ToString(CultureInfo.InvariantCulture);
                FitNumbers();
            }
        }
    }
}
