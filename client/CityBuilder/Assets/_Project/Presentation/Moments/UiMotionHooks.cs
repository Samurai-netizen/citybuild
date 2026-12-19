#nullable enable

using System;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Attaches subtle haptic tap feedback to enabled UI Toolkit buttons and animates panel opens (M1-08 part B).
    /// </summary>
    public static class UiMotionHooks
    {
        /// <summary>Shared USS class enabling panel enter/open transition.</summary>
        public const string MotionClass = "ui-motion";

        /// <summary>Transient USS class removed shortly after showing to trigger fade/scale ease-in.</summary>
        public const string EnterClass = "ui-motion--enter";

        /// <summary>Tracks roots already wired so attaching twice never double-triggers haptics.</summary>
        private static readonly ConditionalWeakTable<VisualElement, object> AttachedRoots =
            new ConditionalWeakTable<VisualElement, object>();

        /// <summary>Attaches light tap haptic feedback to enabled buttons under <paramref name="root"/>.</summary>
        /// <param name="root">Document root element, or null.</param>
        /// <param name="onHaptic">Optional callback invoked on button click.</param>
        public static void Attach(VisualElement? root, Action<HapticStrength>? onHaptic)
        {
            if (root == null || onHaptic == null)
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
                        onHaptic(HapticStrength.Light);
                    }
                }
            });
        }

        /// <summary>Triggers a brief scale-and-fade entrance animation on a shown panel or sheet.</summary>
        /// <param name="element">Panel or sheet element becoming visible.</param>
        public static void AnimateOpen(VisualElement element)
        {
            if (element == null || element.panel == null)
            {
                return;
            }

            element.AddToClassList(MotionClass);
            element.AddToClassList(EnterClass);
            element.schedule.Execute(() => element.RemoveFromClassList(EnterClass)).ExecuteLater(16);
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
