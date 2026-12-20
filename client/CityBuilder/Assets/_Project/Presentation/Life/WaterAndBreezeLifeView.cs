#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Moments;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using UnityEngine;
using Terrain = CityBuilder.Simulation.Content.Terrain;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Adds subtle water shimmer strips on open river tiles and occasional drifting leaf puffs via <see cref="BillboardFxPool"/>
    /// (M1-08 part C). Pooled and zero-allocation in <see cref="Tick"/>; display only.
    /// </summary>
    public sealed class WaterAndBreezeLifeView
    {
        /// <summary>Maximum pooled shimmer strips active across water tiles.</summary>
        private const int MaxGlints = 12;

        /// <summary>Height slightly above the river surface (<c>-0.05</c>) to avoid z-fighting.</summary>
        private const float GlintHeight = -0.042f;

        /// <summary>Seconds between gentle drifting leaf puffs.</summary>
        private const float LeafIntervalSeconds = 4.5f;

        /// <summary>Root object holding pooled water glints.</summary>
        private readonly GameObject _root;

        /// <summary>Shared translucent glint material destroyed in <see cref="Destroy"/>.</summary>
        private readonly Material _glintMaterial;

        /// <summary>Pooled shimmer strip transforms.</summary>
        private readonly Transform[] _glints = new Transform[MaxGlints];

        /// <summary>Cached world positions of up to <see cref="MaxGlints"/> open water tiles.</summary>
        private readonly List<Vector3> _waterCenters = new List<Vector3>(MaxGlints);

        /// <summary>Cached world positions of a few open grass/forest tiles for drifting leaves.</summary>
        private readonly List<Vector3> _breezeOrigins = new List<Vector3>(16);

        /// <summary>City grid for coordinate conversion.</summary>
        private readonly CityGrid _grid;

        /// <summary>Number of active shimmer strips.</summary>
        private int _activeGlints;

        /// <summary>Elapsed animation time in seconds.</summary>
        private float _time;

        /// <summary>Countdown until the next ambient leaf puff.</summary>
        private float _leafTimer = 2.0f;

        /// <summary>Cursor rotating through cached breeze origins.</summary>
        private int _breezeCursor;

        /// <summary>Whether <see cref="Destroy"/> has run.</summary>
        private bool _destroyed;

        /// <summary>Creates the water shimmer and breeze view under <paramref name="parent"/>.</summary>
        /// <param name="grid">City grid dimensions.</param>
        /// <param name="parent">Parent transform hosting the <c>WaterLife</c> root.</param>
        public WaterAndBreezeLifeView(CityGrid grid, Transform parent)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            _root = new GameObject("WaterLife");
            _root.transform.SetParent(parent, false);
            _glintMaterial = PlaceholderArt.CreateMaterial(new Color(0.86f, 0.94f, 1.0f));

            for (int i = 0; i < MaxGlints; i++)
            {
                GameObject strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                PlaceholderArt.Destroy(strip.GetComponent<Collider>());
                strip.name = "Glint " + i;
                strip.transform.SetParent(_root.transform, false);
                strip.transform.localScale = new Vector3(0.26f, 0.004f, 0.045f);
                strip.GetComponent<Renderer>().sharedMaterial = _glintMaterial;
                strip.SetActive(false);
                _glints[i] = strip.transform;
            }
        }

        /// <summary>Caches open water and forest/grass tiles from <paramref name="city"/> and <paramref name="content"/>.</summary>
        /// <param name="city">Displayed city state.</param>
        /// <param name="content">Game content carrying terrain and open-land rules.</param>
        public void Show(CityState city, GameContent? content)
        {
            if (_destroyed)
            {
                return;
            }

            _waterCenters.Clear();
            _breezeOrigins.Clear();

            if (content?.Map != null)
            {
                MapDefinition map = content.Map;
                int waterStep = 0;
                int leafStep = 0;
                for (int y = 0; y < map.Height; y++)
                {
                    for (int x = 0; x < map.Width; x++)
                    {
                        if (!CityQueries.IsLandOpen(city, content, x, y))
                        {
                            continue;
                        }

                        Terrain terrain = map.TerrainAt(x, y);
                        if (terrain == Terrain.Water && _waterCenters.Count < MaxGlints)
                        {
                            if (waterStep % 2 == 0)
                            {
                                Vector3 center = _grid.ToWorldCenter(new GridCoordinate(x, y));
                                _waterCenters.Add(new Vector3(center.x, GlintHeight, center.z));
                            }

                            waterStep++;
                        }
                        else if ((terrain == Terrain.Forest || terrain == Terrain.Grass) && _breezeOrigins.Count < 16)
                        {
                            if (leafStep % 7 == 0)
                            {
                                Vector3 center = _grid.ToWorldCenter(new GridCoordinate(x, y));
                                _breezeOrigins.Add(new Vector3(center.x, 0.9f, center.z));
                            }

                            leafStep++;
                        }
                    }
                }
            }

            _activeGlints = _waterCenters.Count;
            for (int i = 0; i < MaxGlints; i++)
            {
                _glints[i].gameObject.SetActive(i < _activeGlints);
            }
        }

        /// <summary>Animates water glints and periodically emits a gentle drifting leaf puff. Allocates nothing.</summary>
        /// <param name="deltaSeconds">Frame duration in seconds.</param>
        /// <param name="fx">Optional pooled billboard FX emitter for drifting leaves.</param>
        public void Tick(float deltaSeconds, BillboardFxPool? fx)
        {
            if (_destroyed || deltaSeconds <= 0f)
            {
                return;
            }

            _time += deltaSeconds;
            for (int i = 0; i < _activeGlints; i++)
            {
                Vector3 basePos = _waterCenters[i];
                float phase = _time * (0.46f + i * 0.013f) + i * 1.15f;
                float driftX = Mathf.Sin(phase) * 0.16f;
                float driftZ = Mathf.Cos(phase * 0.5f) * 0.10f;
                // Combine two smooth ripples so the glints never reverse abruptly or pulse in lockstep.
                float pulse = 0.71f + 0.21f * Mathf.Cos(phase) + 0.08f * Mathf.Sin(phase * 1.73f);

                Transform glint = _glints[i];
                glint.localPosition = new Vector3(basePos.x + driftX, basePos.y, basePos.z + driftZ);
                glint.localScale = new Vector3(0.28f * pulse, 0.004f, 0.045f);
            }

            if (fx != null && _breezeOrigins.Count > 0)
            {
                _leafTimer -= deltaSeconds;
                if (_leafTimer <= 0f)
                {
                    _leafTimer += LeafIntervalSeconds + Mathf.Sin(_time * 0.43f);
                    Vector3 origin = _breezeOrigins[_breezeCursor % _breezeOrigins.Count];
                    _breezeCursor++;
                    fx.EmitBurst(FxTextureKind.Leaf, origin, count: 1, speed: 0.25f, gravity: 0.085f, lifeSeconds: 5.2f, size: 0.14f);
                }
            }
        }

        /// <summary>Destroys the root object and shared glint material. Safe to call twice.</summary>
        public void Destroy()
        {
            if (_destroyed)
            {
                return;
            }

            _destroyed = true;
            _waterCenters.Clear();
            _breezeOrigins.Clear();
            PlaceholderArt.Destroy(_root);
            PlaceholderArt.Destroy(_glintMaterial);
        }
    }
}
