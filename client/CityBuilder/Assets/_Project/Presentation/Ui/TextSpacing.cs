#nullable enable

using System.Collections.Generic;
using UnityEngine;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>Shares the two PT Serif faces with half the extra line spacing across all runtime panels.</summary>
    internal static class TextSpacing
    {
        /// <summary>One runtime text cache per supplied typeface. Source fonts stay unchanged.</summary>
        private static readonly Dictionary<Font, FontAsset> Faces = new Dictionary<Font, FontAsset>();

        /// <summary>Give newly added text the same body face through inheritance.</summary>
        public static void Bind(VisualElement root)
        {
            Font body = Resources.Load<Font>("UI/Fonts/PTSerif-Regular");
            if (body != null)
            {
                root.style.unityFontDefinition = new StyleFontDefinition(Compact(body));
            }
        }

        /// <summary>Labels and controls with their own typeface need their resolved USS font after layout.</summary>
        public static void Apply(TextElement text)
        {
            if (text.resolvedStyle.unityFontDefinition.font is Font font)
            {
                text.style.unityFontDefinition = new StyleFontDefinition(Compact(font));
            }
            else if (text.resolvedStyle.unityFontDefinition.fontAsset == null)
            {
                text.RegisterCallback<GeometryChangedEvent>(OnFirstLayout);
            }
        }

        /// <summary>Resolve a newly cloned control just once, after its stylesheet has loaded.</summary>
        private static void OnFirstLayout(GeometryChangedEvent evt)
        {
            var text = (TextElement)evt.target;
            text.UnregisterCallback<GeometryChangedEvent>(OnFirstLayout);
            if (text.resolvedStyle.unityFontDefinition.font is Font font)
            {
                text.style.unityFontDefinition = new StyleFontDefinition(Compact(font));
            }
        }

        /// <summary>Keep one em for the type itself and half the leading for both wrapping and explicit breaks.</summary>
        private static FontAsset Compact(Font font)
        {
            if (!Faces.TryGetValue(font, out FontAsset face) || face == null)
            {
                face = FontAsset.CreateFontAsset(font);
                var metrics = face.faceInfo;
                metrics.lineHeight = (metrics.pointSize + metrics.lineHeight) * 0.5f;
                face.faceInfo = metrics;
                Faces[font] = face;
            }

            return face;
        }

        /// <summary>Clear references when entering play with domain reload disabled.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Faces.Clear();
    }
}
