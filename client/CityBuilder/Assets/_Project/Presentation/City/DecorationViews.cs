#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using UnityEngine;

namespace CityBuilder.Client.Presentation.City
{
    /// <summary>
    /// The town's placed decorations on the map (M1-06): one object per placed decoration on its tile, the delivered model
    /// (<c>Resources/Models/era1/deco_&lt;id&gt;</c>, AR-M1-06) or a tinted box while it is missing. <see cref="Show"/> makes the objects match the
    /// displayed city: new ones are added, gone ones removed, kept ones left alone. <see cref="CityWorld"/> owns it.
    /// </summary>
    public sealed class DecorationViews
    {
        /// <summary>The name of the object that holds the decorations.</summary>
        public const string RootName = "Decorations";

        /// <summary>The placeholder box's size: a small thing on a tile, lower than a cottage.</summary>
        private static readonly Vector3 PlaceholderSize = new Vector3(0.4f, 0.4f, 0.4f);

        /// <summary>The placeholder box's colour: a muted stone, so it reads as a placeholder.</summary>
        private static readonly Color PlaceholderColor = new Color(0.62f, 0.58f, 0.5f);

        /// <summary>The grid the decorations stand on.</summary>
        private readonly CityGrid _grid;

        /// <summary>The objects by their key (id and tile); a value tuple, so a call that changes nothing allocates nothing.</summary>
        private readonly Dictionary<(string Id, int X, int Y), GameObject> _views = new Dictionary<(string Id, int X, int Y), GameObject>();

        /// <summary>The keys seen in the current call to <see cref="Show"/>; kept to avoid a new set each call.</summary>
        private readonly HashSet<(string Id, int X, int Y)> _seen = new HashSet<(string Id, int X, int Y)>();

        /// <summary>The keys to remove in the current call; kept for the same reason.</summary>
        private readonly List<(string Id, int X, int Y)> _gone = new List<(string Id, int X, int Y)>();

        /// <summary>The placeholder material, made with the first placeholder.</summary>
        private Material? _material;

        /// <summary>Creates the view under a new object called <c>Decorations</c> that is a child of <paramref name="parent"/>.</summary>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public DecorationViews(CityGrid grid, Transform parent)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            Root = new GameObject(RootName);
            Root.transform.SetParent(parent, false);
        }

        /// <summary>The object that holds every decoration.</summary>
        public GameObject Root { get; }

        /// <summary>The number of decorations shown.</summary>
        public int Count => _views.Count;

        /// <summary>The path, under <c>Resources</c>, of a decoration's model: <c>Models/era1/deco_well</c>.</summary>
        /// <param name="decoration">The decoration's id.</param>
        public static string ModelPath(DecorationId decoration)
        {
            return BuildingLooks.ModelsFolder + "/era1/deco_" + decoration.Value;
        }

        /// <summary>Makes the objects match the city's placed decorations. Calling it again with the same city changes nothing.</summary>
        /// <param name="city">The displayed city.</param>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> is null.</exception>
        public void Show(CityState city)
        {
            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            IReadOnlyList<PlacedDecoration> placed = city.PlacedDecorations;
            _seen.Clear();
            for (int i = 0; i < placed.Count; i++)
            {
                PlacedDecoration decoration = placed[i];
                var key = (decoration.Id.Value, decoration.X, decoration.Y);
                _seen.Add(key);
                if (!_views.ContainsKey(key))
                {
                    _views.Add(key, Make(decoration));
                }
            }

            _gone.Clear();
            foreach ((string Id, int X, int Y) key in _views.Keys)
            {
                if (!_seen.Contains(key))
                {
                    _gone.Add(key);
                }
            }

            for (int i = 0; i < _gone.Count; i++)
            {
                GameObject view = _views[_gone[i]];
                _views.Remove(_gone[i]);
                view.transform.SetParent(null, false);
                PlaceholderArt.Destroy(view);
            }
        }

        /// <summary>Destroys every object and the material. Safe to call twice.</summary>
        public void Destroy()
        {
            _views.Clear();
            PlaceholderArt.Destroy(Root);
            PlaceholderArt.Destroy(_material);
            _material = null;
        }

        /// <summary>Makes one decoration's object on its tile: the model, or the placeholder box.</summary>
        private GameObject Make(PlacedDecoration decoration)
        {
            GameObject? model = Resources.Load<GameObject>(ModelPath(decoration.Id));
            GameObject view;
            if (model != null)
            {
                view = UnityEngine.Object.Instantiate(model, Root.transform, false);
            }
            else
            {
                view = new GameObject();
                view.transform.SetParent(Root.transform, false);
                _material ??= PlaceholderArt.CreateMaterial(PlaceholderColor);
                BuildingViewFactory.CreatePrimitive(
                    view.transform,
                    BuildingPart.Box(new Vector3(0f, PlaceholderSize.y / 2f, 0f), PlaceholderSize, PlaceholderColor),
                    _material);
            }

            view.name = "deco_" + decoration.Id.Value;
            view.transform.localPosition = _grid.ToWorldCenter(new GridCoordinate(decoration.X, decoration.Y));
            return view;
        }
    }
}
