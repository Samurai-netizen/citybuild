#nullable enable

using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Renders celebration moment banners from <see cref="MomentQueue"/> and hosts pooled fly-to-HUD tokens (M1-08 part B).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MomentBannerView : MonoBehaviour
    {
        /// <summary>UI layout path under <c>Assets/_Project/Resources</c>.</summary>
        private const string LayoutPath = "UI/MomentBanner";

        /// <summary>Shared panel settings path.</summary>
        private const string PanelSettingsPath = "UI/PanelSettings";

        /// <summary>Drawn above sheets (50) and toasts (3), below fatal error screens.</summary>
        private const float SortingOrder = 60f;

        /// <summary>Base root padding before safe-area insets.</summary>
        private const float BasePadding = 8f;

        /// <summary>Fade-in duration at the start of a banner, in seconds.</summary>
        private const float FadeInSeconds = 0.2f;

        /// <summary>Fade-out duration at the end of a banner, in seconds.</summary>
        private const float FadeOutSeconds = 0.25f;

        /// <summary>Root layer element name in <c>MomentBanner.uxml</c>.</summary>
        public const string RootName = "moment-root";

        /// <summary>Temporary input-blocking scrim element name.</summary>
        public const string ScrimName = "moment-scrim";

        /// <summary>Parchment celebration card element name.</summary>
        public const string CardName = "moment-card";

        /// <summary>Wax seal element name shown for grand moments.</summary>
        public const string SealName = "moment-seal";

        /// <summary>Ribbon title label name.</summary>
        public const string TitleName = "moment-title";

        /// <summary>Subtitle label name.</summary>
        public const string SubtitleName = "moment-subtitle";

        /// <summary>Non-interactive layer holding flying reward tokens.</summary>
        public const string FlyLayerName = "moment-fly-layer";

        /// <summary>Backing moment queue.</summary>
        private MomentQueue? _queue;

        /// <summary>UI document hosting the layout.</summary>
        private UIDocument? _document;

        /// <summary>Temporary input-blocking scrim.</summary>
        private VisualElement? _scrim;

        /// <summary>Banner card element.</summary>
        private VisualElement? _card;

        /// <summary>Grand-moment wax seal element.</summary>
        private VisualElement? _seal;

        /// <summary>Title ribbon label.</summary>
        private Label? _title;

        /// <summary>Subtitle body label.</summary>
        private Label? _subtitle;

        /// <summary>Pooled fly-to-HUD token animator.</summary>
        private FlyToHudView? _flyTokens;

        /// <summary>Root visual element of this view.</summary>
        public VisualElement? Root => _document == null ? null : _document.rootVisualElement;

        /// <summary>Creates the banner view under <paramref name="parent"/> bound to <paramref name="queue"/>.</summary>
        /// <param name="parent">Parent transform.</param>
        /// <param name="queue">Queue providing active moments and input-block state.</param>
        public static MomentBannerView? Create(Transform parent, MomentQueue queue)
        {
            var panelSettings = Resources.Load<PanelSettings>(PanelSettingsPath);
            var layout = Resources.Load<VisualTreeAsset>(LayoutPath);
            if (panelSettings == null || layout == null)
            {
                ClientLog.Error("MomentBannerView: missing UI/PanelSettings or UI/MomentBanner asset.");
                return null;
            }

            var host = new GameObject("MomentBanner");
            host.transform.SetParent(parent, false);
            host.SetActive(false);
            var view = host.AddComponent<MomentBannerView>();
            view._queue = queue;
            view._document = host.AddComponent<UIDocument>();
            view._document.panelSettings = panelSettings;
            view._document.visualTreeAsset = layout;
            view._document.sortingOrder = SortingOrder;
            host.SetActive(true);
            view.Bind();
            return view;
        }

        /// <summary>Returns whether this banner is currently blocking pointer input to the world.</summary>
        /// <param name="screenPosition">Pointer position (unused; blocking covers the whole screen while active).</param>
        public bool IsOverUi(Vector2 screenPosition)
        {
            _ = screenPosition;
            return _queue != null && _queue.IsBlockingInput;
        }

        /// <summary>Spawns a pooled fly-to-HUD reward token.</summary>
        /// <param name="item">Item id for the token icon.</param>
        /// <param name="amount">Reward quantity.</param>
        /// <param name="endPanelPos">Target HUD chip center in panel coordinates.</param>
        public void SpawnFlyToHud(ItemId item, long amount, Vector2 endPanelPos)
        {
            if (_flyTokens == null || Root == null)
            {
                return;
            }

            Vector2 start = new Vector2(Root.worldBound.width * 0.5f, Root.worldBound.height * 0.4f);
            _flyTokens.Spawn(item, amount, start, endPanelPos);
        }

        /// <summary>Looks up named elements and subscribes to queue changes.</summary>
        private void Bind()
        {
            VisualElement? root = Root;
            if (root == null || _queue == null)
            {
                return;
            }

            VisualElement? layer = root.Q<VisualElement>(RootName);
            _scrim = root.Q<VisualElement>(ScrimName);
            _card = root.Q<VisualElement>(CardName);
            _seal = root.Q<VisualElement>(SealName);
            _title = root.Q<Label>(TitleName);
            _subtitle = root.Q<Label>(SubtitleName);
            VisualElement? flyLayer = root.Q<VisualElement>(FlyLayerName);

            if (layer == null || _scrim == null || _card == null || _seal == null || _title == null || _subtitle == null || flyLayer == null)
            {
                ClientLog.Error("MomentBannerView: MomentBanner.uxml is missing one or more required named elements.");
                return;
            }

            layer.RegisterCallback<GeometryChangedEvent>(_ => UiRoot.PadBySafeArea(layer, BasePadding));
            _card.RegisterCallback<ClickEvent>(_ => _queue?.DismissActive());
            _flyTokens = new FlyToHudView(flyLayer, _queue.Config.MaxFlyTokens);
            _queue.Changed += Refresh;
            Refresh();
        }

        /// <summary>Applies the active moment and input-block scrim state to the UI tree.</summary>
        private void Refresh()
        {
            if (_queue == null || _scrim == null || _card == null || _seal == null || _title == null || _subtitle == null)
            {
                return;
            }

            MomentItem? active = _queue.Active;
            UiKit.SetShown(_scrim, _queue.IsBlockingInput);
            UiKit.SetShown(_card, active != null);
            if (active == null)
            {
                return;
            }

            _title.text = active.Title;
            _subtitle.text = active.Subtitle;
            UiKit.SetShown(_subtitle, active.Subtitle.Length > 0);
            UiKit.SetShown(_seal, active.IsGrand);
        }

        /// <summary>Updates banner fade/slide motion and active fly-to-HUD reward tokens.</summary>
        private void Update()
        {
            _flyTokens?.Tick(Time.unscaledDeltaTime);
            if (_queue == null || _card == null || _queue.Active == null)
            {
                return;
            }

            float elapsed = (float)_queue.ActiveElapsedSeconds;
            float duration = (float)_queue.Active.DurationSeconds;
            float alpha = 1f;
            if (elapsed < FadeInSeconds)
            {
                alpha = Mathf.Clamp01(elapsed / FadeInSeconds);
            }
            else if (duration - elapsed < FadeOutSeconds)
            {
                alpha = Mathf.Clamp01((duration - elapsed) / FadeOutSeconds);
            }

            _card.style.opacity = alpha;
            float offset = (1f - alpha) * -10f;
            _card.style.translate = new Translate(0f, offset, 0f);
        }

        /// <summary>Unsubscribes from the queue when destroyed.</summary>
        private void OnDestroy()
        {
            if (_queue != null)
            {
                _queue.Changed -= Refresh;
            }
        }
    }
}
