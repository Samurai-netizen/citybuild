#nullable enable

using System;
using CityBuilder.Client.Presentation.Ui;
using UnityEngine;

namespace CityBuilder.Client.Presentation.City
{
    /// <summary>
    /// The status of one building drawn above it (M0-50): a linear work strip, or instead the store gauge (separate amber segments, red at the
    /// limit, with the fullest good's icon inside; CR-0008 D25), a bubble that names why the building makes no progress (two bars when paused), and a row of
    /// worker pips, on an object under the <see cref="BuildingView"/> that stands at the model's <c>Anchor_Status</c> (or at a fixed height over
    /// a building drawn from primitives) and faces the camera. A thin component: <see cref="BuildingStatusModel"/> decides what to show,
    /// <see cref="StatusArt"/> owns the pictures, and this only places them. <see cref="Apply"/> draws only what differs from the last call and
    /// allocates nothing then; the parts are made the first time they are needed. It reads nothing from the server and decides nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildingStatusView : MonoBehaviour
    {
        /// <summary>The name of the object that holds the status.</summary>
        public const string RootName = "Status";

        /// <summary>How high above the strip's centre the bubble stands.</summary>
        public const float BubbleHeight = 0.62f;

        /// <summary>How far below the strip's centre the pips stand.</summary>
        public const float PipsHeight = -0.16f;

        /// <summary>The height, over the ground, of a building drawn from primitives at full height, where its status stands (a model has an anchor).</summary>
        public const float FallbackAnchorHeight = 1.35f;

        /// <summary>How wide the bubble is.</summary>
        private const float BubbleSize = 0.50f;

        /// <summary>How wide a pip is.</summary>
        private const float PipSize = 0.13f;

        /// <summary>How far apart the pips' centres are.</summary>
        private const float PipSpacing = 0.16f;

        /// <summary>The building this shows the status of.</summary>
        private BuildingView _owner = null!;

        /// <summary>The shared pictures.</summary>
        private StatusArt _art = null!;

        /// <summary>The camera the status faces, or null to leave it as it is.</summary>
        private Transform? _facing;

        /// <summary>The anchor the status was placed at, to place it again when a new body brings a new anchor.</summary>
        private Transform? _placedAt;

        /// <summary>Whether the status was placed at all.</summary>
        private bool _placed;

        /// <summary>The last status drawn.</summary>
        private BuildingStatus _shown;

        /// <summary>Whether anything was drawn yet.</summary>
        private bool _hasShown;

        /// <summary>The object that holds the strip's parts, or null before a strip is first needed.</summary>
        private GameObject? _ringGroup;

        /// <summary>The filled part of the strip.</summary>
        private MeshFilter? _fillFilter;

        /// <summary>Draws the filled part of the strip.</summary>
        private MeshRenderer? _fillRenderer;

        /// <summary>The object that holds the store gauge's parts, or null before a gauge is first needed.</summary>
        private GameObject? _gaugeGroup;

        /// <summary>The filled segments of the gauge.</summary>
        private MeshFilter? _gaugeFillFilter;

        /// <summary>Draws the filled segments of the gauge.</summary>
        private MeshRenderer? _gaugeFillRenderer;

        /// <summary>The fullest good's picture in the middle of the gauge.</summary>
        private SpriteRenderer? _gaugeIcon;

        /// <summary>The two bars inside the bubble of a paused building.</summary>
        private SpriteRenderer? _pauseLeft;

        /// <summary>The second of the two pause bars.</summary>
        private SpriteRenderer? _pauseRight;

        /// <summary>The object that holds the bubble's parts, or null before a bubble is first needed.</summary>
        private GameObject? _bubbleGroup;

        /// <summary>The coloured rim of the bubble.</summary>
        private SpriteRenderer? _rim;

        /// <summary>The picture in the bubble.</summary>
        private SpriteRenderer? _icon;

        /// <summary>The strike across the picture of a missing input.</summary>
        private SpriteRenderer? _strike;

        /// <summary>The pips made so far, up to <see cref="BuildingStatus.MaxPips"/>; the ones past <see cref="PipCount"/> are hidden.</summary>
        private readonly SpriteRenderer?[] _pips = new SpriteRenderer?[BuildingStatus.MaxPips];

        /// <summary>The last status that was drawn, or the empty one before the first call to <see cref="Apply"/>.</summary>
        public BuildingStatus Shown => _shown;

        /// <summary>The step the strip is filled to, 0 to <see cref="StatusArt.RingSteps"/>, or −1 when no strip is shown.</summary>
        public int RingStep { get; private set; } = -1;

        /// <summary>The number of filled store gauge segments, 0 to <see cref="StatusArt.GaugeSegments"/>, or −1 when no gauge is shown.</summary>
        public int GaugeStep { get; private set; } = -1;

        /// <summary>Whether the shown gauge is drawn in the colour of a store at its limit.</summary>
        public bool GaugeFull { get; private set; }

        /// <summary>The good's picture in the shown gauge, or null when there is none (no gauge, or no icon for the good).</summary>
        public Sprite? GaugeIcon => _gaugeGroup != null && _gaugeGroup.activeSelf && _gaugeIcon != null && _gaugeIcon.enabled ? _gaugeIcon.sprite : null;

        /// <summary>Whether the shown bubble has the two bars of a paused building.</summary>
        public bool BubblePaused => BubbleVisible && _pauseLeft != null && _pauseLeft.enabled;

        /// <summary>Whether a bubble is shown.</summary>
        public bool BubbleVisible => _bubbleGroup != null && _bubbleGroup.activeSelf;

        /// <summary>The rim colour of the shown bubble; clear when none is shown.</summary>
        public Color BubbleColor => BubbleVisible && _rim != null ? _rim.color : Color.clear;

        /// <summary>The picture in the shown bubble, or null when there is none (no bubble, or no icon for it).</summary>
        public Sprite? BubbleIcon => BubbleVisible && _icon != null && _icon.enabled ? _icon.sprite : null;

        /// <summary>Whether the shown bubble has the strike of a missing input across it.</summary>
        public bool BubbleStruck => BubbleVisible && _strike != null && _strike.enabled;

        /// <summary>How many pips are shown.</summary>
        public int PipCount { get; private set; }

        /// <summary>
        /// Makes the status object of a building, under its view, and stores it in <see cref="BuildingView.Status"/>. Nothing shows until
        /// <see cref="Apply"/> is called with something to show.
        /// </summary>
        /// <param name="owner">The view of the building.</param>
        /// <param name="art">The pictures every status shares.</param>
        /// <param name="facing">The camera the status turns to face, or null.</param>
        /// <returns>The new component.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="owner"/> or <paramref name="art"/> is null.</exception>
        internal static BuildingStatusView Create(BuildingView owner, StatusArt art, Transform? facing)
        {
            if (owner == null)
            {
                throw new ArgumentNullException(nameof(owner));
            }

            if (art == null)
            {
                throw new ArgumentNullException(nameof(art));
            }

            var root = new GameObject(RootName);
            root.transform.SetParent(owner.transform, false);
            var view = root.AddComponent<BuildingStatusView>();
            view._owner = owner;
            view._art = art;
            view._facing = facing;
            owner.Status = view;
            return view;
        }

        /// <summary>
        /// Draws <paramref name="status"/>: moves the object to the building's anchor (when the body changed) and turns it to the camera, then
        /// changes the strip, the bubble and the pips that differ from the last call. The same status again changes nothing and allocates nothing.
        /// </summary>
        /// <param name="status">What to show.</param>
        internal void Apply(BuildingStatus status)
        {
            Place();
            if (_hasShown && status == _shown)
            {
                return;
            }

            _hasShown = true;
            _shown = status;
            ShowRing(status);
            ShowBubble(status);
            ShowPips(status.Pips);
        }

        /// <summary>Puts the object at the building's status anchor (or the fixed height without one) and turns it to the camera.</summary>
        private void Place()
        {
            Transform? anchor = _owner.StatusAnchor;

            // Reference equality: a destroyed anchor still compares equal to null under Unity's operator, which would hide a switch from a model to primitives.
            if (!_placed || !ReferenceEquals(anchor, _placedAt))
            {
                _placed = true;
                _placedAt = anchor;
                float height = FallbackAnchorHeight * _owner.HeightPermille / BuildingLooks.FullHeightPermille;
                transform.localPosition = anchor != null ? _owner.transform.InverseTransformPoint(anchor.position) : new Vector3(0f, height, 0f);
            }

            if (_facing != null)
            {
                transform.rotation = _facing.rotation;
            }
        }

        /// <summary>Shows the strip of <paramref name="status"/>, or the store gauge instead, or hides both.</summary>
        private void ShowRing(BuildingStatus status)
        {
            ShowGauge(status);
            if (status.Ring == StatusRingKind.None || status.Ring == StatusRingKind.Storage)
            {
                if (_ringGroup != null)
                {
                    _ringGroup.SetActive(false);
                }

                RingStep = -1;
                return;
            }

            MakeRing();
            _ringGroup!.SetActive(true);
            int step = StatusArt.StepOf(status.ProgressPermille);
            _fillFilter!.sharedMesh = _art.RingMesh(step);
            _fillRenderer!.sharedMaterial = _art.FillMaterial(status.Ring);
            _fillRenderer.enabled = step > 0;
            RingStep = step;
        }

        /// <summary>Shows the store gauge of a <see cref="StatusRingKind.Storage"/> status: its filled segments, amber or red at the limit, and the good's icon; hides it for any other strip.</summary>
        private void ShowGauge(BuildingStatus status)
        {
            if (status.Ring != StatusRingKind.Storage)
            {
                if (_gaugeGroup != null)
                {
                    _gaugeGroup.SetActive(false);
                }

                GaugeStep = -1;
                GaugeFull = false;
                return;
            }

            MakeGauge();
            _gaugeGroup!.SetActive(true);
            int step = StatusArt.GaugeStepOf(status.ProgressPermille);
            GaugeFull = status.ProgressPermille >= 1000;
            _gaugeFillFilter!.sharedMesh = _art.GaugeMesh(step);
            _gaugeFillRenderer!.sharedMaterial = GaugeFull ? _art.GaugeFullMaterial : _art.FillMaterial(StatusRingKind.Storage);
            _gaugeFillRenderer.enabled = step > 0;
            Texture2D? icon = status.RingItem == default ? null : UiIcons.ForItem(status.RingItem);
            _gaugeIcon!.sprite = icon == null ? null : _art.IconSprite(icon);
            _gaugeIcon.enabled = icon != null;
            GaugeStep = step;
        }

        /// <summary>Shows the bubble of <paramref name="status"/> with its rim colour and picture, or hides it.</summary>
        private void ShowBubble(BuildingStatus status)
        {
            if (status.Bubble == StatusBubbleKind.None)
            {
                if (_bubbleGroup != null)
                {
                    _bubbleGroup.SetActive(false);
                }

                return;
            }

            MakeBubble();
            _bubbleGroup!.SetActive(true);
            _rim!.color = StatusArt.BubbleColor(status.Bubble);
            bool paused = status.Bubble == StatusBubbleKind.Paused;
            Texture2D? icon = paused ? null : status.Bubble == StatusBubbleKind.NoWorkers ? UiIcons.Workers : status.BubbleItem == default ? null : UiIcons.ForItem(status.BubbleItem);
            _icon!.sprite = icon == null ? null : _art.IconSprite(icon);
            _icon.enabled = icon != null;
            _strike!.enabled = status.Bubble == StatusBubbleKind.MissingInput;
            _pauseLeft!.enabled = paused;
            _pauseRight!.enabled = paused;
        }

        /// <summary>Shows <paramref name="count"/> pips in a centred row under the strip and hides the rest.</summary>
        private void ShowPips(int count)
        {
            for (int i = 0; i < _pips.Length; i++)
            {
                if (i >= count)
                {
                    if (_pips[i] != null)
                    {
                        _pips[i]!.enabled = false;
                    }

                    continue;
                }

                SpriteRenderer pip = _pips[i] ?? MakePip(i);
                pip.transform.localPosition = new Vector3((i - (count - 1) / 2f) * PipSpacing, PipsHeight, -0.004f);
                pip.enabled = true;
            }

            PipCount = count;
        }

        /// <summary>Makes the track and the fill of the strip, once.</summary>
        private void MakeRing()
        {
            if (_ringGroup != null)
            {
                return;
            }

            _ringGroup = new GameObject("Ring");
            _ringGroup.transform.SetParent(transform, false);
            AddTrackFrame(_ringGroup.transform);
            AddMesh(_ringGroup.transform, "Track", _art.RingMesh(StatusArt.RingSteps), _art.TrackMaterial, 0, 0f, out _);
            _fillRenderer = AddMesh(_ringGroup.transform, "Fill", _art.RingMesh(0), _art.TrackMaterial, 1, -0.002f, out _fillFilter);
        }

        /// <summary>Makes the rim, face, picture and strike of the bubble, once.</summary>
        private void MakeBubble()
        {
            if (_bubbleGroup != null)
            {
                return;
            }

            _bubbleGroup = new GameObject("Bubble");
            _bubbleGroup.transform.SetParent(transform, false);
            _bubbleGroup.transform.localPosition = new Vector3(0f, BubbleHeight, 0f);
            _rim = AddSprite(_bubbleGroup.transform, "Rim", _art.Square, Color.white, BubbleSize, 2, 0f);
            AddSprite(_bubbleGroup.transform, "Face", _art.Square, StatusArt.BubbleFaceColor, BubbleSize * 0.82f, 3, -0.002f);
            _icon = AddSprite(_bubbleGroup.transform, "Icon", null, Color.white, 1f, 4, -0.004f);
            _strike = AddSprite(_bubbleGroup.transform, "Strike", _art.Square, StatusArt.BubbleColor(StatusBubbleKind.MissingInput), 1f, 5, -0.006f);
            _strike.transform.localScale = new Vector3(BubbleSize * 0.85f, 0.045f, 1f);
            _strike.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            _pauseLeft = AddSprite(_bubbleGroup.transform, "Pause left", _art.Square, StatusArt.PauseBarColor, 1f, 4, -0.004f);
            _pauseLeft.transform.localScale = new Vector3(BubbleSize * 0.13f, BubbleSize * 0.42f, 1f);
            _pauseLeft.transform.localPosition = new Vector3(-BubbleSize * 0.12f, 0f, -0.004f);
            _pauseRight = AddSprite(_bubbleGroup.transform, "Pause right", _art.Square, StatusArt.PauseBarColor, 1f, 4, -0.004f);
            _pauseRight.transform.localScale = new Vector3(BubbleSize * 0.13f, BubbleSize * 0.42f, 1f);
            _pauseRight.transform.localPosition = new Vector3(BubbleSize * 0.12f, 0f, -0.004f);
        }

        /// <summary>Makes the track, the filled segments and the icon of the store gauge, once.</summary>
        private void MakeGauge()
        {
            if (_gaugeGroup != null)
            {
                return;
            }

            _gaugeGroup = new GameObject("Store gauge");
            _gaugeGroup.transform.SetParent(transform, false);
            AddTrackFrame(_gaugeGroup.transform);
            AddMesh(_gaugeGroup.transform, "Track", _art.GaugeMesh(StatusArt.GaugeSegments), _art.TrackMaterial, 0, 0f, out _);
            _gaugeFillRenderer = AddMesh(_gaugeGroup.transform, "Fill", _art.GaugeMesh(0), _art.FillMaterial(StatusRingKind.Storage), 1, -0.002f, out _gaugeFillFilter);
            _gaugeIcon = AddSprite(_gaugeGroup.transform, "Icon", null, Color.white, 0.58f, 2, -0.004f);
            _gaugeIcon.transform.localPosition = new Vector3(-0.49f, 0f, -0.004f);
        }

        /// <summary>Adds the gold frame behind the track of a work or storage strip.</summary>
        private void AddTrackFrame(Transform parent)
        {
            MeshRenderer frame = AddMesh(parent, "Frame", _art.RingMesh(StatusArt.RingSteps), _art.FrameMaterial, -1, 0.002f, out _);
            frame.transform.localScale = new Vector3(1.05f, 1.3f, 1f);
        }

        /// <summary>Makes pip number <paramref name="index"/>, hidden.</summary>
        private SpriteRenderer MakePip(int index)
        {
            SpriteRenderer pip = AddSprite(transform, "Pip " + (index + 1), _art.WorkerTick, StatusArt.PipColor, PipSize, 2, -0.004f);
            _pips[index] = pip;
            return pip;
        }

        /// <summary>Adds a child with a mesh and a renderer that casts and takes no shadow, at depth <paramref name="z"/> and sorted at <paramref name="order"/>.</summary>
        private static MeshRenderer AddMesh(Transform parent, string name, Mesh mesh, Material material, int order, float z, out MeshFilter filter)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = new Vector3(0f, 0f, z);
            filter = child.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = child.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            return renderer;
        }

        /// <summary>Adds a child with a sprite renderer of the given size (a scale), colour, sort order and depth.</summary>
        private static SpriteRenderer AddSprite(Transform parent, string name, Sprite? sprite, Color color, float size, int order, float z)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = new Vector3(0f, 0f, z);
            child.transform.localScale = new Vector3(size, size, 1f);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
