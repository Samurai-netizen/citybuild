#nullable enable

using System;
using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Maps local device time (0..24 hours) to smooth cosmetic lighting for dawn, day, evening, and night (M1-08 part C).
    /// Strictly Presentation-only: never reads or mutates simulation state.
    /// </summary>
    public sealed class DayNightLightModel
    {
        /// <summary>One keyframe of lighting along the 24-hour curve.</summary>
        private readonly struct Keyframe
        {
            /// <summary>Hour of day in [0, 24].</summary>
            public readonly float Hour;

            /// <summary>Directional sun color.</summary>
            public readonly Color SunColor;

            /// <summary>Directional sun intensity.</summary>
            public readonly float SunIntensity;

            /// <summary>Sun pitch angle in degrees.</summary>
            public readonly float Pitch;

            /// <summary>Sun yaw angle in degrees.</summary>
            public readonly float Yaw;

            /// <summary>Ambient fill color.</summary>
            public readonly Color Ambient;

            /// <summary>Sky/clear background tint.</summary>
            public readonly Color Sky;

            /// <summary>Creates a lighting keyframe.</summary>
            public Keyframe(float hour, Color sunColor, float sunIntensity, float pitch, float yaw, Color ambient, Color sky)
            {
                Hour = hour;
                SunColor = sunColor;
                SunIntensity = sunIntensity;
                Pitch = pitch;
                Yaw = yaw;
                Ambient = ambient;
                Sky = sky;
            }
        }

        /// <summary>Smooth 24-hour northern daylight curve keeping the city clearly readable even at night.</summary>
        private static readonly Keyframe[] Keyframes =
        {
            new Keyframe(0.0f,  new Color(0.55f, 0.65f, 0.90f), 0.42f, 28f, -15f, new Color(0.24f, 0.28f, 0.40f), new Color(0.07f, 0.09f, 0.14f)),
            new Keyframe(5.0f,  new Color(0.58f, 0.66f, 0.88f), 0.46f, 24f, -65f, new Color(0.26f, 0.29f, 0.40f), new Color(0.08f, 0.10f, 0.15f)),
            new Keyframe(6.5f,  new Color(1.00f, 0.78f, 0.56f), 0.78f, 30f, -55f, new Color(0.42f, 0.37f, 0.35f), new Color(0.12f, 0.12f, 0.15f)),
            new Keyframe(12.0f, new Color(1.00f, 0.97f, 0.90f), 1.15f, 58f, -30f, new Color(0.52f, 0.53f, 0.50f), new Color(0.10f, 0.12f, 0.14f)),
            new Keyframe(16.5f, new Color(1.00f, 0.92f, 0.80f), 1.02f, 46f,   5f, new Color(0.48f, 0.46f, 0.43f), new Color(0.10f, 0.12f, 0.14f)),
            new Keyframe(19.0f, new Color(1.00f, 0.68f, 0.42f), 0.74f, 26f,  35f, new Color(0.40f, 0.33f, 0.32f), new Color(0.11f, 0.10f, 0.14f)),
            new Keyframe(21.5f, new Color(0.62f, 0.68f, 0.90f), 0.46f, 26f,  20f, new Color(0.26f, 0.29f, 0.40f), new Color(0.08f, 0.09f, 0.14f)),
            new Keyframe(24.0f, new Color(0.55f, 0.65f, 0.90f), 0.42f, 28f, -15f, new Color(0.24f, 0.28f, 0.40f), new Color(0.07f, 0.09f, 0.14f)),
        };

        /// <summary>Injectable local-time provider (defaults to <see cref="DateTime.Now"/>).</summary>
        private readonly Func<DateTime> _nowProvider;

        /// <summary>Creates a day/night lighting model.</summary>
        /// <param name="nowProvider">Optional clock returning device local time; defaults to <see cref="DateTime.Now"/>.</param>
        public DayNightLightModel(Func<DateTime>? nowProvider = null)
        {
            _nowProvider = nowProvider ?? (() => DateTime.Now);
        }

        /// <summary>Evaluates lighting for the current device local time.</summary>
        public DayNightLightState EvaluateNow()
        {
            DateTime now = _nowProvider();
            float hour = now.Hour + (now.Minute / 60f) + (now.Second / 3600f);
            return Evaluate(hour);
        }

        /// <summary>Evaluates lighting for the given continuous hour of day (normalized modulo 24).</summary>
        /// <param name="hourOfDay">Hour in local time.</param>
        public DayNightLightState Evaluate(float hourOfDay)
        {
            float h = hourOfDay % 24f;
            if (h < 0f)
            {
                h += 24f;
            }

            for (int i = 0; i < Keyframes.Length - 1; i++)
            {
                Keyframe a = Keyframes[i];
                Keyframe b = Keyframes[i + 1];
                if (h >= a.Hour && h <= b.Hour)
                {
                    float span = b.Hour - a.Hour;
                    float t = span > 0f ? (h - a.Hour) / span : 0f;
                    return new DayNightLightState(
                        Color.Lerp(a.SunColor, b.SunColor, t),
                        Mathf.Lerp(a.SunIntensity, b.SunIntensity, t),
                        Mathf.Lerp(a.Pitch, b.Pitch, t),
                        Mathf.Lerp(a.Yaw, b.Yaw, t),
                        Color.Lerp(a.Ambient, b.Ambient, t),
                        Color.Lerp(a.Sky, b.Sky, t));
                }
            }

            Keyframe last = Keyframes[Keyframes.Length - 1];
            return new DayNightLightState(last.SunColor, last.SunIntensity, last.Pitch, last.Yaw, last.Ambient, last.Sky);
        }
    }
}
