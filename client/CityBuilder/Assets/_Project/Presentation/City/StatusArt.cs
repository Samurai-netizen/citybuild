#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;

namespace CityBuilder.Client.Presentation.City
{
    /// <summary>
    /// The pictures every building's status shares (M0-50), made once for a <see cref="CityView"/> and destroyed with it: one work strip mesh for each
    /// fill step (so showing a different progress swaps a reference and allocates nothing), one store gauge mesh for each filled segment
    /// (CR-0008 D25), the materials of the strip and the pips, an outlined tick, a one-pixel square, and one sprite for each icon texture that a bubble has shown. Everything is drawn with the render
    /// pipeline's default sprite material, so no shader is looked up by name (a lookup could be stripped from a device build). Display only.
    /// </summary>
    public sealed class StatusArt
    {
        /// <summary>How many steps the strip is drawn in; a progress is shown to the nearest lower step.</summary>
        public const int RingSteps = 32;

        /// <summary>How many separate marks show the fullness of a store.</summary>
        public const int GaugeSegments = 10;

        /// <summary>Width and half-height of the strip above a building, in tile units.</summary>
        private const float StripWidth = 0.78f, HalfHeight = 0.05f;

        /// <summary>How much space to leave between adjacent stock marks.</summary>
        private const float GaugeGap = 0.22f;

        /// <summary>World width of the existing item and worker pictures.</summary>
        public const float IconSize = 0.30f;

        /// <summary>Resolution of the outlined worker tick.</summary>
        private const int TickPixels = 64;

        /// <summary>The colour of the part of the strip that is not done yet.</summary>
        public static readonly Color TrackColor = new Color(0.05f, 0.05f, 0.07f, 0.55f);

        /// <summary>The colour of the strip while a building is built.</summary>
        public static readonly Color ConstructingColor = new Color(0.96f, 0.76f, 0.26f);

        /// <summary>The colour of the strip while a building is upgraded.</summary>
        public static readonly Color UpgradingColor = new Color(0.36f, 0.66f, 0.96f);

        /// <summary>The colour of the strip while a building produces.</summary>
        public static readonly Color ProducingColor = new Color(0.46f, 0.82f, 0.36f);

        /// <summary>The colour of the store gauge while the store is filling up (more than 75 % full).</summary>
        public static readonly Color GaugeColor = new Color(0.98f, 0.60f, 0.10f);

        /// <summary>The colour of the store gauge once a good is at its limit.</summary>
        public static readonly Color GaugeFullColor = new Color(0.88f, 0.22f, 0.18f);

        /// <summary>The colour of the bars inside the bubble of a paused building.</summary>
        public static readonly Color PauseBarColor = new Color(0.22f, 0.24f, 0.30f);

        /// <summary>The light inside a bubble, behind its icon.</summary>
        public static readonly Color BubbleFaceColor = new Color(0.98f, 0.95f, 0.86f);

        /// <summary>The colour of a worker pip.</summary>
        public static readonly Color PipColor = new Color(0.98f, 0.93f, 0.62f);

        /// <summary>The material the sprites are drawn with: the pipeline's default one, shared, never destroyed here.</summary>
        private readonly Material _spriteMaterial;

        /// <summary>The work strip meshes, one for each fill step from 0 (nothing) to <see cref="RingSteps"/> (the whole bar).</summary>
        private readonly Mesh[] _ringMeshes = new Mesh[RingSteps + 1];

        /// <summary>The store gauge meshes, one for each number of filled segments from 0 to <see cref="GaugeSegments"/>.</summary>
        private readonly Mesh[] _gaugeMeshes = new Mesh[GaugeSegments + 1];

        /// <summary>The materials made here, destroyed with the art.</summary>
        private readonly List<Material> _materials = new List<Material>();

        /// <summary>The textures made here, destroyed with the art.</summary>
        private readonly List<Texture2D> _textures = new List<Texture2D>();

        /// <summary>The sprites made here, destroyed with the art.</summary>
        private readonly List<Sprite> _sprites = new List<Sprite>();

        /// <summary>The sprite of each icon texture shown so far.</summary>
        private readonly Dictionary<Texture2D, Sprite> _iconSprites = new Dictionary<Texture2D, Sprite>();

        /// <summary>The fill materials by strip kind, in the order of <see cref="StatusRingKind"/> (the first is unused).</summary>
        private readonly Material[] _fillMaterials = new Material[5];

        /// <summary>Whether <see cref="Destroy"/> has run.</summary>
        private bool _destroyed;

