#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using UnityEngine;
using Object = UnityEngine.Object;
using Terrain = CityBuilder.Simulation.Content.Terrain;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Renders pooled ambient townsfolk, animals (from the five accepted <c>AR-M1-08</c> FBX models with <see cref="MotionRig"/> walk cycles),
    /// and lightweight circling birds overhead (M1-08 part C). Strictly governed by <see cref="FrameBudgetGovernor"/> and allocates nothing in
    /// <see cref="Tick"/>.
    /// </summary>
    public sealed class AmbientLifeView
    {
        /// <summary>One pooled ambient figure instance.</summary>
        private sealed class FigureSlot
        {
            /// <summary>Root GameObject placed in the scene.</summary>
            public GameObject Root = null!;

            /// <summary>Optional <see cref="MotionRig"/> for ground figures.</summary>
            public MotionRig? Rig;

            /// <summary>Optional left wing transform for procedural birds.</summary>
            public Transform? LeftWing;

            /// <summary>Optional right wing transform for procedural birds.</summary>
            public Transform? RightWing;

            /// <summary>Figure kind instantiated in this slot.</summary>
            public AmbientFigureKind Kind;

            /// <summary>Anchor position in tile coordinates.</summary>
            public float AnchorX;

            /// <summary>Anchor position in tile coordinates.</summary>
            public float AnchorZ;

            /// <summary>Placement identity, independent of the current list order and the advancing random sequence.</summary>
            public int Seed;

            /// <summary>World position at the start of this walking leg, in parent space.</summary>
            public Vector3 Departure;

            /// <summary>Local destination of this walking leg.</summary>
            public Vector3 Destination;

            /// <summary>Elapsed fraction of this walking leg.</summary>
            public float Progress;

            /// <summary>Time for the current walk, including acceleration and braking.</summary>
            public float Duration;

            /// <summary>Facing direction for the model's negative Z forward axis.</summary>
            public Quaternion Heading;

            /// <summary>Remaining idle pause duration in seconds.</summary>
            public float PauseTimer;

            /// <summary>Deterministic phase/PRNG state for this slot.</summary>
            public uint Rng;

            /// <summary>Flight ellipse radii in tiles along the map axes.</summary>
            public Vector2 OrbitRadii;

            /// <summary>Flight height in world units for birds.</summary>
            public float OrbitHeight;

            /// <summary>Current orbit angle in radians for birds.</summary>
            public float OrbitAngle;

            /// <summary>Whether this slot is currently active inside the budget cap.</summary>
            public bool Active;

        }

        /// <summary>Life tuning configuration.</summary>
        private readonly LifeConfig _config;

        /// <summary>Grid dimensions used for bounds checking.</summary>
        private readonly CityGrid _grid;

        /// <summary>Frame-budget governor throttling active ambient figures.</summary>
        private readonly FrameBudgetGovernor _governor;

        /// <summary>Deterministic ambient figure planner.</summary>
        private readonly AmbientPlanner _planner;

        /// <summary>Root object holding all ambient figures.</summary>
        private readonly GameObject _root;

        /// <summary>Cached model prefabs indexed by <see cref="AmbientFigureKind"/>.</summary>
        private readonly GameObject?[] _prefabs = new GameObject?[6];

        /// <summary>Shared material created for procedural birds; destroyed in <see cref="Destroy"/>.</summary>
        private readonly Material _birdMaterial;

        /// <summary>Active pooled slots matching the latest plan.</summary>
        private readonly List<FigureSlot> _slots = new List<FigureSlot>();

        /// <summary>Last city shown, for water avoidance during wandering.</summary>
        private CityState? _city;

        /// <summary>Last content shown, for terrain/open-land avoidance during wandering.</summary>
        private GameContent? _content;

        /// <summary>Last applied cap from <see cref="FrameBudgetGovernor"/>.</summary>
        private int _appliedCap = -1;

        /// <summary>Total elapsed animation time in seconds.</summary>
        private float _time;

        /// <summary>Whether <see cref="Destroy"/> has run.</summary>
        private bool _destroyed;

        /// <summary>Creates the ambient life view under <paramref name="parent"/>.</summary>
        /// <param name="grid">City grid dimensions.</param>
        /// <param name="parent">Parent transform hosting the <c>AmbientLife</c> root.</param>
        /// <param name="config">Optional life configuration.</param>
        public AmbientLifeView(CityGrid grid, Transform parent, LifeConfig? config = null)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            _config = config ?? LifeConfig.Default;
            _governor = new FrameBudgetGovernor(_config);
            _planner = new AmbientPlanner(_config);

            _root = new GameObject("AmbientLife");
            _root.transform.SetParent(parent, false);
            _birdMaterial = PlaceholderArt.CreateMaterial(new Color(0.28f, 0.25f, 0.22f));

            for (int i = 0; i < 5; i++)
            {
                AmbientFigureKind kind = (AmbientFigureKind)i;
                string? path = AmbientModelPaths.For(kind);
                if (path != null)
                {
                    _prefabs[i] = Resources.Load<GameObject>(path);
                }
            }
        }

        /// <summary>Current effective ambient cap from the frame-budget governor.</summary>
        public int CurrentCap => _governor.CurrentCap;

        /// <summary>Updates ambient placements from the latest city snapshot.</summary>
        /// <param name="city">Displayed city state (read-only).</param>
        /// <param name="content">Game content carrying map/open-land rules.</param>
        public void Show(CityState city, GameContent? content)
        {
            if (_destroyed)
            {
                return;
            }

            _city = city;
            _content = content;
            IReadOnlyList<AmbientPlacement> plan = _planner.Plan(city, content, _grid.Width, _grid.Height, _config.MaxAmbientFigures);
            MatchSlots(plan);
            ApplyCap(_governor.CurrentCap);
            _appliedCap = _governor.CurrentCap;
        }

        /// <summary>Advances all active ambient figures and updates the frame-budget governor. Allocates nothing.</summary>
        /// <param name="deltaSeconds">Frame duration in seconds.</param>
        public void Tick(float deltaSeconds)
        {
            if (_destroyed || deltaSeconds <= 0f)
            {
                return;
            }

            _time += deltaSeconds;
            _governor.RecordFrame(deltaSeconds);
            int cap = _governor.CurrentCap;
            if (cap != _appliedCap)
            {
                _appliedCap = cap;
                ApplyCap(cap);
            }

            for (int i = 0; i < _slots.Count; i++)
            {
                FigureSlot slot = _slots[i];
                if (!slot.Active)
                {
                    continue;
                }

                if (slot.Kind == AmbientFigureKind.Bird)
                {
                    TickBird(slot, deltaSeconds);
                }
                else
                {
                    TickGroundFigure(slot, deltaSeconds);
                }
            }
        }

        /// <summary>Destroys all ambient GameObjects and shared procedural materials. Safe to call twice.</summary>
        public void Destroy()
        {
            if (_destroyed)
            {
                return;
            }

            _destroyed = true;
            _slots.Clear();
            PlaceholderArt.Destroy(_root);
            PlaceholderArt.Destroy(_birdMaterial);
        }

        /// <summary>Reuse matching figures even when another building disappears or changes the plan order.
        /// The matched prefix stays in budget priority order. Only the unmatched tail is retired.</summary>
        private void MatchSlots(IReadOnlyList<AmbientPlacement> plan)
        {
            for (int i = 0; i < plan.Count; i++)
            {
                AmbientPlacement placement = plan[i];
                int found = i;
                while (found < _slots.Count)
                {
                    FigureSlot slot = _slots[found];
                    if (slot.Kind == placement.Kind && slot.Seed == placement.Seed &&
                        slot.AnchorX == placement.AnchorX && slot.AnchorZ == placement.AnchorZ)
                    {
                        break;
                    }

                    found++;
                }

                if (found == _slots.Count)
                {
                    _slots.Insert(i, CreateSlot(placement, i));
                }
                else if (found != i)
                {
                    FigureSlot match = _slots[found];
                    _slots[found] = _slots[i];
                    _slots[i] = match;
                }
            }

            while (_slots.Count > plan.Count)
            {
                int last = _slots.Count - 1;
                _slots[last].Root.SetActive(false);
                PlaceholderArt.Destroy(_slots[last].Root);
                _slots.RemoveAt(last);
            }
        }

        /// <summary>Instantiates one ambient figure slot from a model prefab or procedural bird.</summary>
        private FigureSlot CreateSlot(AmbientPlacement p, int index)
        {
            int salt = p.Kind == AmbientFigureKind.Bird ? 0 : index * 7919;
            uint rng = (uint)(p.Seed ^ salt ^ 0x51A7F3Du);
            if (rng == 0u)
            {
                rng = 1u;
            }

            var slot = new FigureSlot
            {
                Kind = p.Kind,
                AnchorX = p.AnchorX,
                AnchorZ = p.AnchorZ,
                Seed = p.Seed,
                PauseTimer = 0.2f + NextUnit(ref rng) * 2.3f,
                OrbitHeight = 3.2f + NextUnit(ref rng) * 1.1f,
                OrbitAngle = NextUnit(ref rng) * Mathf.PI * 2f,
                Rng = rng,
                Active = true,
            };

            var root = new GameObject("Ambient_" + p.Kind + "_" + index);
            root.transform.SetParent(_root.transform, false);
            slot.Root = root;

            if (p.Kind == AmbientFigureKind.Bird)
            {
                // Leave wing clearance at the closest edge, even on a narrow map.
                float reach = 0.88f + NextUnit(ref rng) * 0.12f;
                slot.OrbitRadii = new Vector2(
                    Mathf.Max(0.01f, Mathf.Min(p.AnchorX, _grid.Width - p.AnchorX) - 0.21f),
                    Mathf.Max(0.01f, Mathf.Min(p.AnchorZ, _grid.Height - p.AnchorZ) - 0.21f)) * reach;
                slot.LeftWing = CreateWing("WingL", root.transform, -0.09f, -1f);
                slot.RightWing = CreateWing("WingR", root.transform, 0.09f, 1f);
                TickBird(slot, 0f);
            }
            else
            {
                GameObject? prefab = _prefabs[(int)p.Kind];
                if (prefab != null)
                {
                    GameObject body = Object.Instantiate(prefab, root.transform, false);
                    body.name = "Body";
                    slot.Rig = MotionRig.Find(body.transform);
                }
                else
                {
                    GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    PlaceholderArt.Destroy(fallback.GetComponent<Collider>());
                    fallback.name = "Body";
                    fallback.transform.SetParent(root.transform, false);
                    fallback.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
                    fallback.transform.localPosition = new Vector3(0f, 0.08f, 0f);
                }

                root.transform.localPosition = new Vector3(p.AnchorX * CityGrid.TileSize, 0f, p.AnchorZ * CityGrid.TileSize);
            }

            return slot;
        }

        /// <summary>Builds one flat flapping wing quad for a procedural bird.</summary>
        private Transform CreateWing(string name, Transform parent, float offsetX, float side)
        {
            GameObject wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            PlaceholderArt.Destroy(wing.GetComponent<Collider>());
            wing.name = name;
            wing.transform.SetParent(parent, false);
            wing.transform.localScale = new Vector3(0.18f, 0.015f, 0.07f);
            wing.transform.localPosition = new Vector3(offsetX, 0f, 0f);
            wing.transform.localRotation = Quaternion.Euler(0f, side * -15f, 0f);
            wing.GetComponent<Renderer>().sharedMaterial = _birdMaterial;
            return wing.transform;
        }

        /// <summary>Activates at most <paramref name="cap"/> pooled slots without destroying or allocating anything.</summary>
        private void ApplyCap(int cap)
        {
            int limit = Math.Min(Math.Max(0, cap), _config.MaxAmbientFigures);
            for (int i = 0; i < _slots.Count; i++)
            {
                bool shouldBeActive = i < limit;
                FigureSlot slot = _slots[i];
                if (slot.Active != shouldBeActive)
                {
                    slot.Active = shouldBeActive;
                    slot.Root.SetActive(shouldBeActive);
                }
            }
        }

        /// <summary>Advances one circling bird overhead.</summary>
        private void TickBird(FigureSlot slot, float deltaSeconds)
        {
            // The tangent length converts tile speed to radians. Limit turns on tiny maps.
            Vector2 radii = slot.OrbitRadii;
            var tangent = new Vector2(-Mathf.Sin(slot.OrbitAngle) * radii.x, Mathf.Cos(slot.OrbitAngle) * radii.y);
            float angularSpeed = _config.BirdSpeedTilesPerSec / Mathf.Max(1f, tangent.magnitude);
            slot.OrbitAngle = Mathf.Repeat(slot.OrbitAngle + angularSpeed * deltaSeconds, Mathf.PI * 2f);

            float cos = Mathf.Cos(slot.OrbitAngle);
            float sin = Mathf.Sin(slot.OrbitAngle);
            float x = slot.AnchorX + cos * radii.x;
            float z = slot.AnchorZ + sin * radii.y;
            float bob = Mathf.Sin(_time * 1.4f + slot.OrbitAngle) * 0.08f;
            float dx = -sin * radii.x;
            float dz = cos * radii.y;
            slot.Root.transform.localPosition = new Vector3(x * CityGrid.TileSize, slot.OrbitHeight + bob, z * CityGrid.TileSize);
            slot.Root.transform.localRotation = Quaternion.Euler(0f, Mathf.Atan2(dx, dz) * Mathf.Rad2Deg, 0f);

            // Interleave flapping with long glides, staggered by orbit.
            float effort = Mathf.SmoothStep(0f, 1f, 0.45f + 0.65f * Mathf.Sin(_time * 0.72f + slot.OrbitAngle));
            float flap = Mathf.Lerp(6f, Mathf.Sin(_time * 7.5f + slot.OrbitAngle * 2f) * 28f, effort);
            if (slot.LeftWing != null)
            {
                slot.LeftWing.localRotation = Quaternion.Euler(0f, 15f, flap);
            }

            if (slot.RightWing != null)
            {
                slot.RightWing.localRotation = Quaternion.Euler(0f, -15f, -flap);
            }
        }

        /// <summary>Advances one wandering ground figure (villager or animal) and drives its <see cref="MotionRig"/>.</summary>
        private void TickGroundFigure(FigureSlot slot, float deltaSeconds)
        {
            if (slot.PauseTimer > 0f)
            {
                slot.PauseTimer -= deltaSeconds;
                if (slot.PauseTimer > 0f)
                {
                    return;
                }

                if (!BeginWalk(slot))
                {
                    slot.PauseTimer = 1f;
                    return;
                }
            }

            Transform body = slot.Root.transform;
            body.localRotation = Quaternion.RotateTowards(body.localRotation, slot.Heading, 165f * deltaSeconds);
            if (Quaternion.Angle(body.localRotation, slot.Heading) > 5f)
            {
                return;
            }

            // SmoothStep starts and ends at zero velocity. Its derivative drives the stride
            // so the feet ease to rest without rewinding the rig between destinations.
            slot.Progress = Mathf.Min(1f, slot.Progress + deltaSeconds / slot.Duration);
            float t = slot.Progress;
            body.localPosition = Vector3.Lerp(slot.Departure, slot.Destination, Mathf.SmoothStep(0f, 1f, t));
            slot.Rig?.Advance(deltaSeconds, 4f * t * (1f - t));
            if (t >= 1f)
            {
                slot.PauseTimer = 0.8f + NextUnit(ref slot.Rng) * 2.6f;
            }
        }

        /// <summary>Pick a reachable destination with enough room for several steps, or retry after a pause.</summary>
        private bool BeginWalk(FigureSlot slot)
        {
            bool villager = slot.Kind == AmbientFigureKind.Villager || slot.Kind == AmbientFigureKind.VillagerB;
            float speed = villager ? _config.VillagerSpeedTilesPerSec : _config.AnimalSpeedTilesPerSec;
            float radius = _config.WanderRadiusTiles;
            if (speed <= 0f || radius <= 0f)
            {
                return false;
            }

            slot.Departure = slot.Root.transform.localPosition;
            for (int attempt = 0; attempt < 10; attempt++)
            {
                float angle = NextUnit(ref slot.Rng) * Mathf.PI * 2f;
                float dist = (0.35f + 0.65f * NextUnit(ref slot.Rng)) * radius;
                float cx = slot.AnchorX + Mathf.Cos(angle) * dist;
                float cz = slot.AnchorZ + Mathf.Sin(angle) * dist;
                Vector3 target = new Vector3(cx, 0f, cz) * CityGrid.TileSize;
                Vector3 offset = target - slot.Departure;
                float length = offset.magnitude / CityGrid.TileSize;
                if (length < Mathf.Min(radius * 0.4f, 1f) || !CanCross(slot.Departure, target, length))
                {
                    continue;
                }

                slot.Destination = target;
                slot.Heading = Quaternion.LookRotation(-offset);
                slot.Progress = 0f;
                slot.Duration = Mathf.Max(1.6f, 1.5f * length / speed);
                return true;
            }

            return false;
        }

        /// <summary>Check the short stroll at quarter-tile intervals, including the destination.</summary>
        private bool CanCross(Vector3 from, Vector3 to, float length)
        {
            int steps = Mathf.CeilToInt(length * 4f);
            for (int i = 1; i <= steps; i++)
            {
                Vector3 point = Vector3.Lerp(from, to, (float)i / steps) / CityGrid.TileSize;
                if (!IsWalkable(Mathf.FloorToInt(point.x), Mathf.FloorToInt(point.z)))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Returns true when (<paramref name="x"/>, <paramref name="y"/>) is inside the grid, open, and not water.</summary>
        private bool IsWalkable(int x, int y)
        {
            if (x < 0 || y < 0 || x >= _grid.Width || y >= _grid.Height)
            {
                return false;
            }

            if (_city != null && _content != null)
            {
                if (!CityQueries.IsLandOpen(_city, _content, x, y))
                {
                    return false;
                }

                if (_content.Map != null && _content.Map.TerrainAt(x, y) == Terrain.Water)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Deterministic xorshift32 unit float in [0, 1).</summary>
        private static float NextUnit(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0x00FFFFFFu) / 16777216f;
        }
    }
}
