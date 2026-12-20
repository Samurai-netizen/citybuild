#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Presentation.City
{
    /// <summary>
    /// Cloud banks over undiscovered land. Survey stakes and a translucent fringe trace the frontier.
    /// The hidden terrain stays independent of moving wisps. Only a change to the open mask starts a reveal.
    /// </summary>
    public sealed class MistView
    {
        /// <summary>How long, in real seconds, an opened area's mist takes to lift.</summary>
        public const float RevealSeconds = 1.5f;

        /// <summary>The name of an edge tile's survey stake, a child of its mist object.</summary>
        public const string StakeName = "Survey stake";

        /// <summary>How high, in world units, a lifting puff rises by the end of the reveal.</summary>
        private const float RevealRise = 0.6f;

        /// <summary>The colour of a placeholder puff while the mist model is missing.</summary>
        private static readonly Color PuffTint = new Color(0.59f, 0.70f, 0.79f);

        /// <summary>The colour of a placeholder survey stake while its model is missing.</summary>
        private static readonly Color StakeTint = new Color(0.75f, 0.15f, 0.12f);

        /// <summary>The grid the mist covers.</summary>
        private readonly CityGrid _grid;

        /// <summary>The mist object of each tile, row by row; null where there is none (open, or lifted).</summary>
        private readonly GameObject?[] _tiles;

        /// <summary>Distance in tiles from the open frontier, row by row.</summary>
        private readonly int[] _depth;

        /// <summary>Surveyed tiles with elapsed wave time and staggered start delay.</summary>
        private readonly List<(int Index, float Seconds, float Delay)> _revealing = new List<(int Index, float Seconds, float Delay)>();

        /// <summary>Selected moving shoulders, with their original scale and altitude, indexed by tile.</summary>
        private readonly (Transform? Bank, Transform? Wisp, Vector3 Scale, float Phase)[] _motion;

        /// <summary>Elapsed display time. Ordinary city updates leave it alone.</summary>
        private double _time;

        /// <summary>Shared floor, fallback stake, model tint and translucent fringe materials.</summary>
        private readonly Material?[] _materials = new Material?[6];

        /// <summary>Backdrop outside all playable cells, including after the last survey.</summary>
        private CloudHorizon? _horizon;

        /// <summary>Only the fourth row and beyond hide the underlying meshes completely.</summary>
        public bool ConcealsTerrain(GridCoordinate tile) => HasMistAt(tile) && _depth[Index(tile.X, tile.Y)] >= 4;

        /// <summary>Which tiles were open at the last <see cref="Show"/>, row by row; null before the first.</summary>
        private bool[]? _open;

        /// <summary>The open tiles of the next <see cref="Show"/>, swapped with <see cref="_open"/> when the land changed, so a call allocates nothing.</summary>
        private bool[] _scratchOpen;

        /// <summary>Creates an empty mist under a new object called <c>Mist</c>, a child of <paramref name="parent"/>.</summary>
        /// <param name="grid">The grid the mist covers.</param>
        /// <param name="parent">The transform the mist hangs under.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public MistView(CityGrid grid, Transform parent)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            Root = new GameObject("Mist");
            Root.transform.SetParent(parent, false);
            _tiles = new GameObject?[grid.Width * grid.Height];
            _depth = new int[grid.Width * grid.Height];
            _motion = new (Transform?, Transform?, Vector3, float)[_tiles.Length];
            _scratchOpen = new bool[grid.Width * grid.Height];
        }

        /// <summary>The object that holds every tile's mist.</summary>
        public GameObject Root { get; }

        /// <summary>How many tiles have mist now (closed land), not counting mist that is lifting.</summary>
        public int MistTileCount { get; private set; }

        /// <summary>How many tiles' mist is lifting now.</summary>
        public int RevealingTileCount => _revealing.Count;

        /// <summary>Whether the tile has mist now (closed land); false for open land, lifting mist and tiles outside the grid.</summary>
        /// <param name="tile">The tile.</param>
        /// <returns>Whether it has mist.</returns>
        public bool HasMistAt(GridCoordinate tile)
        {
            return _grid.Contains(tile) && _open != null && !_open[Index(tile.X, tile.Y)];
        }

        /// <summary>Whether the tile has edge mist: it is closed and beside open land.</summary>
        /// <param name="tile">The tile.</param>
        /// <returns>Whether it is the edge.</returns>
        public bool IsEdgeAt(GridCoordinate tile)
        {
            return HasMistAt(tile) && _depth[Index(tile.X, tile.Y)] == 1;
        }

        /// <summary>
        /// Makes the mist match the open land of <paramref name="city"/>: the first time, mist on every closed tile; later, the mist of tiles
        /// that opened starts to lift, and tiles whose edge changed are rebuilt. Land that did not change touches nothing and allocates nothing.
        /// </summary>
        /// <param name="city">The displayed city.</param>
        /// <param name="content">The content with the map; without one every tile is open and there is no mist.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <returns>True on first display or when the set of open tiles changed.</returns>
        public bool Show(CityState city, GameContent content)
        {
            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            bool first = _open == null;
            bool[] open = _scratchOpen;
            bool changed = first;
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    int index = Index(x, y);
                    open[index] = content.Map == null || CityQueries.IsLandOpen(city, content, x, y);
                    changed |= !first && open[index] != _open![index];
                }
            }

            if (!changed)
            {
                return false;
            }

            bool[]? before = _open;
            _open = open;
            _scratchOpen = before ?? new bool[_tiles.Length];
            // A corrected snapshot can reclaim a tile before the previous wave finishes.
            for (int i = _revealing.Count - 1; i >= 0; i--)
            {
                int index = _revealing[i].Index;
                if (!open[index])
                {
                    _revealing.RemoveAt(i);
                    Transform tile = _tiles[index]!.transform;
                    tile.GetChild(0).gameObject.SetActive(true);
                    tile.localScale = Vector3.one;
                    tile.localPosition = _grid.ToWorldCenter(new GridCoordinate(index % _grid.Width, index / _grid.Width));
                }
            }

            MistTileCount = 0;
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    int index = Index(x, y);
                    if (open[index])
                    {
                        if (before != null && !before[index] && _tiles[index] != null)
                        {
                            _revealing.Add((index, 0f, (FrontierDistance(x, y, before) - 1) * 0.1f * RevealSeconds));
                        }

                        continue;
                    }

                    MistTileCount++;
                    int depth = FrontierDistance(x, y, open);
                    if (_tiles[index] == null || _depth[index] != depth)
                    {
                        BuildTile(x, y, depth);
                    }
                }
            }

            if (first && content.Map != null)
            {
                _materials[PuffSlot] ??= PlaceholderArt.CreateMaterial(PuffTint);
                _materials[BankSlot] ??= CloudMaterial();
                _horizon = new CloudHorizon(_grid, Root.transform.parent, _materials[PuffSlot]!, _materials[BankSlot]!);
            }

            AnimateBanks(0f);
            return true;
        }

        /// <summary>Distance to the nearest discovered tile, capped at six for wave timing and bank depth.</summary>
        private int FrontierDistance(int x, int y, bool[] before)
        {
            int distance = 6;
            for (int i = 0; i < before.Length; i++)
            {
                if (before[i])
                {
                    distance = Math.Min(distance, Math.Abs(i % _grid.Width - x) + Math.Abs(i / _grid.Width - y));
                }
            }

            return distance;
        }

        /// <summary>Moves the lifting mist on by <paramref name="deltaSeconds"/>; mist that has lifted for <see cref="RevealSeconds"/> is destroyed. Allocates nothing.</summary>
        /// <param name="deltaSeconds">The real seconds since the last tick; a value that is not positive does nothing.</param>
        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds > 0f))
            {
                return;
            }

            AnimateBanks(deltaSeconds);
            LiftTiles(deltaSeconds);
        }

        /// <summary>Oscillate selected crowns and their smaller veils at independent phases.</summary>
        private void AnimateBanks(float deltaSeconds)
        {
            _time += deltaSeconds;
            foreach (var part in _motion)
            {
                if (part.Wisp == null)
                {
                    continue;
                }

                float phase = (float)((_time * (0.25 + 0.025 * part.Phase) + part.Phase) % (2 * Math.PI));
                float swell = Mathf.Sin(phase);
                part.Bank!.localScale = new Vector3(part.Scale.x, part.Scale.y * (1f + 0.085f * swell), part.Scale.z);
                part.Wisp.localPosition = new Vector3(0.36f * Mathf.Cos(phase), 0.34f + 0.045f * swell, 0.39f + 0.12f * swell);
            }
        }

        /// <summary>Disperse newly surveyed banks in order of distance from the frontier.</summary>
        private void LiftTiles(float deltaSeconds)
        {
            for (int i = _revealing.Count - 1; i >= 0; i--)
            {
                (int index, float seconds, float delay) = _revealing[i];
                GameObject? tile = _tiles[index];
                // Disperse the cloud alone, without lifting a square of its ground veil into the air.
                if (tile != null && seconds <= delay && seconds + deltaSeconds > delay)
                {
                    tile.transform.GetChild(0).gameObject.SetActive(false);
                }

                seconds += deltaSeconds;
                if (tile == null || seconds >= RevealSeconds)
                {
                    PlaceholderArt.Destroy(tile);
                    _tiles[index] = null;
                    _motion[index] = default;
                    _revealing.RemoveAt(i);
                    continue;
                }

                _revealing[i] = (index, seconds, delay);
                float left = Mathf.SmoothStep(1f, 0f, (seconds - delay) / (RevealSeconds - delay));
                tile.transform.localScale = new Vector3(left, left, left);
                Vector3 position = tile.transform.localPosition;
                tile.transform.localPosition = new Vector3(position.x, RevealRise * (1f - left), position.z);
            }
        }

        /// <summary>Destroys every object and material the view made.</summary>
        public void Destroy()
        {
            _horizon?.Destroy();
            PlaceholderArt.Destroy(Root);
            foreach (Material? material in _materials)
            {
                PlaceholderArt.Destroy(material);
            }

            _revealing.Clear();
        }

        /// <summary>The row-by-row index of a tile.</summary>
        private int Index(int x, int y) => (y * _grid.Width) + x;

        /// <summary>Whether the tile is inside the grid and open at the last <see cref="Show"/>.</summary>
        private bool IsOpen(int x, int y)
        {
            return x >= 0 && y >= 0 && x < _grid.Width && y < _grid.Height && _open![Index(x, y)];
        }

        /// <summary>The ground veil is translucent only at the frontier and independent of moving shoulders.</summary>
        private void BuildTile(int x, int y, int depth)
        {
            bool edge = depth == 1;
            int index = Index(x, y);
            PlaceholderArt.Destroy(_tiles[index]);
            var tile = new GameObject("Mist " + new GridCoordinate(x, y));
            tile.transform.SetParent(Root.transform, false);
            tile.transform.localPosition = _grid.ToWorldCenter(new GridCoordinate(x, y));
            // The first child stays on the ground during the reveal.
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Cloud floor";
            PlaceholderArt.Destroy(floor.GetComponent<Collider>());
            floor.transform.SetParent(tile.transform, false);
            floor.transform.localScale = new Vector3(CityGrid.TileSize, 0.08f, CityGrid.TileSize);
            floor.GetComponent<Renderer>().sharedMaterial = depth < 4
                ? (_materials[FringeSlot + depth - 1] ??= PlaceholderArt.CreateTranslucentMaterial(PuffTint, depth * 0.14f))
                : (_materials[PuffSlot] ??= PlaceholderArt.CreateMaterial(PuffTint));

            uint hash = GroundVariants.Hash(x, y);
            string family = edge || (depth == 2 && (hash & 1) == 0) ? "edge" : "bank";
            string path = $"Models/common/cloud_{family}_{1 + hash % 6}";
            // The six interior silhouettes are wider and overlap. Normalise all crests to the same low range.
            // Seed each shoulder independently. Tangential drift and overlap break the rectangular silhouette.
            float jitter = ((hash >> 3) & 255) / 255f;
            float width = depth switch
            {
                1 => 0.36f + 0.24f * jitter,
                2 => 0.55f + 0.37f * jitter,
                3 => 0.85f + 0.36f * jitter,
                _ => 1.18f + 0.32f * jitter,
            };
            float spread = depth < 4 ? 0.72f : 0.40f;
            Vector3 spot = new Vector3((((hash >> 16) & 255) / 255f - 0.5f) * spread, 0.035f,
                ((hash >> 24) / 255f - 0.5f) * spread);
            Transform bank = AddPart(tile.transform, "Bank", path, spot, hash % 359, PuffSlot);
            float height = 0.275f + ((hash >> 12) & 15u) * 0.006f;
            float importedHeight = bank.GetComponentInChildren<Renderer>().bounds.size.y;
            bank.localScale = Vector3.Scale(bank.localScale, new Vector3(width, height / importedHeight, width * 0.94f));
            _motion[index] = default;
            if (edge)
            {
                float dx = IsOpen(x + 1, y) ? 1f : IsOpen(x - 1, y) ? -1f : 0f;
                float dz = IsOpen(x, y + 1) ? 1f : IsOpen(x, y - 1) ? -1f : 0f;
                AddPart(tile.transform, StakeName, GroundLooks.SurveyStakePath, new Vector3(dx * 0.43f, 0.07f, dz * 0.43f), 0f, StakeSlot);
            }

            if ((hash & 3u) == 0 || (depth == 3 && (hash & 1u) != 0))
            {
                string wispPath = $"Models/common/cloud_wisp_{1 + ((hash >> 6) & 3u)}";
                Transform wisp = AddPart(tile.transform, "Wisp", wispPath, Vector3.zero, hash % 45, PuffSlot);
                wisp.localScale *= edge ? 0.58f : 0.94f;
                _motion[index] = (bank, wisp, bank.localScale, (hash >> 16) * 0.000096f);
            }

            _tiles[index] = tile;
            _depth[index] = depth;
        }

        /// <summary>The slot of <see cref="_materials"/> that holds the placeholder puff's colour.</summary>
        private const int PuffSlot = 0;

        /// <summary>The slot of <see cref="_materials"/> that holds the placeholder stake's colour.</summary>
        private const int StakeSlot = 1;

        /// <summary>One shared tint keeps sunlit white crests below clipping without changing the town palette.</summary>
        private const int BankSlot = 2;

        /// <summary>First of three translucent ground veil materials.</summary>
        private const int FringeSlot = 3;

        /// <summary>Share the model tint with the horizon, even when loading a fully surveyed save.</summary>
        private static Material CloudMaterial()
        {
            GameObject? bank = Resources.Load<GameObject>("Models/common/cloud_bank_1");
            return bank == null ? PlaceholderArt.CreateMaterial(PuffTint)
                : new Material(bank.GetComponentInChildren<Renderer>().sharedMaterial) { color = new Color(0.78f, 0.85f, 0.91f) };
        }

        /// <summary>Adds one model (or its placeholder box) under a mist tile at a spot and a turn about the vertical axis.</summary>
        private Transform AddPart(Transform tile, string name, string path, Vector3 spot, float turn, int placeholderSlot)
        {
            GameObject? model = Resources.Load<GameObject>(path);
            GameObject part;
            if (model != null)
            {
                part = Object.Instantiate(model, tile, false);
                if (placeholderSlot == PuffSlot)
                {
                    Renderer renderer = part.GetComponentInChildren<Renderer>();
                    renderer.sharedMaterial = _materials[BankSlot] ??= CloudMaterial();
                }

                part.transform.localRotation = Quaternion.Euler(0f, turn, 0f) * part.transform.localRotation;
            }
            else
            {
                part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                PlaceholderArt.Destroy(part.GetComponent<Collider>());
                part.transform.SetParent(tile, false);
                part.transform.localScale = placeholderSlot == StakeSlot ? new Vector3(0.05f, 0.25f, 0.05f) : new Vector3(0.5f, 0.2f, 0.5f);
                part.GetComponent<Renderer>().sharedMaterial = _materials[placeholderSlot] ??=
                    PlaceholderArt.CreateMaterial(placeholderSlot == StakeSlot ? StakeTint : PuffTint);
            }

            part.name = name;
            part.transform.localPosition = spot;
            return part.transform;
        }
    }
}
