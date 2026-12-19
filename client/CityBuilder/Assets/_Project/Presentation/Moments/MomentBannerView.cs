#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Renders celebration moment banners from <see cref="MomentQueue"/> and hosts pooled fly-to-HUD tokens (M1-08 part B).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MomentBannerView : MonoBehaviour
    {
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
    }
}
