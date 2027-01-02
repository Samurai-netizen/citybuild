#nullable enable

using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Presentation.Ui
{
    /// <summary>
    /// Material effects for the town book. One copy of each surface lives for a play session.
    /// Slice margins keep the sewing, metal tips and page edges the same size on every panel.
    /// Translucent relief over USS colours keeps semantic button states and original artwork intact.
    /// </summary>
    internal static class BookSurface
    {
        /// <summary>Opaque paper with a visible cover and cut page edges.</summary>
        private static Texture2D? _page;

        /// <summary>The finer grain of paper inserts and tabs.</summary>
        private static Texture2D? _paper;

        /// <summary>Embossed hide on the masthead and navigation.</summary>
        private static Texture2D? _hide;

        /// <summary>Dyed and burnished button relief over the button's current colour.</summary>
        private static Texture2D? _dye;

        /// <summary>The shadow between two leaves of an open book.</summary>
        private static Texture2D? _fold;

        /// <summary>Cut cloth under the chapter illustration.</summary>
        private static Texture2D? _ribbon;

        /// <summary>Release native texture memory when the player exits, including repeat plays without domain reload.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Application.quitting -= Release;
            Application.quitting += Release;
        }

        /// <summary>Only the generated effects are owned by this cache.</summary>
        private static void Release()
        {
            Object.Destroy(_page);
            Object.Destroy(_paper);
            Object.Destroy(_hide);
            Object.Destroy(_dye);
            Object.Destroy(_fold);
            Object.Destroy(_ribbon);
            _page = _paper = _hide = _dye = _fold = _ribbon = null;
        }

        /// <summary>Dress the existing tree without adding layout boxes or changing pointer targets.</summary>
        public static void Apply(VisualElement root)
        {
            if (root is TextElement text)
            {
                TextSpacing.Apply(text);
            }

            ApplyOne(root);
            for (int i = 0; i < root.hierarchy.childCount; i++)
            {
                Apply(root.hierarchy[i]);
            }
        }

        /// <summary>Preserve the icon slot of controls that already use a background picture.</summary>
        private static void ApplyOne(VisualElement element)
        {
            if (element.ClassListContains("ledger-spread"))
            {
                bool single = false;
                for (var parent = element.parent; parent != null && !single; parent = parent.parent)
                {
                    single = parent.ClassListContains(UiRoot.PortraitClass);
                }

                element.style.backgroundImage = single ? new StyleBackground(StyleKeyword.None)
                    : new StyleBackground(_fold ??= Make(768, 160, Fold));
                return;
            }

            if (element.style.backgroundImage.value.texture != null)
            {
                return;
            }

            if (element.ClassListContains("book-ribbon"))
            {
                element.style.backgroundImage = _ribbon ??= Make(72, 112, Ribbon);
            }
            else if (element.ClassListContains("panel-parchment") || element.ClassListContains("sheet"))
            {
                Paint(element, _page ??= Make(960, 640, Page), 23);
            }
            else if (element.ClassListContains("hud-surface")
                || (element.ClassListContains("sheet-header")
                    && !element.ClassListContains("build-tools"))
                || element.ClassListContains("panel-wood")
                || element.ClassListContains("ribbon") || element.ClassListContains("chronicle-chapter")
                || element.ClassListContains("welcome-heading") || element.ClassListContains("toast")
                || element.ClassListContains("pill--dark"))
            {
                Paint(element, _hide ??= Make(448, 96, Hide), 6);
            }
            else if (element.ClassListContains("card") || element.ClassListContains("box")
                || element.ClassListContains("empty-state") || element.ClassListContains("character-paper")
                || element.ClassListContains("ledger-entry") || element.ClassListContains("pill--plain"))
            {
                Paint(element, _paper ??= Make(352, 196, Paper), 6);
            }
            else if (element.ClassListContains("btn") || element.ClassListContains("badge")
                || element.ClassListContains("progress") || element.ClassListContains("progress__fill")
                || element.ClassListContains("seal") || element.ClassListContains("unity-base-slider__dragger"))
            {
                if (element.ClassListContains("glyph") || element.ClassListContains("btn--picture")
                    || element.ClassListContains("btn--dock") || element.ClassListContains("ledger-action"))
                {
                    _dye ??= Make(208, 64, Dye);
                    element.generateVisualContent -= Emboss;
                    element.generateVisualContent += Emboss;
                }
                else
                {
                    Paint(element, _dye ??= Make(208, 64, Dye), 4);
                }
            }
        }

        /// <summary>Slice only the perimeter. The centre fills the remaining space.</summary>
        private static void Paint(VisualElement e, Texture2D relief, int edge)
        {
            e.style.backgroundImage = relief;
            e.style.unitySliceLeft = edge;
            e.style.unitySliceRight = edge;
            e.style.unitySliceTop = edge;
            e.style.unitySliceBottom = edge;
        }

        /// <summary>Draw grain inside the control while leaving picture slots and inline catalogue actions clear.</summary>
        private static void Emboss(MeshGenerationContext context)
        {
            Rect r = context.visualElement.localBound;
            var mesh = context.Allocate(4, 6, _dye!);
            var v = new Vertex { tint = Color.white };
            v.position = new Vector3(0, 0, Vertex.nearZ);
            v.uv = new Vector2(0, 1);
            mesh.SetNextVertex(v);
            v.position.x = r.width;
            v.uv.x = 1;
            mesh.SetNextVertex(v);
            v.position.y = r.height;
            v.uv.y = 0;
            mesh.SetNextVertex(v);
            v.position.x = 0;
            v.uv.x = 0;
            mesh.SetNextVertex(v);
            mesh.SetNextIndex(0);
            mesh.SetNextIndex(1);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(2);
            mesh.SetNextIndex(3);
            mesh.SetNextIndex(0);
        }

        /// <summary>One-time CPU pass. Discard the CPU copy as soon as the effect reaches the GPU.</summary>
        private static Texture2D Make(int width, int height, System.Func<int, int, int, int, Color32> sample)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = sample(x, y, width, height);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Fixed grain independent of the Unity and simulation random streams.</summary>
        private static float Grain(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 255) / 255f - 0.5f;
            }
        }

        /// <summary>Clamp a channel to the display range.</summary>
        private static byte Channel(float value) => (byte)Mathf.Clamp(value, 0f, 255f);

        /// <summary>Build a warm light or ink wash with a signed opacity.</summary>
        private static Color32 Wash(float shade) => shade < 0
            ? new Color32(52, 18, 4, Channel(-shade)) : new Color32(240, 191, 117, Channel(shade * 0.59f));

        /// <summary>Distance to a rectangular edge.</summary>
        private static int Edge(int x, int y, int w, int h) =>
            Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));

        /// <summary>Vary the fibre direction, age and occasional darker flecks across the page.</summary>
        private static float Fibre(int x, int y)
        {
            float grain = Grain(x, y);
            float cloud = Mathf.PerlinNoise(x * 0.029f, y * 0.033f) - 0.5f;
            float thread = Mathf.PerlinNoise(x * 0.19f, y * 0.47f) - 0.5f;
            return grain * 17 + cloud * 22 + thread * 17 - (grain < -0.49f ? 31 : 0);
        }

        /// <summary>Leather trim, saddle stitches, triangular brass protectors and separated page edges.</summary>
        private static Color32 Page(int x, int y, int w, int h)
        {
            int dx = Mathf.Min(x, w - 1 - x);
            int dy = Mathf.Min(y, h - 1 - y);
            int d = Mathf.Min(dx, dy);
            int along = dx < dy ? y : x;
            float grain = Grain(x, y);
            if (dx + dy <= 19)
            {
                int bevel = dx + dy;
                float gold = (bevel == 19 || d == 0 ? -85 : bevel == 17 || d == 1 ? 44 : 0) + grain * 49;
                if (Mathf.Abs(dx - 6) + Mathf.Abs(dy - 6) <= 2)
                {
                    gold = dy > 6 ? 55 : -85;
                }

                return new Color32(Channel(202 + gold), Channel(147 + gold), Channel(62 + gold), 255);
            }

            if (d < 10)
            {
                float light = grain * 39 + 15 * Grain(x / 2, y / 3);
                light += d == 1 || d == 7 ? 27 : d == 0 || d >= 8 ? -39 : 0;
                if (d == 4 && along % 6 < 4)
                {
                    light += 77;
                }

                return new Color32(Channel(99 + light), Channel(52 + light * 0.72f), Channel(29 + light * 0.52f), 255);
            }

            float age = Fibre(x, y);
            if (d < 15)
            {
                age += (d & 1) == 1 ? -80 : -18;
            }

            float stain = Mathf.PerlinNoise(x * 0.009f, y * 0.009f);
            float decay = Mathf.Max(0, 46 - d) * (1.25f - stain);
            float baseTone = age - decay + (stain - 0.5f) * 21;
            // Each leaf catches light on a different edge of the binding.
            if (d == 15 || d == 18)
            {
                baseTone += 21;
            }

            if (d == 11 || d == 13)
            {
                baseTone -= 26;
            }
            if (d == 16 || (d == 19 && dx + dy < 63))
            {
                baseTone -= 40;
            }

            return new Color32(Channel(239 + baseTone * 0.73f), Channel(214 + baseTone), Channel(157 + baseTone * 1.22f), 255);
        }

        /// <summary>Paper inset with foxing at the cut edge and a lighter centre.</summary>
        private static Color32 Paper(int x, int y, int w, int h) =>
            Wash(Fibre(x, y) * 1.65f - 11 - Mathf.Max(0, 6 - Edge(x, y, w, h)) * 5);

        /// <summary>Coarser pebbling and a pressed line along the hide.</summary>
        private static Color32 Hide(int x, int y, int w, int h)
        {
            int d = Edge(x, y, w, h);
            float crease = Mathf.PerlinNoise(x * 0.21f, y * 0.28f);
            return Wash(Grain(x, y) * 32 + (crease - 0.53f) * 48 + (d == 2 ? 40 : d == 3 ? -76 : 0));
        }

        /// <summary>Light catches the top and left of a pressable dyed leather tab.</summary>
        private static Color32 Dye(int x, int y, int w, int h)
        {
            float bevel = Edge(x, y, w, h) == 1 ? (y > h / 2 || x == 1 ? 52 : -88) : 0;
            return Wash(Grain(x, y) * 33 + (Mathf.PerlinNoise(x * 0.1f, y * 0.23f) - 0.5f) * 39 + (y * 33f / h - 18) + bevel);
        }

        /// <summary>Gilt selvedges and a V cut keep the chapter marker distinct from buttons.</summary>
        private static Color32 Ribbon(int x, int y, int w, int h)
        {
            int side = Mathf.Min(x, w - 1 - x);
            int tip = y - side / 2;
            if (tip < 0)
            {
                return new Color32(0, 0, 0, 0);
            }

            int edge = Mathf.Min(tip, side);
            float light = Grain(x, y) * 28 + Grain(x, 0) * 15 + (side < 3 || y > h - 6 ? -39 : 0);
            if (edge == 5 || edge == 6 || (side == 9 && y % 8 < 4))
            {
                return new Color32(237, 180, 91, 255);
            }

            return new Color32(Channel(134 + light), Channel(40 + light * 0.7f), Channel(29 + light * 0.6f), 255);
        }

        /// <summary>A shaded valley and two raised paper ridges at the register split.</summary>
        private static Color32 Fold(int x, int y, int w, int h)
        {
            float distance = Mathf.Abs(x - w * 0.39f - 5);
            // Three pairs of exposed binding threads in the gutter.
            int knot = Mathf.Abs(y % 54 - 26);
            if (distance <= 6 && (knot == 2 || knot == 3))
            {
                return new Color32(156, 100, 49, 228);
            }

            if (knot <= 4 && distance > 4 && distance < 7)
            {
                return Wash(-117);
            }

            float falloff = Mathf.Clamp01(1f - distance / 23f);
            return Wash(distance < 1 ? -180 : falloff * (-138 * falloff + 34 + Grain(x, y) * 26));
        }
    }
}
