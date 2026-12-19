#nullable enable

using System;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Attaches a single click listener to a UI Toolkit document root so every enabled button plays an appropriate
    /// UI sound without duplicating audio calls across every screen (M1-08 part A).
    /// </summary>
    public static class UiAudioHooks
    {
        /// <summary>Tracks roots already wired so attaching twice never double-plays clicks.</summary>
        private static readonly ConditionalWeakTable<VisualElement, object> AttachedRoots =
            new ConditionalWeakTable<VisualElement, object>();

        /// <summary>Attaches UI click audio to <paramref name="root"/> if not already attached.</summary>
        /// <param name="root">The document root element, or null.</param>
        /// <param name="play">Callback invoked with the classified <see cref="UiAudioAction"/>.</param>
        public static void Attach(VisualElement? root, Action<UiAudioAction> play)
        {
            if (root == null || play == null)
            {
                return;
            }

            if (AttachedRoots.TryGetValue(root, out _))
            {
                return;
            }

            AttachedRoots.Add(root, new object());
            root.RegisterCallback<ClickEvent>(evt =>
            {
                if (evt.target is VisualElement target)
                {
                    Button? button = FindEnclosingButton(target);
                    if (button != null && button.enabledInHierarchy)
                    {
                        play(Classify(button));
                    }
                }
            });
        }

        /// <summary>Classifies a clicked button into a <see cref="UiAudioAction"/> based on its kit classes and name.</summary>
        private static UiAudioAction Classify(Button button)
        {
            if (button.ClassListContains("tab"))
            {
                return UiAudioAction.SwitchTab;
            }

            string name = button.name ?? string.Empty;
            if (name.EndsWith("-close", StringComparison.Ordinal))
            {
                return UiAudioAction.CloseMenu;
            }

            if (name.Contains("-mute", StringComparison.Ordinal)
                || name.Contains("notify-", StringComparison.Ordinal)
                || name.Contains("haptics", StringComparison.Ordinal))
            {
                return UiAudioAction.Toggle;
            }

            return UiAudioAction.Tap;
        }

        /// <summary>Walks up from <paramref name="element"/> to find the nearest enclosing <see cref="Button"/>.</summary>
        private static Button? FindEnclosingButton(VisualElement element)
        {
            VisualElement? current = element;
            while (current != null)
            {
                if (current is Button button)
                {
                    return button;
                }

                current = current.parent;
            }

            return null;
        }
    }
}
