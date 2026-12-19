#nullable enable

using System;
using System.Runtime.CompilerServices;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>
    /// Walks a UI Toolkit tree and replaces <c>@key</c> text attributes with their localized strings, remembering the key per element
    /// so re-applying after a language switch updates every static label and button without a restart (M1-07).
    /// </summary>
    public static class UxmlLocalizer
    {
        /// <summary>Remembers the original <c>@key</c> for each localized <see cref="TextElement"/> without touching <c>userData</c>.</summary>
        private static readonly ConditionalWeakTable<TextElement, string> BoundKeys = new ConditionalWeakTable<TextElement, string>();

        /// <summary>Applies the active language to every <c>@key</c> text element under <paramref name="root"/>.</summary>
        public static void Apply(VisualElement? root)
        {
            if (root == null)
            {
                return;
            }

            ApplyElement(root);
            int count = root.hierarchy.childCount;
            for (int i = 0; i < count; i++)
            {
                Apply(root.hierarchy[i]);
            }
        }

        /// <summary>
        /// Localizes <paramref name="root"/> immediately and re-applies (plus <paramref name="onLanguageChanged"/>) whenever
        /// <see cref="Loc.LanguageChanged"/> fires, unsubscribing automatically when <paramref name="root"/> detaches from its panel.
        /// </summary>
        /// <returns>An unsubscribe action that may also be called from <c>OnDestroy</c>.</returns>
        public static Action Bind(VisualElement root, Action? onLanguageChanged = null)
        {
            Apply(root);
            bool active = true;
            Action<Language> handler = _ =>
            {
                if (!active)
                {
                    return;
                }

                Apply(root);
                onLanguageChanged?.Invoke();
            };

            Loc.LanguageChanged += handler;
            Action unsubscribe = () =>
            {
                if (!active)
                {
                    return;
                }

                active = false;
                Loc.LanguageChanged -= handler;
            };
            root.RegisterCallback<DetachFromPanelEvent>(_ => unsubscribe());
            return unsubscribe;
        }

        /// <summary>Localizes one element if it is a <see cref="TextElement"/> bound to a <c>@key</c>.</summary>
        private static void ApplyElement(VisualElement element)
        {
            if (!(element is TextElement textElement))
            {
                return;
            }

            if (BoundKeys.TryGetValue(textElement, out string? existingKey))
            {
                textElement.text = Loc.Get(existingKey);
                return;
            }

            string raw = textElement.text;
            if (!string.IsNullOrEmpty(raw) && raw.StartsWith("@", StringComparison.Ordinal) && raw.Length > 1)
            {
                string key = raw.Substring(1);
                BoundKeys.Add(textElement, key);
                textElement.text = Loc.Get(key);
            }
        }
    }
}