        /// <summary>Makes the shared pictures. Needs Unity (textures, meshes and materials), so it is made when the first status is shown.</summary>
        public StatusArt()
        {
            _spriteMaterial = DefaultSpriteMaterial();
            TrackMaterial = Tint(TrackColor);
            FrameMaterial = Tint(new Color(0.79f, 0.62f, 0.36f));
            _fillMaterials[(int)StatusRingKind.Constructing] = Tint(ConstructingColor);
            _fillMaterials[(int)StatusRingKind.Upgrading] = Tint(UpgradingColor);
            _fillMaterials[(int)StatusRingKind.Producing] = Tint(ProducingColor);
            _fillMaterials[(int)StatusRingKind.Storage] = Tint(GaugeColor);
            GaugeFullMaterial = Tint(GaugeFullColor);
            MakeStrips(_ringMeshes, 0f);
            MakeStrips(_gaugeMeshes, GaugeGap);
            WorkerTick = MakeTick();
            Square = MakeSquare();
        }

        /// <summary>The material of the store gauge's filled segments once a good is at its limit.</summary>
        public Material GaugeFullMaterial { get; }

        /// <summary>The material of the strip's track (the part not done yet).</summary>
        public Material TrackMaterial { get; }

        /// <summary>The gold edge underneath the track for legibility on ground and rooftops.</summary>
        public Material FrameMaterial { get; }

        /// <summary>A white tick of 1 unit across with a dark edge, for the pips.</summary>
        public Sprite WorkerTick { get; }

        /// <summary>A white square of 1 unit, to be stretched and tinted (the strike across a missing input).</summary>
        public Sprite Square { get; }

        /// <summary>The step a progress is drawn at: its permille scaled to <see cref="RingSteps"/>, rounded down, so only a finished job shows a full strip.</summary>
        /// <param name="progressPermille">The progress, 0 to 1000; values outside are brought into it.</param>
        /// <returns>0 to <see cref="RingSteps"/>.</returns>
        public static int StepOf(int progressPermille)
        {
            return Math.Max(0, Math.Min(RingSteps, (int)((long)Math.Max(0, progressPermille) * RingSteps / 1000)));
        }

        /// <summary>How many gauge segments a fullness fills: its permille scaled to <see cref="GaugeSegments"/>, rounded down.</summary>
        /// <param name="permille">The fullness, 0 to 1000; values outside are brought into it.</param>
        /// <returns>0 to <see cref="GaugeSegments"/>.</returns>
        public static int GaugeStepOf(int permille)
        {
            return Math.Max(0, Math.Min(GaugeSegments, (int)((long)Math.Max(0, permille) * GaugeSegments / 1000)));
        }

        /// <summary>The mesh of the store gauge with its first <paramref name="filled"/> segments, from the left.</summary>
        /// <param name="filled">0 to <see cref="GaugeSegments"/>.</param>
        public Mesh GaugeMesh(int filled) => _gaugeMeshes[filled];

        /// <summary>The mesh of a strip filled to <paramref name="step"/> steps, from the left.</summary>
        /// <param name="step">0 (empty) to <see cref="RingSteps"/> (whole).</param>
        public Mesh RingMesh(int step) => _ringMeshes[step];

        /// <summary>The material the filled part of a strip of <paramref name="kind"/> is drawn with.</summary>
        /// <param name="kind">A strip kind other than <see cref="StatusRingKind.None"/>.</param>
        public Material FillMaterial(StatusRingKind kind) => _fillMaterials[(int)kind];

        /// <summary>The colour of the rim of a bubble: amber for no workers, red for a missing input, blue for full storage.</summary>
        /// <param name="kind">The bubble.</param>
        public static Color BubbleColor(StatusBubbleKind kind)
        {
            switch (kind)
            {
                case StatusBubbleKind.NoWorkers:
                    return new Color(0.96f, 0.62f, 0.14f);
                case StatusBubbleKind.MissingInput:
                    return new Color(0.86f, 0.24f, 0.20f);
                case StatusBubbleKind.StorageFull:
                    return new Color(0.26f, 0.52f, 0.88f);
                case StatusBubbleKind.Paused:
                    return new Color(0.56f, 0.60f, 0.68f);
                default:
                    return Color.clear;
            }
        }

        /// <summary>The sprite of an icon texture, made the first time and kept after that, sized to <see cref="IconSize"/> in the world.</summary>
        /// <param name="icon">The picture.</param>
        public Sprite IconSprite(Texture2D icon)
        {
            if (!_iconSprites.TryGetValue(icon, out Sprite? sprite))
            {
                sprite = Sprite.Create(icon, new Rect(0f, 0f, icon.width, icon.height), new Vector2(0.5f, 0.5f), Math.Max(icon.width, icon.height) / IconSize, 0, SpriteMeshType.FullRect);
                _sprites.Add(sprite);
                _iconSprites.Add(icon, sprite);
            }

            return sprite;
        }

