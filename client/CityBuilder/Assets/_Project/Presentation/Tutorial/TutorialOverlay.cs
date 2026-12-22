#nullable enable

using System;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Tutorial
{
    /// <summary>
    /// Thin UI Toolkit component for the Chapter 1 advisor guide banner and spotlight pointer (M1-10 part B).
    /// Renders <see cref="TutorialGuideModel"/> with portraits from <c>Resources/UI/Portraits/</c> (falling back to initials on a square)
    /// and the pointer icon from <c>Resources/UI/Icons/tutorial_pointer</c> (falling back to an arrow label). Never blocks unrelated taps.
    /// </summary>
    public sealed class TutorialOverlay : MonoBehaviour
    {
        /// <summary>Whether the current guide step needs a pointer on this platform.</summary>
        public static bool ShouldShowPointer(TutorialGuideModel model, bool mobile) =>
            !mobile && model.ShowsBanner && model.Spotlight != TutorialSpotlightTarget.None;

        /// <summary>UXML resource path under <c>Resources/</c>.</summary>
        public const string LayoutPath = "UI/TutorialOverlay";

        /// <summary>Shared panel settings resource path.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>Sort order above HUD and sheets, below modal dialogs.</summary>
        public const float SortOrder = 35f;

        /// <summary>Root element name.</summary>
        public const string RootName = "tutorial-root";

        /// <summary>Advisor banner container name.</summary>
        public const string BannerName = "tutorial-banner";

        /// <summary>Portrait image element name.</summary>
        public const string PortraitName = "tutorial-portrait";

        /// <summary>Portrait placeholder initials label name.</summary>
        public const string InitialsName = "tutorial-initials";

        /// <summary>Advisor name label name.</summary>
        public const string AdvisorNameElement = "tutorial-advisor-name";

        /// <summary>Advisor guidance line label name.</summary>
        public const string LineName = "tutorial-line";

        /// <summary>Short action hint label name.</summary>
        public const string HintName = "tutorial-hint";

        /// <summary>Dismiss button name.</summary>
        public const string DismissName = "tutorial-dismiss";

        /// <summary>Pointer wrapper element name.</summary>
        public const string PointerWrapName = "tutorial-pointer-wrap";

        /// <summary>Pointer image element name.</summary>
        public const string PointerName = "tutorial-pointer";

        /// <summary>Pointer fallback arrow label name.</summary>
        public const string PointerFallbackName = "tutorial-pointer-fallback";

        /// <summary>UIDocument owning this overlay's tree.</summary>
        private UIDocument? _document;

        /// <summary>Last rendered model.</summary>
        private TutorialGuideModel _model = TutorialGuideModel.Inactive;

        /// <summary>Banner container.</summary>
        private VisualElement? _banner;

        /// <summary>Portrait image element.</summary>
        private VisualElement? _portrait;

        /// <summary>Portrait placeholder initials label.</summary>
        private Label? _initials;

        /// <summary>Advisor name label.</summary>
        private Label? _advisorName;

        /// <summary>Guidance sentence label.</summary>
        private Label? _line;

        /// <summary>Short action hint label.</summary>
        private Label? _hint;

        /// <summary>Dismiss button.</summary>
        private Button? _dismiss;

        /// <summary>Pointer wrapper.</summary>
        private VisualElement? _pointerWrap;

        /// <summary>Pointer image element.</summary>
        private VisualElement? _pointer;

        /// <summary>Pointer fallback arrow label.</summary>
        private Label? _pointerFallback;

        /// <summary>Raised when the player dismisses the current step's advisor line.</summary>
        public event Action<TutorialStepId>? Dismissed;

        /// <summary>The current guide model.</summary>
        public TutorialGuideModel Model => _model;

        /// <summary>Creates the overlay under <paramref name="parent"/>, or returns null if assets are missing.</summary>
        /// <param name="parent">Parent transform in the scene.</param>
        /// <returns>The created component, or null on missing layout assets.</returns>
        public static TutorialOverlay? Create(Transform parent)
        {
            PanelSettings? settings = Resources.Load<PanelSettings>(PanelSettingsPath);
            VisualTreeAsset? layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            if (settings == null || layout == null)
            {
                ClientLog.Error("TutorialOverlay: missing UI/PanelSettings or " + LayoutPath);
                return null;
            }

            var host = new GameObject("TutorialOverlay");
            host.SetActive(false);
            host.transform.SetParent(parent, false);
            UIDocument document = host.AddComponent<UIDocument>();
            document.panelSettings = settings;
            document.visualTreeAsset = layout;
            document.sortingOrder = SortOrder;
            TutorialOverlay overlay = host.AddComponent<TutorialOverlay>();
            overlay._document = document;
            host.SetActive(true);
            return overlay;
        }

        /// <summary>Returns whether a screen-space pointer lies over an interactive part of this overlay.</summary>
        public bool IsOverUi(Vector2 screenPosition) => UiRoot.IsOver(_document?.rootVisualElement, screenPosition);

        /// <summary>Applies a new snapshot-derived <see cref="TutorialGuideModel"/>.</summary>
        public void Show(TutorialGuideModel model)
        {
            _model = model ?? TutorialGuideModel.Inactive;
            Refresh();
        }

        /// <summary>Simulates tapping the dismiss button (for tests and keyboard shortcuts).</summary>
        public void PressDismiss()
        {
            if (_model.IsActive)
            {
                Dismissed?.Invoke(_model.Step);
            }
        }

        /// <summary>Wires the UI elements once the document tree is ready.</summary>
        private void Start()
        {
            if (_document == null || _document.rootVisualElement == null)
            {
                return;
            }

            VisualElement root = _document.rootVisualElement;
            VisualElement? layer = root.Q<VisualElement>(RootName);
            if (layer != null)
            {
                UiRoot.BindAndPadBySafeArea(layer, 8f);
            }

            UxmlLocalizer.Apply(root);

            _banner = root.Q<VisualElement>(BannerName);
            _portrait = root.Q<VisualElement>(PortraitName);
            _initials = root.Q<Label>(InitialsName);
            _advisorName = root.Q<Label>(AdvisorNameElement);
            _line = root.Q<Label>(LineName);
            _hint = root.Q<Label>(HintName);
            _dismiss = root.Q<Button>(DismissName);
            _pointerWrap = root.Q<VisualElement>(PointerWrapName);
            _pointer = root.Q<VisualElement>(PointerName);
            _pointerFallback = root.Q<Label>(PointerFallbackName);

            if (_dismiss != null)
            {
                _dismiss.clicked += PressDismiss;
            }

            Refresh();
        }

        /// <summary>Writes the current model into the UI elements.</summary>
        private void Refresh()
        {
            if (_banner == null)
            {
                return;
            }

            UiKit.SetShown(_banner, _model.ShowsBanner);
            if (_model.ShowsBanner)
            {
                if (_advisorName != null)
                {
                    _advisorName.text = _model.AdvisorName;
                }

                if (_line != null)
                {
                    _line.text = _model.Line;
                }

                if (_hint != null)
                {
                    _hint.text = _model.ActionHint;
                    UiKit.SetShown(_hint, _model.ActionHint.Length > 0);
                }

                Texture2D? portraitTex = string.IsNullOrEmpty(_model.PortraitResourcePath)
                    ? null
                    : Resources.Load<Texture2D>(_model.PortraitResourcePath);
                if (_portrait != null)
                {
                    UiKit.SetShown(_portrait, portraitTex != null);
                    _portrait.style.backgroundImage = portraitTex != null ? new StyleBackground(portraitTex) : StyleKeyword.None;
                }

                if (_initials != null)
                {
                    _initials.text = _model.PlaceholderInitials;
                    UiKit.SetShown(_initials, portraitTex == null);
                }
            }

            bool showPointer = ShouldShowPointer(_model, Application.isMobilePlatform);
            if (_pointerWrap != null)
            {
                UiKit.SetShown(_pointerWrap, showPointer);
                if (showPointer)
                {
                    Texture2D? pointerTex = Resources.Load<Texture2D>(TutorialGuideModel.PointerResourcePath);
                    if (_pointer != null)
                    {
                        UiKit.SetShown(_pointer, pointerTex != null);
                        _pointer.style.backgroundImage = pointerTex != null ? new StyleBackground(pointerTex) : StyleKeyword.None;
                    }

                    if (_pointerFallback != null)
                    {
                        UiKit.SetShown(_pointerFallback, pointerTex == null);
                    }
                }
            }
        }
    }
}
