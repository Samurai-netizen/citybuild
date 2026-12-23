#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Evaluates the drifting cloud shadow layers and their daylight fade.</summary>
    public static class CloudShadowModel
    {
        /// <summary>Number of cells over which the shader repeats its noise in each axis.</summary>
        private const float NoisePeriod = 16f;

        /// <summary>Seconds before the broader, slower patches repeat.</summary>
        private const double SlowPeriodSeconds = 1600d;

        /// <summary>Seconds before the smaller, faster patches repeat.</summary>
        private const double FastPeriodSeconds = 960d;

        /// <summary>Below this sun direction Y component, the projection is too shallow to show distinct cloud shadows.</summary>
        private const float FadeStartsAt = 0.20f;

        /// <summary>Sun direction Y component at which the mask reaches full strength.</summary>
        private const float FadeEndsAt = 0.62f;

        /// <summary>Largest fraction of direct sunlight the mask removes.</summary>
        private const float MaximumStrength = 0.58f;

        /// <summary>Returns the two layers' offsets in noise cells at elapsed time in seconds.</summary>
        public static Vector4 DriftAt(double elapsedSeconds)
        {
            float slow = DriftPhase(elapsedSeconds, SlowPeriodSeconds);
            float fast = DriftPhase(elapsedSeconds, FastPeriodSeconds);
            // Whole periods on both axes let each layer repeat at the same heading without a seam.
            return new Vector4(slow * 2f, slow, fast * 2f, fast);
        }

        /// <summary>Returns the fraction of direct light removed at the center of the darkest patches.</summary>
        public static float StrengthAt(float sunElevation)
            => Mathf.SmoothStep(0f, MaximumStrength, Mathf.InverseLerp(FadeStartsAt, FadeEndsAt, sunElevation));

        /// <summary>Returns a layer's bounded displacement along Z in noise cells.</summary>
        private static float DriftPhase(double elapsedSeconds, double periodSeconds)
            => (float)((elapsedSeconds % periodSeconds) / periodSeconds) * NoisePeriod;
    }
}