        /// <summary>A new renderer material of the default sprite look in <paramref name="color"/>; for the one a mesh strip is drawn with. Owned by the art.</summary>
        public Material Tint(Color color)
        {
            var material = new Material(_spriteMaterial) { color = color };
            _materials.Add(material);
            return material;
        }

        /// <summary>The material a sprite renderer starts with, shared by all the status sprites.</summary>
        public Material SpriteMaterial => _spriteMaterial;

        /// <summary>Destroys every mesh, material, texture and sprite made here. Safe to call twice.</summary>
        public void Destroy()
        {
            if (_destroyed)
            {
                return;
            }

            _destroyed = true;
            foreach (Mesh mesh in _ringMeshes)
            {
                PlaceholderArt.Destroy(mesh);
            }

            foreach (Mesh mesh in _gaugeMeshes)
            {
                PlaceholderArt.Destroy(mesh);
            }

            foreach (Material material in _materials)
            {
                PlaceholderArt.Destroy(material);
            }

            foreach (Sprite sprite in _sprites)
            {
                PlaceholderArt.Destroy(sprite);
            }

            foreach (Texture2D texture in _textures)
            {
                PlaceholderArt.Destroy(texture);
            }

            _materials.Clear();
            _sprites.Clear();
            _textures.Clear();
            _iconSprites.Clear();
        }

        /// <summary>The material a new sprite renderer gets from the render pipeline, found by making one and reading it (no shader name is looked up).</summary>
        private static Material DefaultSpriteMaterial()
        {
            var probe = new GameObject("Sprite material probe");
            try
            {
                return probe.AddComponent<SpriteRenderer>().sharedMaterial;
            }
            finally
            {
                PlaceholderArt.Destroy(probe);
            }
        }

        /// <summary>Builds a shared strip per fill step. A gap separates stock marks, while work reads as a solid bar.</summary>
        private static void MakeStrips(Mesh[] steps, float gap)
        {
            int count = steps.Length - 1;
            var vertices = new Vector3[count * 4];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[count * 6];
            float width = StripWidth / count;
            for (int i = 0; i < count; i++)
            {
                float left = (i + gap / 2f) * width - StripWidth / 2f;
                float right = left + width * (1f - gap);
                int v = i * 4;
                vertices[v] = new Vector3(left, HalfHeight);
                vertices[v + 1] = new Vector3(left, -HalfHeight);
                vertices[v + 2] = new Vector3(right, HalfHeight);
                vertices[v + 3] = new Vector3(right, -HalfHeight);
                int t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = triangles[t + 4] = v + 2;
                triangles[t + 2] = triangles[t + 3] = v + 1;
                triangles[t + 5] = v + 3;
            }

            for (int step = 0; step <= count; step++)
            {
                var indices = new int[step * 6];
                Array.Copy(triangles, indices, indices.Length);
                steps[step] = new Mesh { name = "Status strip " + step, vertices = vertices, uv = uv, triangles = indices };
            }
        }

        /// <summary>Draws a high-contrast frame around a worker tick using the existing status sprite helper.</summary>
        private Sprite MakeTick()
        {
            var pixels = new Color32[TickPixels * TickPixels];
            int inset = TickPixels / 6;
            for (int i = 0; i < pixels.Length; i++)
            {
                int x = i % TickPixels;
                int y = i / TickPixels;
                bool edge = x < inset || y < inset || x >= TickPixels - inset || y >= TickPixels - inset;
                byte shade = edge ? (byte)30 : (byte)255;
                pixels[i] = new Color32(shade, shade, shade, 255);
            }

            return MakeSprite(pixels, TickPixels);
        }

        /// <summary>Makes a white 4 by 4 square that is 1 unit across.</summary>
        private Sprite MakeSquare()
        {
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color32(255, 255, 255, 255);
            }

            return MakeSprite(pixels, 4);
        }

        /// <summary>Wraps square <paramref name="pixels"/> of <paramref name="size"/> by <paramref name="size"/> in a texture and a sprite 1 unit across.</summary>
        private Sprite MakeSprite(Color32[] pixels, int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            _textures.Add(texture);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size, 0, SpriteMeshType.FullRect);
            _sprites.Add(sprite);
            return sprite;
        }
    }
}
