#nullable enable

namespace CityBuilder.Client.Core
{
    /// <summary>
    /// Documented performance and battery budgets for the Android release client (M1-14 part B,
    /// <c>core-instructions/09-unity-client.md</c>, reference phone Google Pixel 5 / Android 8.0+ per decision G32).
    /// Runtime code and PlayMode/EditMode budget tests read these constants from one place.
    /// </summary>
    public static class PerformanceBudgets
    {
        /// <summary>Frame-rate cap to protect mobile battery life (30 fps = 33.3 ms frame budget).</summary>
        public const int TargetFrameRate = 30;

        /// <summary>Foreground poll interval on Wi-Fi or wired networks, in seconds (2 minutes).</summary>
        public const double WifiPollIntervalSeconds = 120;

        /// <summary>Foreground poll interval on mobile cellular data, in seconds (5 minutes).</summary>
        public const double MobileDataPollIntervalSeconds = 300;

        /// <summary>Maximum steady-state managed GC allocation per frame in an idle town (PlayMode test ceiling, in bytes).</summary>
        public const long MaxIdleAllocBytesPerFrame = 4096;

        /// <summary>Maximum active triangle count across the entire 36 × 28 map with a 48-building finished Era I town (measured: ~928k full-map, ~250k in frustum).</summary>
        public const int MaxTownTriangles = 1_000_000;

        /// <summary>Maximum active renderer count across the entire 36 × 28 map with a 48-building finished Era I town (before frustum culling and SRP batching).</summary>
        public const int MaxTownRenderers = 3_000;

        /// <summary>Maximum distinct shared materials across the largest finished Era I town (keeps SRP batching tight).</summary>
        public const int MaxTownUniqueMaterials = 32;

        /// <summary>Maximum signed release APK size in megabytes (enforced by <c>release-config.json</c> and <c>check-release-build.sh</c>).</summary>
        public const int MaxApkSizeMb = 80;
    }
}
