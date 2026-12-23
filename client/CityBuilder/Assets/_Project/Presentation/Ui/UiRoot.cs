#nullable enable

using CityBuilder.Client.Presentation.Localization;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>
    /// What every screen with a <see cref="UIDocument"/> of its own needs from its root element, in one place (<c>docs/how-to/add-ui-screen.md</c>):
    /// to tell whether a screen position is over something that takes the pointer, so the ground leaves that press to the UI, and to pad the
    /// root by the screen's safe area. Pure helpers over a root; they keep no state.
    /// </summary>
    public static class UiRoot
    {
        /// <summary>
        /// Whether a screen position (pixels, origin bottom left) is over an element of <paramref name="root"/>'s panel that takes the pointer.
        /// False when there is no root or it is not in a panel yet.
        /// </summary>
        /// <param name="root">The screen's root element, or null before the document exists.</param>
        /// <param name="screenPosition">The position, as the Input System gives it.</param>
        public static bool IsOver(VisualElement? root, Vector2 screenPosition)
        {
            if (root == null || root.panel == null)
            {
                return false;
            }

            // The panel counts from the top left and the Input System from the bottom left; ScreenToPanel only scales.
            Vector2 topLeft = ScreenPoint.ToTopLeft(screenPosition, Screen.height);
            return root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, topLeft)) != null;
        }

        /// <summary>
        /// Hides <paramref name="button"/> completely and stops it taking presses, or brings it back (CR-0008 D22, changed by the owner in playtest
        /// round 4 from faded to gone). It keeps its place in the dock, so nothing else moves, and it is disabled, so it can't be pressed.
        /// </summary>
        /// <param name="button">The button.</param>
        /// <param name="hidden">Whether to hide it.</param>
        public static void HideInDock(Button button, bool hidden)
        {
            button.style.visibility = hidden ? new StyleEnum<Visibility>(Visibility.Hidden) : new StyleEnum<Visibility>(StyleKeyword.Null);
            button.SetEnabled(!hidden);
        }

        /// <summary>The class a root gets while its panel is taller than wide (M0-59): a screen's USS uses it to rearrange for the 400 unit width.</summary>
        public const string PortraitClass = "portrait";

        /// <summary>Bind the material and safe inset on first display as well as future rotations.
        /// A document can finish its first layout before its component receives Start.</summary>
        public static void BindAndPadBySafeArea(VisualElement root, float basePadding, System.Func<Rect>? readSafeArea = null)
        {
            // Geometry changes must not restore template strings over live status and command labels.
            TextSpacing.Bind(root);
            UxmlLocalizer.Apply(root);
            bool trackCutout = Application.isMobilePlatform || readSafeArea != null;
            readSafeArea ??= () => Screen.safeArea;
            Rect lastArea = readSafeArea();
            PadBySafeArea(root, basePadding, lastArea);
            root.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                lastArea = readSafeArea();
                PadBySafeArea(root, basePadding, lastArea);
            });

            // A 180-degree turn can move the notch without changing the root's dimensions.
            // The panel scheduler pauses the check while the document is detached.
            if (trackCutout)
            {
                root.schedule.Execute(() =>
                {
                    Rect area = readSafeArea();
                    if (area != lastArea)
                    {
                        lastArea = area;
                        PadBySafeArea(root, basePadding, area);
                    }
                }).Every(250);
            }
        }

        /// <summary>Pads <paramref name="root"/> by the screen's safe area on top of <paramref name="basePadding"/>, in panel units, and marks it with <see cref="PortraitClass"/> in portrait.</summary>
        /// <param name="root">The screen's root element, laid out already (its resolved size is read).</param>
        /// <param name="basePadding">The padding in panel units before the safe area is added.</param>
        public static void PadBySafeArea(VisualElement root, float basePadding) =>
            PadBySafeArea(root, basePadding, Screen.safeArea);

        /// <summary>Apply a sampled safe area to this document in panel coordinates.</summary>
        private static void PadBySafeArea(VisualElement root, float basePadding, Rect safeArea)
        {
            SafeAreaInsets insets = SafeAreaInsets.From(
                safeArea, Screen.width, Screen.height, root.resolvedStyle.width, root.resolvedStyle.height);
            root.EnableInClassList(PortraitClass, root.resolvedStyle.height > root.resolvedStyle.width);
            // Allow 380 for counters, 80 for controls, 168 for the note and 52 for a short town name.
            float safeWidth = root.resolvedStyle.width - insets.Left - insets.Right - 2 * basePadding;
            root.EnableInClassList("narrow-hud", safeWidth < 680);
            root.style.paddingLeft = basePadding + insets.Left;
            root.style.paddingTop = basePadding + insets.Top;
            root.style.paddingRight = basePadding + insets.Right;
            root.style.paddingBottom = basePadding + insets.Bottom;
            BookSurface.Apply(root);
        }
    }
}
