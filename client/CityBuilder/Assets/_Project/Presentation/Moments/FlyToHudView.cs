#nullable enable

using System;
using System.Globalization;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Pre-allocated pool of UI Toolkit reward tokens that arc smoothly toward the matching HUD chip (M1-08 part B).
    /// Allocates zero visual elements after construction.
    /// </summary>
    public sealed class FlyToHudView
    {
        /// <summary>Flight duration for each reward token, in seconds.</summary>
        private const float FlightDurationSeconds = 0.65f;

        /// <summary>Upward curve height of the quadratic Bezier arc, in panel units.</summary>
        private const float ArcLiftUnits = 64f;

        /// <summary>Pre-allocated token entries.</summary>
        private readonly FlyToken[] _tokens;

        /// <summary>Creates the token pool inside <paramref name="layer"/>.</summary>
        /// <param name="layer">Non-interactive container layer.</param>
        /// <param name="capacity">Maximum concurrent tokens.</param>
        public FlyToHudView(VisualElement layer, int capacity)
        {
            if (layer == null)
            {
                throw new ArgumentNullException(nameof(layer));
            }

            int count = Math.Max(1, capacity);
            _tokens = new FlyToken[count];
            for (int i = 0; i < count; i++)
            {
                var root = new VisualElement { pickingMode = PickingMode.Ignore };
                root.AddToClassList("chip-dark");
                root.AddToClassList("moment-fly-token");
                root.AddToClassList(UiKit.Hidden);

                var icon = new VisualElement { pickingMode = PickingMode.Ignore };
                icon.AddToClassList("icon-sm");
                icon.AddToClassList("moment-fly-icon");

                var label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList("t-number");

                root.Add(icon);
                root.Add(label);
                layer.Add(root);
                _tokens[i] = new FlyToken(root, icon, label);
            }
        }

        /// <summary>Spawns 1 to 3 pooled reward tokens flying from <paramref name="startPanelPos"/> to <paramref name="endPanelPos"/>.</summary>
        /// <param name="item">Item id used to look up the icon texture.</param>
        /// <param name="amount">Positive reward quantity displayed on the token.</param>
        /// <param name="startPanelPos">Starting point in panel coordinates.</param>
        /// <param name="endPanelPos">Destination point in panel coordinates.</param>
        public void Spawn(ItemId item, long amount, Vector2 startPanelPos, Vector2 endPanelPos)
        {
            if (amount <= 0)
            {
                return;
            }

            Texture2D? texture = UiIcons.ForItem(item);
            string text = "+" + amount.ToString(CultureInfo.InvariantCulture);
            for (int i = 0; i < _tokens.Length; i++)
            {
                FlyToken token = _tokens[i];
                if (token.Active)
                {
                    continue;
                }

                token.Active = true;
                token.Elapsed = 0f;
                token.Start = startPanelPos;
                token.End = endPanelPos;
                token.Control = (startPanelPos + endPanelPos) * 0.5f + new Vector2(0f, -ArcLiftUnits);
                UiIcons.Show(token.Icon, texture);
                UiKit.SetShown(token.Icon, texture != null);
                token.Label.text = text;
                token.Root.style.left = startPanelPos.x;
                token.Root.style.top = startPanelPos.y;
                token.Root.style.opacity = 1f;
                UiKit.SetShown(token.Root, true);
                return;
            }
        }

        /// <summary>Advances all active reward tokens by <paramref name="deltaSeconds"/>.</summary>
        /// <param name="deltaSeconds">Elapsed unscaled frame time in seconds.</param>
        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
            {
                return;
            }

            for (int i = 0; i < _tokens.Length; i++)
            {
                FlyToken token = _tokens[i];
                if (!token.Active)
                {
                    continue;
                }

                token.Elapsed += deltaSeconds;
                float t = token.Elapsed / FlightDurationSeconds;
                if (t >= 1f)
                {
                    token.Active = false;
                    UiKit.SetShown(token.Root, false);
                    continue;
                }

                float inv = 1f - t;
                Vector2 pos = inv * inv * token.Start + 2f * inv * t * token.Control + t * t * token.End;
                token.Root.style.left = pos.x;
                token.Root.style.top = pos.y;
                token.Root.style.opacity = t > 0.7f ? (1f - t) / 0.3f : 1f;
            }
        }

        /// <summary>State for one pooled fly-to-HUD token.</summary>
        private sealed class FlyToken
        {
            /// <summary>Creates a token wrapper.</summary>
            public FlyToken(VisualElement root, VisualElement icon, Label label)
            {
                Root = root;
                Icon = icon;
                Label = label;
            }

            /// <summary>Token root container.</summary>
            public VisualElement Root { get; }

            /// <summary>Item icon element.</summary>
            public VisualElement Icon { get; }

            /// <summary>Quantity label element.</summary>
            public Label Label { get; }

            /// <summary>Whether the token is currently in flight.</summary>
            public bool Active { get; set; }

            /// <summary>Elapsed flight time in seconds.</summary>
            public float Elapsed { get; set; }

            /// <summary>Start point in panel coordinates.</summary>
            public Vector2 Start { get; set; }

            /// <summary>Quadratic Bezier control point.</summary>
            public Vector2 Control { get; set; }

            /// <summary>Destination point in panel coordinates.</summary>
            public Vector2 End { get; set; }
        }
    }
}
