#nullable enable

using System;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>
    /// Walks a UI Toolkit tree and replaces <c>@key</c> text attributes with their localized strings, remembering the key per element
    /// so re-applying after a language switch updates every static label and button without a restart (M1-07).
    /// </summary>
    public static class UxmlLocalizer
    {
        /// <summary>Applies the active language to every <c>@key</c> text element under <paramref name="root"/>.</summary>
        public static void Apply(VisualElement root)
        {
            throw new NotImplementedException();
        }
    }
}
