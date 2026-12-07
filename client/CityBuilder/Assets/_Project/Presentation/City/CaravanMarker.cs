#nullable enable

using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using UnityEngine;

namespace CityBuilder.Client.Presentation.City
{
    /// <summary>
    /// The caravan on the map (M1-05): while the daily caravan is in town, its two wagons of AR-M1-05 (the covered wagon and the barrel cart,
    /// side by side) stand on the first free tile beside the first finished Trading Post (lowest id), trying right, below, left and above in
    /// that order. Without the covered wagon's model a cart of primitives (a covered box on four wheels) stands in. It is only a sign: it has
    /// no collider, takes no tile and calls nothing. <see cref="Destroy"/> removes everything it made.
    /// </summary>
    public sealed class CaravanMarker
    {
        /// <summary>The name of the cart's object.</summary>
        public const string RootName = "Caravan";

        /// <summary>The path, under <c>Resources</c>, of the covered wagon (AR-M1-05).</summary>
        public const string WagonPath = BuildingLooks.ModelsFolder + "/era1/caravan_wagon";

        /// <summary>The path, under <c>Resources</c>, of the open barrel cart that follows it (AR-M1-05).</summary>
        public const string SecondWagonPath = BuildingLooks.ModelsFolder + "/era1/caravan_wagon_b";

        /// <summary>The name of the covered wagon's object under the cart.</summary>
        public const string WagonName = "Wagon";

        /// <summary>The name of the barrel cart's object under the cart.</summary>
        public const string SecondWagonName = "WagonB";

        /// <summary>The sides tried in order: right, below, left, above.</summary>
        private static readonly (int X, int Y)[] Sides = { (1, 0), (0, -1), (-1, 0), (0, 1) };

        /// <summary>Where each wagon stands on the tile, across it, so both fit inside (each is about 0.37 wide and 0.8 long).</summary>
        private const float WagonOffset = 0.2f;

        /// <summary>The placeholder cart's parts in tile units, from the ground up: the bed, the cover and four wheels.</summary>
        private static readonly BuildingPart[] Parts =
        {
            BuildingPart.Box(new Vector3(0f, 0.22f, 0f), new Vector3(0.62f, 0.16f, 0.36f), new Color(0.55f, 0.36f, 0.2f)),
            BuildingPart.Box(new Vector3(0f, 0.42f, 0f), new Vector3(0.52f, 0.26f, 0.34f), new Color(0.92f, 0.86f, 0.7f)),
            BuildingPart.CylinderAlongZ(new Vector3(-0.2f, 0.11f, 0.2f), 0.22f, 0.05f, new Color(0.3f, 0.2f, 0.12f)),
            BuildingPart.CylinderAlongZ(new Vector3(0.2f, 0.11f, 0.2f), 0.22f, 0.05f, new Color(0.3f, 0.2f, 0.12f)),
            BuildingPart.CylinderAlongZ(new Vector3(-0.2f, 0.11f, -0.2f), 0.22f, 0.05f, new Color(0.3f, 0.2f, 0.12f)),
            BuildingPart.CylinderAlongZ(new Vector3(0.2f, 0.11f, -0.2f), 0.22f, 0.05f, new Color(0.3f, 0.2f, 0.12f)),
        };

        /// <summary>The grid that turns a tile into a position.</summary>
        private readonly CityGrid _grid;

        /// <summary>The object the cart goes under.</summary>
        private readonly Transform _parent;

        /// <summary>The materials of the cart's parts, one per colour, destroyed with it.</summary>
        private readonly Dictionary<Color, Material> _materials = new Dictionary<Color, Material>();

        /// <summary>The cart, made with the first caravan; null before.</summary>
        private GameObject? _cart;

        /// <summary>Makes a marker that shows nothing yet.</summary>
        /// <param name="grid">The grid that turns a tile into a position.</param>
        /// <param name="parent">The object the cart goes under.</param>
        public CaravanMarker(CityGrid grid, Transform parent)
        {
            _grid = grid;
            _parent = parent;
        }

        /// <summary>
        /// The tile the cart stands on: the first tile inside the grid and without a building beside the first finished building of the
        /// content's order building type, or null when no caravan is in town, the content has no orders or no such building is finished.
        /// </summary>
        /// <param name="city">The displayed city.</param>
        /// <param name="content">The game content (the order building type, the grid's size).</param>
        /// <param name="caravanInTown">Whether the board holds a caravan now.</param>
        public static (int X, int Y)? TileFor(CityState city, GameContent content, bool caravanInTown)
        {
            if (!caravanInTown || content.Orders == null)
            {
                return null;
            }

            Building? post = null;
            foreach (Building building in city.Buildings)
            {
                if (building.TypeId == content.Orders.Building && building.IsBuilt && (post == null || building.Id < post.Id))
                {
                    post = building;
                }
            }

            if (post == null)
            {
                return null;
            }

            foreach ((int dx, int dy) in Sides)
            {
                int x = post.X + dx;
                int y = post.Y + dy;
                bool inside = x >= 0 && y >= 0 && x < content.Rules.GridWidth && y < content.Rules.GridHeight;
                if (inside && !city.TryGetBuildingAt(x, y, out _))
                {
                    return (x, y);
                }
            }

            return null;
        }

        /// <summary>Puts the cart on <paramref name="tile"/>, or hides it for null.</summary>
        /// <param name="tile">The tile from <see cref="TileFor"/>.</param>
        public void Show((int X, int Y)? tile)
        {
            if (tile == null)
            {
                _cart?.SetActive(false);
                return;
            }

            if (_cart == null)
            {
                _cart = Make();
            }

            _cart.transform.position = _grid.ToWorldCenter(new GridCoordinate(tile.Value.X, tile.Value.Y));
            _cart.SetActive(true);
        }

        /// <summary>Removes the cart and its materials.</summary>
        public void Destroy()
        {
            PlaceholderArt.Destroy(_cart);
            _cart = null;
            foreach (Material material in _materials.Values)
            {
                PlaceholderArt.Destroy(material);
            }

            _materials.Clear();
        }

        /// <summary>Makes the cart's object under the parent: the two delivered wagons, or the placeholder parts without the covered wagon.</summary>
        private GameObject Make()
        {
            var cart = new GameObject(RootName);
            cart.transform.SetParent(_parent, false);
            GameObject? wagon = Resources.Load<GameObject>(WagonPath);
            if (wagon != null)
            {
                AddWagon(cart.transform, wagon, WagonName, -WagonOffset);
                GameObject? second = Resources.Load<GameObject>(SecondWagonPath);
                if (second != null)
                {
                    AddWagon(cart.transform, second, SecondWagonName, WagonOffset);
                }

                return cart;
            }

            foreach (BuildingPart part in Parts)
            {
                if (!_materials.TryGetValue(part.Color, out Material? material))
                {
                    material = PlaceholderArt.CreateMaterial(part.Color);
                    _materials.Add(part.Color, material);
                }

                BuildingViewFactory.CreatePrimitive(cart.transform, part, material);
            }

            return cart;
        }

        /// <summary>Puts one wagon model under the cart, <paramref name="across"/> from the tile's centre, facing the model's own way.</summary>
        private static void AddWagon(Transform cart, GameObject model, string name, float across)
        {
            GameObject wagon = Object.Instantiate(model, cart, false);
            wagon.name = name;
            wagon.transform.localPosition = new Vector3(across, 0f, 0f);
        }
    }
}
