#nullable enable

using UnityEngine;
using UnityEngine.Rendering;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Applies the cosmetic town light cycle to Unity's camera, lights and ambient environment.</summary>
    public sealed class DayNightLightCycle
    {
        /// <summary>Sample interval in seconds for the cloud mask and other lighting properties.</summary>
        private const double EnvironmentSampleIntervalSeconds = 0.08d;

        /// <summary>Camera that clears to the current sky color.</summary>
        private readonly Camera _camera;

        /// <summary>Directional sunlight above the horizon during the day.</summary>
        private readonly Light _sun;

        /// <summary>Directional moonlight above the horizon at night.</summary>
        private readonly Light _moon;

        /// <summary>Evaluates the current lighting from elapsed time.</summary>
        private readonly DayNightLightModel _model = new DayNightLightModel();

        /// <summary>Unity real time in seconds when the town view opened.</summary>
        private readonly double _startedAt;

        /// <summary>Earliest Unity real time in seconds for the next environment update.</summary>
        private double _nextEnvironmentSampleAt;

        /// <summary>Mask renderer created when the town first shows a grid, if URP supports cookies.</summary>
        private CloudShadowView? _cloudShadows;

        /// <summary>Width and depth of the full map in world units.</summary>
        private Vector2 _cloudMapSize;

        /// <summary>Scene's original main light.</summary>
        private readonly Light? _previousMainLight;

        /// <summary>Scene's original ambient lighting mode.</summary>
        private readonly AmbientMode _previousAmbientMode;

        /// <summary>Scene's original ambient sky color.</summary>
        private readonly Color _previousAmbientSky;

        /// <summary>Scene's original ambient equator color.</summary>
        private readonly Color _previousAmbientEquator;

        /// <summary>Scene's original ambient ground color.</summary>
        private readonly Color _previousAmbientGround;

        /// <summary>Starts the town in full daylight and takes ownership of the scene's ambient settings.</summary>
        public DayNightLightCycle(Camera camera, Light sun, Light moon, double realTimeSeconds)
        {
            _camera = camera;
            _sun = sun;
            _moon = moon;
            _startedAt = realTimeSeconds;
            _nextEnvironmentSampleAt = realTimeSeconds;
            _previousMainLight = RenderSettings.sun;
            _previousAmbientMode = RenderSettings.ambientMode;
            _previousAmbientSky = RenderSettings.ambientSkyColor;
            _previousAmbientEquator = RenderSettings.ambientEquatorColor;
            _previousAmbientGround = RenderSettings.ambientGroundColor;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Tick(realTimeSeconds);
        }

        /// <summary>Updates the world bounds used by the sunlight cookie without restarting its clock.</summary>
        public void SetCloudShadowBounds(Vector2 mapSize, double realTimeSeconds)
        {
            _cloudMapSize = mapSize;
            _cloudShadows ??= CloudShadowView.TryCreate(_sun);
            _nextEnvironmentSampleAt = realTimeSeconds;
            Tick(realTimeSeconds);
        }

        /// <summary>Rotates both lights every frame and refreshes the rest of the environment at its sample interval.</summary>
        public void Tick(double realTimeSeconds)
        {
            double elapsed = realTimeSeconds - _startedAt;
            DayNightLightState state = _model.Evaluate(elapsed + DayNightLightModel.MiddaySeconds);
            _sun.transform.rotation = Quaternion.LookRotation(-state.Sun.DirectionToSource);
            _moon.transform.rotation = Quaternion.LookRotation(-state.Moon.DirectionToSource);
            if (realTimeSeconds < _nextEnvironmentSampleAt)
            {
                return;
            }

            _nextEnvironmentSampleAt = realTimeSeconds + EnvironmentSampleIntervalSeconds;
            ApplyLight(_sun, state.Sun, state.IsDaytime);
            ApplyLight(_moon, state.Moon, !state.IsDaytime);
            _cloudShadows?.Tick(_cloudMapSize, state.IsDaytime ? state.Sun.DirectionToSource.y : 0f, elapsed);
            Light mainLight = state.IsDaytime ? _sun : _moon;
            if (RenderSettings.sun != mainLight)
            {
                RenderSettings.sun = mainLight;
            }

            RenderSettings.ambientSkyColor = state.AmbientSky;
            RenderSettings.ambientEquatorColor = state.AmbientEquator;
            RenderSettings.ambientGroundColor = state.AmbientGround;
            _camera.backgroundColor = state.Background;
        }

        /// <summary>Returns the scene's lighting settings when the city view closes.</summary>
        public void RestoreSceneLighting()
        {
            _cloudShadows?.Destroy();
            _cloudShadows = null;
            RenderSettings.sun = _previousMainLight;
            RenderSettings.ambientSkyColor = _previousAmbientSky;
            RenderSettings.ambientEquatorColor = _previousAmbientEquator;
            RenderSettings.ambientGroundColor = _previousAmbientGround;
            RenderSettings.ambientMode = _previousAmbientMode;
        }

        /// <summary>Applies the sampled light properties and enables only the above-horizon light.</summary>
        private static void ApplyLight(Light light, DirectionalLightState state, bool isAboveHorizon)
        {
            light.color = state.Color;
            light.intensity = state.Intensity;
            light.shadowStrength = state.ShadowStrength;
            light.enabled = isAboveHorizon;
        }
    }
}
