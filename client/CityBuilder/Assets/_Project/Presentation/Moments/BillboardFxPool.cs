#nullable enable

using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Presentation.Moments
{
    /// <summary>
    /// Zero-allocation pooled billboard quad effect emitter over the six accepted <c>Art/Resources/Fx/fx_*.png</c> textures
    /// (M1-08 part B, decision 056: no <c>com.unity.modules.particlesystem</c>).
    /// </summary>
    public sealed class BillboardFxPool
    {
        /// <summary>Number of distinct effect texture kinds.</summary>
        private const int KindCount = 6;

        /// <summary>Root object holding all pooled sprite billboards.</summary>
        private readonly GameObject _root;

        /// <summary>Cached sprite for each <see cref="FxTextureKind"/>.</summary>
        private readonly Sprite?[] _sprites = new Sprite?[KindCount];

        /// <summary>Sprites created by this pool, destroyed in <see cref="Destroy"/>.</summary>
        private readonly List<Sprite> _ownedSprites = new List<Sprite>();

        /// <summary>Pre-allocated particle slots.</summary>
        private readonly FxParticle[] _particles;

        /// <summary>Cursor for fast round-robin pool allocation.</summary>
        private int _nextIndex;

        /// <summary>Simple deterministic pseudo-random state so bursts never allocate.</summary>
        private uint _rngState = 0x9E3779B9u;

        /// <summary>Whether <see cref="Destroy"/> has run.</summary>
        private bool _destroyed;

        /// <summary>Creates the pooled billboard emitter under <paramref name="parent"/>.</summary>
        /// <param name="parent">Transform hosting the pooled effects root.</param>
        /// <param name="capacity">Maximum concurrent billboard particles.</param>
        public BillboardFxPool(Transform parent, int capacity)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            _root = new GameObject("Effects");
            _root.transform.SetParent(parent, false);
            LoadSprite(FxTextureKind.Dust, "Fx/fx_dust");
            LoadSprite(FxTextureKind.Sparkle, "Fx/fx_sparkle");
            LoadSprite(FxTextureKind.CoinGlint, "Fx/fx_coin_glint");
            LoadSprite(FxTextureKind.Leaf, "Fx/fx_leaf");
            LoadSprite(FxTextureKind.Flour, "Fx/fx_flour");
            LoadSprite(FxTextureKind.Chips, "Fx/fx_chips");

            int count = Math.Max(8, capacity);
            _particles = new FxParticle[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Fx " + i);
                go.transform.SetParent(_root.transform, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                go.SetActive(false);
                _particles[i] = new FxParticle
                {
                    Object = go,
                    Transform = go.transform,
                    Renderer = renderer,
                };
            }
        }

        /// <summary>Emits a construction dust ring at <paramref name="worldPos"/>.</summary>
        /// <param name="worldPos">World-space base position of the building.</param>
        public void EmitConstructionDust(Vector3 worldPos)
        {
            EmitBurst(FxTextureKind.Dust, worldPos + new Vector3(0f, 0.12f, 0f), count: 8, speed: 0.7f, gravity: -0.35f, lifeSeconds: 0.75f, size: 0.34f);
        }

        /// <summary>Emits celebration sparkles above <paramref name="worldPos"/>.</summary>
        /// <param name="worldPos">World-space position of the celebration.</param>
        public void EmitCelebrationSparkle(Vector3 worldPos)
        {
            EmitBurst(FxTextureKind.Sparkle, worldPos + new Vector3(0f, 0.55f, 0f), count: 10, speed: 0.95f, gravity: 0.6f, lifeSeconds: 0.85f, size: 0.24f);
        }

        /// <summary>Emits a small work burst (chips, flour, leaves, coin glints) at <paramref name="worldPos"/>.</summary>
        /// <param name="worldPos">World-space position.</param>
        /// <param name="kind">Texture kind to spawn.</param>
        public void EmitWorkChips(Vector3 worldPos, FxTextureKind kind)
        {
            EmitBurst(kind, worldPos + new Vector3(0f, 0.25f, 0f), count: 5, speed: 0.6f, gravity: 1.2f, lifeSeconds: 0.6f, size: 0.18f);
        }

        /// <summary>Emits a burst of <paramref name="count"/> pooled billboard quads with zero heap allocations.</summary>
        /// <param name="kind">Texture kind.</param>
        /// <param name="origin">World-space origin.</param>
        /// <param name="count">Number of quads to spawn.</param>
        /// <param name="speed">Initial radial speed in world units per second.</param>
        /// <param name="gravity">Downward acceleration in world units per second squared.</param>
        /// <param name="lifeSeconds">Lifetime of each quad in seconds.</param>
        /// <param name="size">Peak world scale of each quad.</param>
        public void EmitBurst(FxTextureKind kind, Vector3 origin, int count, float speed, float gravity, float lifeSeconds, float size)
        {
            if (_destroyed)
            {
                return;
            }

            Sprite? sprite = _sprites[(int)kind];
            if (sprite == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                int slot = _nextIndex;
                _nextIndex = (_nextIndex + 1) % _particles.Length;
                ref FxParticle p = ref _particles[slot];
                float angle = NextUnit() * Mathf.PI * 2f;
                float radial = speed * (0.45f + 0.55f * NextUnit());
                float up = speed * (0.55f + 0.65f * NextUnit());

                p.Active = true;
                p.Age = 0f;
                p.Life = Math.Max(0.1f, lifeSeconds * (0.8f + 0.4f * NextUnit()));
                p.Gravity = gravity;
                p.BaseScale = size * (0.75f + 0.5f * NextUnit());
                p.Position = origin;
                p.Velocity = new Vector3(Mathf.Cos(angle) * radial, up, Mathf.Sin(angle) * radial);
                p.Renderer.sprite = sprite;
                p.Renderer.color = Color.white;
                p.Transform.position = origin;
                p.Transform.localScale = new Vector3(p.BaseScale, p.BaseScale, p.BaseScale);
                p.Object.SetActive(true);
            }
        }

        /// <summary>Advances all active billboard particles and faces them toward <paramref name="cameraTransform"/>.</summary>
        /// <param name="deltaSeconds">Frame time in seconds.</param>
        /// <param name="cameraTransform">Camera transform used for billboarding, or null.</param>
        public void Tick(float deltaSeconds, Transform? cameraTransform)
        {
            if (_destroyed || deltaSeconds <= 0f)
            {
                return;
            }

            Quaternion facing = cameraTransform != null ? cameraTransform.rotation : Quaternion.identity;
            for (int i = 0; i < _particles.Length; i++)
            {
                ref FxParticle p = ref _particles[i];
                if (!p.Active)
                {
                    continue;
                }

                p.Age += deltaSeconds;
                if (p.Age >= p.Life)
                {
                    p.Active = false;
                    p.Object.SetActive(false);
                    continue;
                }

                p.Velocity.y -= p.Gravity * deltaSeconds;
                p.Position += p.Velocity * deltaSeconds;
                float t = p.Age / p.Life;
                float scale = p.BaseScale * (1f - 0.5f * t);

                p.Transform.position = p.Position;
                p.Transform.rotation = facing;
                p.Transform.localScale = new Vector3(scale, scale, scale);
                p.Renderer.color = new Color(1f, 1f, 1f, 1f - t);
            }
        }

        /// <summary>Destroys the effects root object and cached sprites. Safe to call twice.</summary>
        public void Destroy()
        {
            if (_destroyed)
            {
                return;
            }

            _destroyed = true;
            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                DestroyObject(_ownedSprites[i]);
            }

            _ownedSprites.Clear();
            DestroyObject(_root);
        }

        /// <summary>Loads an FX texture from <c>Resources</c> and caches one full-rect sprite for it.</summary>
        private void LoadSprite(FxTextureKind kind, string resourcePath)
        {
            Texture2D? texture = Resources.Load<Texture2D>(resourcePath);
            if (texture == null)
            {
                return;
            }

            float ppu = Math.Max(texture.width, texture.height);
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                ppu,
                0,
                SpriteMeshType.FullRect);
            _sprites[(int)kind] = sprite;
            _ownedSprites.Add(sprite);
        }

        /// <summary>Returns a deterministic pseudo-random float in [0, 1).</summary>
        private float NextUnit()
        {
            uint x = _rngState;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            _rngState = x;
            return (x & 0x00FFFFFFu) / 16777216f;
        }

        /// <summary>Destroys a Unity object appropriately in play mode or edit mode.</summary>
        private static void DestroyObject(Object? target)
        {
            if (target == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Object.Destroy(target);
            }
            else
            {
                Object.DestroyImmediate(target);
            }
        }

        /// <summary>State for one pooled billboard particle.</summary>
        private struct FxParticle
        {
            /// <summary>Pooled particle game object.</summary>
            public GameObject Object;

            /// <summary>Cached transform of <see cref="Object"/>.</summary>
            public Transform Transform;

            /// <summary>Sprite renderer drawing the FX texture.</summary>
            public SpriteRenderer Renderer;

            /// <summary>Whether the particle is currently visible and ticking.</summary>
            public bool Active;

            /// <summary>Age in seconds.</summary>
            public float Age;

            /// <summary>Total lifetime in seconds.</summary>
            public float Life;

            /// <summary>Downward acceleration in world units per second squared.</summary>
            public float Gravity;

            /// <summary>Initial scale of the billboard quad.</summary>
            public float BaseScale;

            /// <summary>Current world position.</summary>
            public Vector3 Position;

            /// <summary>Current world velocity.</summary>
            public Vector3 Velocity;
        }
    }
}
