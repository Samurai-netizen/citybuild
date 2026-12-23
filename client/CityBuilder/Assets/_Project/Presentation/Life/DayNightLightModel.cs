#nullable enable

using System;
using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Maps elapsed presentation time to the town's sun, moon and ambient lighting.</summary>
    public sealed class DayNightLightModel
    {
        /// <summary>Seconds for one complete rotation.</summary>
        private const double CycleSeconds = 20d * 60d;

        /// <summary>The sun stays above the horizon for the first 70 percent of the cycle.</summary>
        private const double DaylightSeconds = CycleSeconds * 0.7d;

        /// <summary>Phase offset in seconds that opens a new town view in full daylight.</summary>
        public const double MiddaySeconds = DaylightSeconds / 2d;

        /// <summary>The sun's high path across the town, with an angled key light at noon.</summary>
        private static readonly Quaternion SunOrbit = Quaternion.Euler(0f, -25f, 0f) * Quaternion.Euler(60f, 0f, 0f);

        /// <summary>The moon's lower path, at a different angle to the streets.</summary>
        private static readonly Quaternion MoonOrbit = Quaternion.Euler(0f, 20f, 0f) * Quaternion.Euler(42f, 0f, 0f);

        /// <summary>Low sun at dawn and dusk.</summary>
        private static readonly Color HorizonSun = new Color(1f, 0.61f, 0.36f);

        /// <summary>Warm daylight that keeps the colors of the art distinct.</summary>
        private static readonly Color MiddaySun = new Color(1f, 0.95f, 0.82f);

        /// <summary>Cool moonlight, distinct from the sun and future warm lanterns.</summary>
        private static readonly Color Moonlight = new Color(0.61f, 0.75f, 1f);

        /// <summary>Returns the lighting at the given number of seconds since sunrise, wrapping in either direction.</summary>
        public DayNightLightState Evaluate(double elapsedSeconds)
        {
            double phase = elapsedSeconds % CycleSeconds;
            if (phase < 0d)
            {
                phase += CycleSeconds;
            }

            bool isDaytime = phase < DaylightSeconds;
            double angle = Math.PI * (isDaytime
                ? phase / DaylightSeconds
                : 1d + ((phase - DaylightSeconds) / (CycleSeconds - DaylightSeconds)));
            float height = (float)Math.Sin(angle);
            var orbitPosition = new Vector3((float)Math.Cos(angle), 0f, -height);
            float sunHeight = isDaytime ? height : 0f;
            float moonHeight = isDaytime ? 0f : -height;
            float daylight = Mathf.SmoothStep(0f, 1f, (height + 0.24f) / 0.62f);

            var sun = new DirectionalLightState(
                SunOrbit * orbitPosition,
                Color.Lerp(HorizonSun, MiddaySun, Mathf.SmoothStep(0f, 1f, sunHeight / 0.75f)),
                1.45f * Mathf.SmoothStep(0f, 1f, sunHeight / 0.65f),
                0.85f * Mathf.SmoothStep(0f, 1f, sunHeight / 0.4f));
            var moon = new DirectionalLightState(
                MoonOrbit * -orbitPosition,
                Moonlight,
                0.38f * Mathf.SmoothStep(0f, 1f, moonHeight / 0.55f),
                0.5f * Mathf.SmoothStep(0f, 1f, moonHeight / 0.45f));

            return new DayNightLightState(
                isDaytime,
                sun,
                moon,
                Color.Lerp(new Color(0.30f, 0.36f, 0.50f), new Color(0.66f, 0.74f, 0.84f), daylight),
                Color.Lerp(new Color(0.20f, 0.25f, 0.35f), new Color(0.56f, 0.58f, 0.61f), daylight),
                Color.Lerp(new Color(0.13f, 0.16f, 0.23f), new Color(0.32f, 0.34f, 0.28f), daylight),
                Color.Lerp(new Color(0.055f, 0.072f, 0.11f), new Color(0.22f, 0.30f, 0.36f), daylight));
        }
    }
}
