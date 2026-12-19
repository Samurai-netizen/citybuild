#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Computed directional sun and ambient lighting snapshot for a given local hour of day (M1-08 part C).</summary>
    public readonly struct DayNightLightState
    {
        /// <summary>Creates a lighting state snapshot.</summary>
        /// <param name="sunColor">Directional sun light color.</param>
        /// <param name="sunIntensity">Directional sun light intensity.</param>
        /// <param name="sunPitchDegrees">Directional sun X elevation angle in degrees.</param>
        /// <param name="sunYawDegrees">Directional sun Y azimuth angle in degrees.</param>
        /// <param name="ambientColor">Ambient fill color.</param>
        /// <param name="skyBackgroundColor">Optional sky/clear color.</param>
        public DayNightLightState(
            Color sunColor,
            float sunIntensity,
            float sunPitchDegrees,
            float sunYawDegrees,
            Color ambientColor,
            Color skyBackgroundColor)
        {
            SunColor = sunColor;
            SunIntensity = sunIntensity;
            SunPitchDegrees = sunPitchDegrees;
            SunYawDegrees = sunYawDegrees;
            AmbientColor = ambientColor;
            SkyBackgroundColor = skyBackgroundColor;
        }

        /// <summary>Directional sun light color.</summary>
        public Color SunColor { get; }

        /// <summary>Directional sun light intensity.</summary>
        public float SunIntensity { get; }

        /// <summary>Directional sun pitch angle in degrees.</summary>
        public float SunPitchDegrees { get; }

        /// <summary>Directional sun yaw angle in degrees.</summary>
        public float SunYawDegrees { get; }

        /// <summary>Ambient scene fill color.</summary>
        public Color AmbientColor { get; }

        /// <summary>Clear/sky background tint.</summary>
        public Color SkyBackgroundColor { get; }
    }
}
