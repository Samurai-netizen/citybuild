#nullable enable

using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Characters;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Tutorial
{
    /// <summary>Hosts a reusable character popup and a pass-through highlight over live tutorial targets.</summary>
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

        /// <summary>Safe-area container for the guide.</summary>
        private VisualElement? _layer;

        /// <summary>The reusable dialogue presenter.</summary>
        private CharacterPopupView? _popup;

        /// <summary>Actual popup slot, used to keep the highlighted target clear of the dialogue.</summary>
        private VisualElement? _slot;

        /// <summary>The outside, noninteractive target marker.</summary>
        private VisualElement? _pointerWrap;

        /// <summary>The optional desktop glove image.</summary>
        private VisualElement? _pointer;

        /// <summary>Arrow used when the glove art is unavailable.</summary>
        private Label? _pointerFallback;

        /// <summary>The cue that was last painted.</summary>
        private (string Goal, string Hint, AdvisorId Speaker, string Pose, string Line, string? Argument)? _shown;

        /// <summary>The action acknowledged by the player during this visit.</summary>
        private (string Goal, string Hint, AdvisorId Speaker, string? Argument)? _dismissed;

        /// <summary>Desktop glove artwork, loaded once.</summary>
        private Texture2D? _glove;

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

        /// <summary>Applies a new snapshot-derived model; the caller separately supplies the live action.</summary>
        public void Show(TutorialGuideModel model)
        {
            _model = model;
            if (!_model.IsActive)
            {
                _shown = null;
                _dismissed = null;
                Hide();
            }
        }

        /// <summary>Displays an action and tracks an optional control or bottom-left screen point.</summary>
        public void Present(string hintKey, VisualElement? control = null, Vector2? mapPoint = null,
            AdvisorId? speaker = null, string? pose = null, bool compact = false, string? line = null, string? hintArgument = null)
        {
            if (_layer == null || _popup == null || _pointerWrap == null)
            {
                return;
            }

            AdvisorId advisor = speaker ?? _model.Advisor;
            var action = (_model.GoalId, hintKey, advisor, hintArgument);
            if (!_model.ShowsBanner || _dismissed == action)
            {
                Hide();
                return;
            }

            _dismissed = null;
            string expression = pose ?? (_model.Mood == AdvisorMood.Glad ? "glad" : "directing");
            var presentation = (_model.GoalId, hintKey, advisor, expression, line ?? _model.Line, hintArgument);
            if (_shown != presentation)
            {
                _shown = presentation;
                string hint = hintKey.Length == 0 ? string.Empty : hintArgument == null ? Loc.Get(hintKey) : Loc.Format(hintKey, hintArgument);
                _popup.Show(TutorialGuideModel.CharacterId(advisor), expression, presentation.Item5, hint);
            }

            _layer.EnableInClassList("tutorial-compact", compact);
            Rect? bounds = ControlBounds(control);
            if (bounds == null && mapPoint.HasValue && _layer.panel != null)
            {
                Vector2 center = RuntimePanelUtils.ScreenToPanel(_layer.panel, ScreenPoint.ToTopLeft(mapPoint.Value, Screen.height));
                if (_layer.worldBound.Contains(center))
                {
                    bounds = new Rect(center - new Vector2(17f, 17f), new Vector2(34f, 34f));
                }
            }

            TrackTarget(bounds, compact, allowGlove: !compact || control == null);
        }

        /// <summary>Hides the guide behind a modal or until the next action.</summary>
        public void Hide()
        {
            _shown = null;
            _popup?.Hide();
            if (_pointerWrap != null)
            {
                UiKit.SetShown(_pointerWrap, false);
            }
        }

        /// <summary>Returns the visible bounds of a tappable target, excluding hidden or clipped controls.</summary>
        public static Rect? ControlBounds(VisualElement? control)
        {
            if (control?.panel == null || !control.enabledInHierarchy || !control.visible)
            {
                return null;
            }

            Rect rect = control.worldBound;
            for (VisualElement? element = control; element != null; element = element.parent)
            {
                if (element.resolvedStyle.display == DisplayStyle.None)
                {
                    return null;
                }

                if (element is ScrollView scroll)
                {
                    Rect clip = scroll.contentViewport.worldBound;
                    rect = Rect.MinMaxRect(Mathf.Max(rect.xMin, clip.xMin), Mathf.Max(rect.yMin, clip.yMin),
                        Mathf.Min(rect.xMax, clip.xMax), Mathf.Min(rect.yMax, clip.yMax));
                }
            }

            return rect.width >= 6f && rect.height >= 6f && control.panel.visualTree.worldBound.Overlaps(rect) ? rect : null;
        }

        /// <summary>Places the highlight without intercepting interaction and keeps dialogue clear of the active sheet column and low targets.</summary>
        private void TrackTarget(Rect? bounds, bool compact, bool allowGlove)
        {
            if (_layer == null || _pointerWrap == null)
            {
                return;
            }

            bool onRight = compact && bounds.HasValue && bounds.Value.center.x < _layer.worldBound.center.x;
            _layer.EnableInClassList("tutorial-popup-right", onRight);
            float slotHeight = _slot?.resolvedStyle.height ?? 0f;
            float bottomStart = _layer.worldBound.yMax - Mathf.Max(slotHeight, 140f) - 12f;
            _layer.EnableInClassList("tutorial-popup-top", bounds.HasValue && bounds.Value.yMax >= bottomStart);
            UiKit.SetShown(_pointerWrap, bounds.HasValue);
            if (!bounds.HasValue)
            {
                return;
            }

            Rect rect = bounds.Value;
            Vector2 origin = _layer.WorldToLocal(rect.min);
            _pointerWrap.style.left = origin.x - 3f;
            _pointerWrap.style.top = origin.y - 3f;
            _pointerWrap.style.width = rect.width + 6f;
            _pointerWrap.style.height = rect.height + 6f;
            bool glove = allowGlove && ShouldShowPointer(_model, Application.isMobilePlatform) && origin.y > 44f;
            if (_pointer != null)
            {
                UiKit.SetShown(_pointer, glove && _glove != null);
            }

            if (_pointerFallback != null)
            {
                UiKit.SetShown(_pointerFallback, glove && _glove == null);
            }
        }

        /// <summary>Binds the popup and the pass-through highlight after the document is attached.</summary>
        private void Start()
        {
            VisualElement? root = _document?.rootVisualElement;
            _layer = root?.Q<VisualElement>(RootName);
            VisualElement? banner = root?.Q<VisualElement>(BannerName);
            if (_layer == null || banner == null)
            {
                ClientLog.Error("TutorialOverlay: missing guide layer or character popup.");
                return;
            }

            _slot = root!.Q<VisualElement>(className: "tutorial-popup-slot");
            _pointerWrap = root.Q<VisualElement>(PointerWrapName);
            _pointer = root.Q<VisualElement>(PointerName);
            _pointerFallback = root.Q<Label>(PointerFallbackName);
            _glove = Resources.Load<Texture2D>(TutorialGuideModel.PointerResourcePath);
            if (_pointer != null && _glove != null)
            {
                _pointer.style.backgroundImage = new StyleBackground(_glove);
            }

            _popup = new CharacterPopupView(banner);
            _popup.Dismissed += () =>
            {
                if (_shown.HasValue)
                {
                    _dismissed = (_shown.Value.Goal, _shown.Value.Hint, _shown.Value.Speaker, _shown.Value.Argument);
                }

                Hide();
            };
            UiRoot.BindAndPadBySafeArea(_layer, 8f);
        }
    }
}
