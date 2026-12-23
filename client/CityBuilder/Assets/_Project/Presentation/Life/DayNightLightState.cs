#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>The directional lights and environmental colors at one point in the town's cycle.</summary>
    public readonly struct DayNightLightState
    {
        /// <summary>Creates a snapshot of both celestial lights and the surrounding ambient colors.</summary>
        public DayNightLightState(
            bool isDaytime,
            DirectionalLightState sun,
            DirectionalLightState moon,
            Color ambientSky,
            Color ambientEquator,
            Color ambientGround,
            Color background)
        {
            IsDaytime = isDaytime;
            Sun = sun;
            Moon = moon;
            AmbientSky = ambientSky;
            AmbientEquator = ambientEquator;
            AmbientGround = ambientGround;
            Background = background;
        }

        /// <summary>Whether the sun is the active main light.</summary>
        public bool IsDaytime { get; }

        /// <summary>Sun direction, color and strength.</summary>
        public DirectionalLightState Sun { get; }

        /// <summary>Moon direction, color and strength.</summary>
        public DirectionalLightState Moon { get; }

        /// <summary>Ambient color for upward-facing surfaces.</summary>
        public Color AmbientSky { get; }

        /// <summary>Ambient color for vertical surfaces.</summary>
        public Color AmbientEquator { get; }

        /// <summary>Ambient color for downward-facing surfaces.</summary>
        public Color AmbientGround { get; }

        /// <summary>Camera clear color beyond the terrain.</summary>
        public Color Background { get; }
    }

    /// <summary>Appearance of a light as it travels through its orbit.</summary>
    public readonly struct DirectionalLightState
    {
        /// <summary>Creates a light state from a unit vector pointing toward the source, a tint, intensity and shadow opacity.</summary>
        public DirectionalLightState(Vector3 directionToSource, Color color, float intensity, float shadowStrength)
        {
            DirectionToSource = directionToSource;
            Color = color;
            Intensity = intensity;
            ShadowStrength = shadowStrength;
        }

        /// <summary>World direction from the town toward the source.</summary>
        public Vector3 DirectionToSource { get; }

        /// <summary>Tint of the directional light.</summary>
        public Color Color { get; }

        /// <summary>Intensity, zero below the horizon.</summary>
        public float Intensity { get; }

        /// <summary>Shadow opacity, faded near the horizon.</summary>
        public float ShadowStrength { get; }
    }
}
