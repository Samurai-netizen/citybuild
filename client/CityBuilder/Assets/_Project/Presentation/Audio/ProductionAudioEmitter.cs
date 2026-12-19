#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Plays ambient work sounds for working producer buildings only when the camera is zoomed in close enough
    /// (with proximity volume attenuation), or at full volume whenever a working building's inspector menu is open (M1-08 part A).
    /// </summary>
    public sealed class ProductionAudioEmitter
    {
        /// <summary>Minimum audible proximity volume scale; quieter sounds are skipped.</summary>
        private const float MinAudibleScale = 0.01f;

        /// <summary>Audio config providing camera distance, radius, and cooldown limits.</summary>
        private readonly AudioConfig _config;

        /// <summary>Callback invoked with the chosen canonical sound id and proximity volume scale in [0, 1].</summary>
        private readonly Action<string, float> _playSound;

        /// <summary>Reusable candidate buffer to avoid per-tick allocations.</summary>
        private readonly List<(string SoundId, float VolumeScale)> _candidates = new List<(string, float)>();

        /// <summary>Time of the previous production sound trigger in seconds.</summary>
        private double _lastPlayedAt = double.NegativeInfinity;

        /// <summary>Previously inspected building id, used to play immediately when opening a building menu.</summary>
        private int? _lastInspectedBuildingId;

        /// <summary>Rotation cursor across nearby working producers.</summary>
        private int _nextIndex;

        /// <summary>Creates a production audio emitter with proximity volume scaling.</summary>
        /// <param name="config">Audio configuration providing camera distance, radius, and cooldown.</param>
        /// <param name="playSound">Callback invoked with each triggered sound id and volume scale in [0, 1].</param>
        public ProductionAudioEmitter(AudioConfig config, Action<string, float> playSound)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _playSound = playSound ?? throw new ArgumentNullException(nameof(playSound));
        }

        /// <summary>Creates a production audio emitter using full-volume callbacks.</summary>
        /// <param name="config">Audio configuration providing camera distance, radius, and cooldown.</param>
        /// <param name="playSound">Callback invoked with each triggered sound id.</param>
        public ProductionAudioEmitter(AudioConfig config, Action<string> playSound)
            : this(config, (id, _) => (playSound ?? throw new ArgumentNullException(nameof(playSound)))(id))
        {
        }

        /// <summary>
        /// Checks the inspected building (full volume regardless of camera distance) or working producers near
        /// (<paramref name="focusX"/>, <paramref name="focusZ"/>) when zoomed in, and triggers at most one sound.
        /// </summary>
        /// <param name="city">Current displayed city state.</param>
        /// <param name="content">Loaded game content.</param>
        /// <param name="focusX">Camera ground focus X coordinate in tile units.</param>
        /// <param name="focusZ">Camera ground focus Z coordinate in tile units.</param>
        /// <param name="cameraDistance">Camera distance from its ground focus in world units.</param>
        /// <param name="nowSeconds">Monotonic time in seconds.</param>
        /// <param name="inspectedBuildingId">Currently open building inspector's building id, or null when closed.</param>
        public void Tick(
            CityState city,
            GameContent content,
            float focusX,
            float focusZ,
            float cameraDistance,
            double nowSeconds,
            int? inspectedBuildingId = null)
        {
            if (inspectedBuildingId.HasValue && TryFindBuilding(city, inspectedBuildingId.Value, out Building? inspected))
            {
                if (inspected != null && SoundMap.TryForProducer(inspected.TypeId, out string inspectedSound))
                {
                    BuildingStatus status = BuildingStatusModel.Describe(city, content, inspected);
                    if (BuildingDecor.IsWorking(city, content, inspected, status))
                    {
                        bool justOpened = _lastInspectedBuildingId != inspectedBuildingId;
                        _lastInspectedBuildingId = inspectedBuildingId;
                        if (justOpened || nowSeconds - _lastPlayedAt >= _config.ProductionSoundCooldownSeconds)
                        {
                            _lastPlayedAt = nowSeconds;
                            _playSound(inspectedSound, 1f);
                        }

                        return;
                    }
                }
            }

            _lastInspectedBuildingId = inspectedBuildingId;

            if (nowSeconds - _lastPlayedAt < _config.ProductionSoundCooldownSeconds)
            {
                return;
            }

            float maxCam = _config.ProductionSoundMaxCameraDistance;
            if (cameraDistance >= maxCam)
            {
                return;
            }

            float minCam = _config.ProductionSoundMinCameraDistance;
            float camSpan = maxCam - minCam;
            float zoomFactor = camSpan > 0.001f ? Clamp01((maxCam - cameraDistance) / camSpan) : 1f;
            float radius = _config.ProductionSoundRadiusTiles;
            float radiusSq = radius * radius;
            _candidates.Clear();

            IReadOnlyList<Building> buildings = city.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                if (!SoundMap.TryForProducer(building.TypeId, out string soundId))
                {
                    continue;
                }

                float dx = building.X - focusX;
                float dz = building.Y - focusZ;
                float distSq = dx * dx + dz * dz;
                if (distSq > radiusSq)
                {
                    continue;
                }

                float groundFactor = radius > 0.001f ? Clamp01(1f - (float)Math.Sqrt(distSq) / radius) : 1f;
                float volumeScale = zoomFactor * groundFactor;
                if (volumeScale <= MinAudibleScale)
                {
                    continue;
                }

                BuildingStatus status = BuildingStatusModel.Describe(city, content, building);
                if (BuildingDecor.IsWorking(city, content, building, status))
                {
                    _candidates.Add((soundId, volumeScale));
                }
            }

            if (_candidates.Count == 0)
            {
                return;
            }

            int index = _nextIndex % _candidates.Count;
            _nextIndex = index + 1;
            _lastPlayedAt = nowSeconds;
            (string chosenId, float chosenVolume) = _candidates[index];
            _playSound(chosenId, chosenVolume);
        }

        /// <summary>Finds a building by id in <paramref name="city"/>.</summary>
        private static bool TryFindBuilding(CityState city, int buildingId, out Building? building)
        {
            IReadOnlyList<Building> buildings = city.Buildings;
            for (int i = 0; i < buildings.Count; i++)
            {
                if (buildings[i].Id == buildingId)
                {
                    building = buildings[i];
                    return true;
                }
            }

            building = null;
            return false;
        }

        /// <summary>Clamps <paramref name="value"/> to [0, 1].</summary>
        private static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);
    }
}
