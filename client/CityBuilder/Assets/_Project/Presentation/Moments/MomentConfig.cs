#nullable enable

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Immutable timing, cap, and pool settings for celebration moments, counters, motion, FX, and haptics (M1-08 part B).
    /// </summary>
    public sealed class MomentConfig
    {
        /// <summary>Default configuration used by the live client.</summary>
        public static MomentConfig Default { get; } = new MomentConfig(
            bannerDurationSeconds: 2.6,
            grandBannerDurationSeconds: 3.4,
            gapBetweenMomentsSeconds: 0.25,
            maxInputBlockSeconds: 0.5,
            grandInputBlockSeconds: 0.35,
            counterTickDurationSeconds: 0.45,
            constructionRiseDurationSeconds: 0.55,
            hapticCooldownSeconds: 0.06,
            fxPoolSize: 48,
            maxFlyTokens: 16);

        /// <summary>Creates a moments configuration.</summary>
        /// <param name="bannerDurationSeconds">Default display duration for standard banners, in seconds.</param>
        /// <param name="grandBannerDurationSeconds">Display duration for grand banners (chapter, land, charter, welcome-back), in seconds.</param>
        /// <param name="gapBetweenMomentsSeconds">Pause between consecutive moments so they never visually overlap.</param>
        /// <param name="maxInputBlockSeconds">Hard upper bound on how long any moment may block player input, in seconds.</param>
        /// <param name="grandInputBlockSeconds">Requested input-block duration for grand moments, clamped by <paramref name="maxInputBlockSeconds"/>.</param>
        /// <param name="counterTickDurationSeconds">Duration for HUD counter interpolation animations, in seconds.</param>
        /// <param name="constructionRiseDurationSeconds">Duration for the building rise animation on completion, in seconds.</param>
        /// <param name="hapticCooldownSeconds">Minimum interval between consecutive haptic triggers, in seconds.</param>
        /// <param name="fxPoolSize">Pre-allocated number of pooled billboard FX quads.</param>
        /// <param name="maxFlyTokens">Pre-allocated number of pooled fly-to-HUD reward tokens.</param>
        public MomentConfig(
            double bannerDurationSeconds,
            double grandBannerDurationSeconds,
            double gapBetweenMomentsSeconds,
            double maxInputBlockSeconds,
            double grandInputBlockSeconds,
            double counterTickDurationSeconds,
            double constructionRiseDurationSeconds,
            double hapticCooldownSeconds,
            int fxPoolSize,
            int maxFlyTokens)
        {
            BannerDurationSeconds = bannerDurationSeconds;
            GrandBannerDurationSeconds = grandBannerDurationSeconds;
            GapBetweenMomentsSeconds = gapBetweenMomentsSeconds;
            MaxInputBlockSeconds = maxInputBlockSeconds;
            GrandInputBlockSeconds = grandInputBlockSeconds;
            CounterTickDurationSeconds = counterTickDurationSeconds;
            ConstructionRiseDurationSeconds = constructionRiseDurationSeconds;
            HapticCooldownSeconds = hapticCooldownSeconds;
            FxPoolSize = fxPoolSize;
            MaxFlyTokens = maxFlyTokens;
        }

        /// <summary>Default display duration for standard banners, in seconds.</summary>
        public double BannerDurationSeconds { get; }

        /// <summary>Display duration for grand banners, in seconds.</summary>
        public double GrandBannerDurationSeconds { get; }

        /// <summary>Pause between consecutive moments, in seconds.</summary>
        public double GapBetweenMomentsSeconds { get; }

        /// <summary>Hard upper bound on how long any moment may block player input, in seconds.</summary>
        public double MaxInputBlockSeconds { get; }

        /// <summary>Requested input-block duration for grand moments, clamped by <see cref="MaxInputBlockSeconds"/>.</summary>
        public double GrandInputBlockSeconds { get; }

        /// <summary>Duration for HUD counter interpolation animations, in seconds.</summary>
        public double CounterTickDurationSeconds { get; }

        /// <summary>Duration for the building rise animation on completion, in seconds.</summary>
        public double ConstructionRiseDurationSeconds { get; }

        /// <summary>Minimum interval between consecutive haptic triggers, in seconds.</summary>
        public double HapticCooldownSeconds { get; }

        /// <summary>Pre-allocated number of pooled billboard FX quads.</summary>
        public int FxPoolSize { get; }

        /// <summary>Pre-allocated number of pooled fly-to-HUD reward tokens.</summary>
        public int MaxFlyTokens { get; }
    }
}
