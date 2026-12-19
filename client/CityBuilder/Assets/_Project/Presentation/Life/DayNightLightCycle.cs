#nullable enable

using UnityEngine;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Applies <see cref="DayNightLightModel"/> to the city's directional sun light and ambient fill based on device local time
    /// (M1-08 part C). Presentation-only: never reads or modifies simulation state.
    /// </summary>
    public sealed class DayNightLightCycle
    {
        /// <summary>Seconds between lighting re-evaluations.</summary>
        private const float UpdateIntervalSeconds = 1.0f;

        /// <summary>Directional sun light driven by device time.</summary>
        private readonly Light? _sun;

        /// <summary>Pure lighting curve model.</summary>
        private readonly DayNightLightModel _model;

        /// <summary>Seconds remaining before the next lighting update.</summary>
        private float _cooldown;

        /// <summary>Creates a light cycle controller and applies the current local-time lighting immediately.</summary>
        /// <param name="sun">Directional sun light to drive, or null in headless tests.</param>
        /// <param name="model">Optional lighting model override; null uses device local time.</param>
        public DayNightLightCycle(Light? sun, DayNightLightModel? model = null)
        {
            _sun = sun;
            _model = model ?? new DayNightLightModel();
            ApplyNow();
        }

        /// <summary>Re-evaluates and applies local-time lighting once per second.</summary>
        /// <param name="deltaSeconds">Frame duration in seconds.</param>
        public void Tick(float deltaSeconds)
        {
            _cooldown -= deltaSeconds;
            if (_cooldown > 0f)
            {
                return;
            }

            ApplyNow();
        }

        /// <summary>Evaluates the current device local time and applies it to the sun and ambient light.</summary>
        public void ApplyNow()
        {
            _cooldown = UpdateIntervalSeconds;
            DayNightLightState state = _model.EvaluateNow();
            if (_sun != null)
            {
                _sun.color = state.SunColor;
                _sun.intensity = state.SunIntensity;
                _sun.transform.rotation = Quaternion.Euler(state.SunPitchDegrees, state.SunYawDegrees, 0f);
            }

            RenderSettings.ambientLight = state.AmbientColor;
        }
    }
}
