#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Audio
{
    /// <summary>
    /// Plays ambient work sounds for working producer buildings near the camera focus at a bounded cooldown,
    /// rotating across nearby buildings so one building never dominates the mix (M1-08 part A).
    /// </summary>
    public sealed class ProductionAudioEmitter
    {
        /// <summary>Audio config providing radius and cooldown limits.</summary>
        private readonly AudioConfig _config;

        /// <summary>Callback invoked with the chosen canonical sound id.</summary>
        private readonly Action<string> _playSound;

        /// <summary>Reusable candidate buffer to avoid per-tick allocations.</summary>
        private readonly List<string> _candidates = new List<string>();

        /// <summary>Time of the previous production sound trigger in seconds.</summary>
        private double _lastPlayedAt = double.NegativeInfinity;

        /// <summary>Rotation cursor across nearby working producers.</summary>
        private int _nextIndex;

        /// <summary>Creates a production audio emitter.</summary>
        /// <param name="config">Audio configuration providing radius and cooldown.</param>
        /// <param name="playSound">Callback invoked with each triggered sound id.</param>
        public ProductionAudioEmitter(AudioConfig config, Action<string> playSound)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            _playSound = playSound ?? throw new ArgumentNullException(nameof(playSound));
        }

        /// <summary>Checks working producers near (<paramref name="focusX"/>, <paramref name="focusZ"/>) and triggers at most one sound.</summary>
        /// <param name="city">Current displayed city state.</param>
        /// <param name="content">Loaded game content.</param>
        /// <param name="focusX">Camera ground focus X coordinate in tile units.</param>
        /// <param name="focusZ">Camera ground focus Z coordinate in tile units.</param>
        /// <param name="nowSeconds">Monotonic time in seconds.</param>
        public void Tick(CityState city, GameContent content, float focusX, float focusZ, double nowSeconds)
        {
            if (nowSeconds - _lastPlayedAt < _config.ProductionSoundCooldownSeconds)
            {
                return;
            }

            float radiusSq = _config.ProductionSoundRadiusTiles * _config.ProductionSoundRadiusTiles;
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
                if (dx * dx + dz * dz > radiusSq)
                {
                    continue;
                }

                BuildingStatus status = BuildingStatusModel.Describe(city, content, building);
                if (BuildingDecor.IsWorking(city, content, building, status))
                {
                    _candidates.Add(soundId);
                }
            }

            if (_candidates.Count == 0)
            {
                return;
            }

            int index = _nextIndex % _candidates.Count;
            _nextIndex = index + 1;
            _lastPlayedAt = nowSeconds;
            _playSound(_candidates[index]);
        }
    }
}
