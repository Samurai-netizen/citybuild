#nullable enable

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Tuning constants for cosmetic ambient town life and frame-budget throttling (M1-08 part C).
    /// Display only: never affects engine state, simulation ticks, or economy numbers.
    /// </summary>
    public sealed class LifeConfig
    {
        /// <summary>Default ambient life configuration.</summary>
        public static readonly LifeConfig Default = new LifeConfig();

        /// <summary>Hard upper cap on concurrent ambient figures (villagers, animals, and birds combined).</summary>
        public int MaxAmbientFigures { get; }

        /// <summary>Minimum ambient figure cap even under sustained heavy frame pressure.</summary>
        public int MinAmbientFigures { get; }

        /// <summary>Maximum number of circling birds overhead (counted within <see cref="MaxAmbientFigures"/>).</summary>
        public int MaxBirds { get; }

        /// <summary>Target frame duration in milliseconds corresponding to 30 fps.</summary>
        public float TargetFrameMs { get; }

        /// <summary>Smoothed frame time above which the governor counts slow frames.</summary>
        public float HighFrameThresholdMs { get; }

        /// <summary>Smoothed frame time below which the governor counts fast frames.</summary>
        public float LowFrameThresholdMs { get; }

        /// <summary>Consecutive slow frames before stepping the ambient figure cap down.</summary>
        public int SlowFramesBeforeStepDown { get; }

        /// <summary>Consecutive fast frames before stepping the ambient figure cap up.</summary>
        public int FastFramesBeforeStepUp { get; }

        /// <summary>How many figures to remove per step-down adjustment.</summary>
        public int StepDownAmount { get; }

        /// <summary>How many figures to restore per step-up adjustment.</summary>
        public int StepUpAmount { get; }

        /// <summary>Maximum wander radius in tiles from a ground figure's anchor point.</summary>
        public float WanderRadiusTiles { get; }

        /// <summary>Walking speed of townsfolk in tiles per second.</summary>
        public float VillagerSpeedTilesPerSec { get; }

        /// <summary>Walking speed of ground animals in tiles per second.</summary>
        public float AnimalSpeedTilesPerSec { get; }

        /// <summary>Circling speed of birds in tiles per second.</summary>
        public float BirdSpeedTilesPerSec { get; }

        /// <summary>Maximum triangle count permitted per ambient villager or animal model (<c>STYLE.md</c> / <c>AR-M1-08</c>).</summary>
        public int MaxModelTriangles { get; }

        /// <summary>Creates an ambient life configuration with the given limits.</summary>
        /// <param name="maxAmbientFigures">Hard upper cap on concurrent ambient figures.</param>
        /// <param name="minAmbientFigures">Minimum cap under frame pressure.</param>
        /// <param name="maxBirds">Maximum concurrent birds.</param>
        /// <param name="targetFrameMs">Target frame time in milliseconds.</param>
        /// <param name="highFrameThresholdMs">Slow-frame threshold in milliseconds.</param>
        /// <param name="lowFrameThresholdMs">Fast-frame threshold in milliseconds.</param>
        /// <param name="slowFramesBeforeStepDown">Slow frames required to step cap down.</param>
        /// <param name="fastFramesBeforeStepUp">Fast frames required to step cap up.</param>
        /// <param name="stepDownAmount">Figures removed on each step down.</param>
        /// <param name="stepUpAmount">Figures restored on each step up.</param>
        /// <param name="wanderRadiusTiles">Maximum wander radius in tiles.</param>
        /// <param name="villagerSpeedTilesPerSec">Villager speed in tiles/second.</param>
        /// <param name="animalSpeedTilesPerSec">Animal speed in tiles/second.</param>
        /// <param name="birdSpeedTilesPerSec">Bird speed in tiles/second.</param>
        /// <param name="maxModelTriangles">Maximum triangles per ambient model.</param>
        public LifeConfig(
            int maxAmbientFigures = 16,
            int minAmbientFigures = 2,
            int maxBirds = 4,
            float targetFrameMs = 33.33f,
            float highFrameThresholdMs = 36.0f,
            float lowFrameThresholdMs = 26.0f,
            int slowFramesBeforeStepDown = 15,
            int fastFramesBeforeStepUp = 45,
            int stepDownAmount = 2,
            int stepUpAmount = 1,
            float wanderRadiusTiles = 2.5f,
            float villagerSpeedTilesPerSec = 0.45f,
            float animalSpeedTilesPerSec = 0.35f,
            float birdSpeedTilesPerSec = 1.2f,
            int maxModelTriangles = 600)
        {
            MaxAmbientFigures = maxAmbientFigures < 0 ? 0 : maxAmbientFigures;
            MinAmbientFigures = minAmbientFigures < 0 ? 0 : (minAmbientFigures > MaxAmbientFigures ? MaxAmbientFigures : minAmbientFigures);
            MaxBirds = maxBirds < 0 ? 0 : (maxBirds > MaxAmbientFigures ? MaxAmbientFigures : maxBirds);
            TargetFrameMs = targetFrameMs;
            HighFrameThresholdMs = highFrameThresholdMs;
            LowFrameThresholdMs = lowFrameThresholdMs;
            SlowFramesBeforeStepDown = slowFramesBeforeStepDown < 1 ? 1 : slowFramesBeforeStepDown;
            FastFramesBeforeStepUp = fastFramesBeforeStepUp < 1 ? 1 : fastFramesBeforeStepUp;
            StepDownAmount = stepDownAmount < 1 ? 1 : stepDownAmount;
            StepUpAmount = stepUpAmount < 1 ? 1 : stepUpAmount;
            WanderRadiusTiles = wanderRadiusTiles;
            VillagerSpeedTilesPerSec = villagerSpeedTilesPerSec;
            AnimalSpeedTilesPerSec = animalSpeedTilesPerSec;
            BirdSpeedTilesPerSec = birdSpeedTilesPerSec;
            MaxModelTriangles = maxModelTriangles;
        }
    }
}
