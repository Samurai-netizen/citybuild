#nullable enable

using CityBuilder.Client.Presentation.City;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>Renders the drifting world-space cloud mask into the URP main light's cookie.</summary>
    internal sealed class CloudShadowView
    {
        /// <summary>Width and height in pixels of the single reusable grayscale mask.</summary>
        private const int MaskResolution = 128;

        /// <summary>World X and Z at the origin of the cookie's projected rectangle.</summary>
        private static readonly int GroundOriginId = Shader.PropertyToID("_GroundOrigin");

        /// <summary>World X and Z displacement from left to right across the cookie.</summary>
        private static readonly int GroundAcrossId = Shader.PropertyToID("_GroundAcross");

        /// <summary>World X and Z displacement from bottom to top across the cookie.</summary>
        private static readonly int GroundUpId = Shader.PropertyToID("_GroundUp");

        /// <summary>Offsets in noise cells for the two moving layers.</summary>
        private static readonly int DriftId = Shader.PropertyToID("_Drift");

        /// <summary>Fraction of direct sunlight the darkest patch removes.</summary>
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");

        /// <summary>The directional light that receives the generated cookie while the sun is high enough.</summary>
        private readonly Light _sun;

        /// <summary>URP settings that size and center the directional cookie in world units.</summary>
        private readonly UniversalAdditionalLightData _lightData;

        /// <summary>Cookie assigned to the sun before cloud shadows opened.</summary>
        private readonly Texture? _originalCookie;

        /// <summary>Width and height of the original cookie in world units.</summary>
        private readonly Vector2 _originalSize;

        /// <summary>Offset of the original cookie in light space, in world units.</summary>
        private readonly Vector2 _originalOffset;

        /// <summary>Runtime-only texture containing the current sunlight attenuation.</summary>
        private readonly RenderTexture _mask;

        /// <summary>Procedural mask pass, reused for every lighting sample.</summary>
        private readonly Material _material;

        /// <summary>Takes ownership of the generated mask and captures the sun's existing cookie settings.</summary>
        private CloudShadowView(Light sun, Shader shader, RenderTexture mask)
        {
            _sun = sun;
            _lightData = sun.GetUniversalAdditionalLightData();
            _originalCookie = sun.cookie;
            _originalSize = _lightData.lightCookieSize;
            _originalOffset = _lightData.lightCookieOffset;
            _mask = mask;
            _material = new Material(shader) { name = "Town cloud shadows" };
        }

        /// <summary>Creates the effect when the current renderer and graphics device can draw light cookies.</summary>
        public static CloudShadowView? TryCreate(Light sun)
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
                || !pipeline.supportsLightCookies || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                return null;
            }

            Shader shader = Resources.Load<Shader>("CloudShadowMask");
            if (shader == null || !shader.isSupported)
            {
                return null;
            }

            var mask = new RenderTexture(MaskResolution, MaskResolution, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            {
                name = "Town sunlight cookie",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            if (!mask.Create())
            {
                PlaceholderArt.Destroy(mask);
                return null;
            }

            return new CloudShadowView(sun, shader, mask);
        }

        /// <summary>Bakes the current map-aligned mask after the sun has rotated, or clears it when the daylight fade reaches zero.</summary>
        public void Tick(Vector2 mapSize, float sunElevation, double elapsedSeconds)
        {
            float strength = CloudShadowModel.StrengthAt(sunElevation);
            if (strength <= 0f)
            {
                RestoreSunCookie();
                return;
            }

            Transform lightTransform = _sun.transform;
            CloudShadowProjection projection = CloudShadowProjection.Create(mapSize, lightTransform.position, lightTransform.rotation);
            _material.SetVector(GroundOriginId, projection.GroundOrigin);
            _material.SetVector(GroundAcrossId, projection.GroundAcross);
            _material.SetVector(GroundUpId, projection.GroundUp);
            _material.SetVector(DriftId, CloudShadowModel.DriftAt(elapsedSeconds));
            _material.SetFloat(StrengthId, strength);

            RenderTexture previousTarget = RenderTexture.active;
            try
            {
                Graphics.Blit(null, _mask, _material);
            }
            finally
            {
                RenderTexture.active = previousTarget;
            }

            _lightData.lightCookieSize = Vector2.one * projection.Size;
            _lightData.lightCookieOffset = projection.Offset;
            if (_sun.cookie != _mask)
            {
                _sun.cookie = _mask;
            }
        }

        /// <summary>Restores the sun and releases the mask and its material when the town view closes.</summary>
        public void Destroy()
        {
            RestoreSunCookie();
            _mask.Release();
            PlaceholderArt.Destroy(_mask);
            PlaceholderArt.Destroy(_material);
        }

        /// <summary>Restores the original cookie and projection when the cloud mask was attached.</summary>
        private void RestoreSunCookie()
        {
            if (_sun != null && _sun.cookie == _mask)
            {
                _sun.cookie = _originalCookie;
                _lightData.lightCookieSize = _originalSize;
                _lightData.lightCookieOffset = _originalOffset;
            }
        }
    }
}
