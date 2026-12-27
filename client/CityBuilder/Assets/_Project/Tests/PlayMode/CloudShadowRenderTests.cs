#nullable enable

using System;
using System.Collections;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Life;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.PlayMode
{
    /// <summary>Verifies cloud shade and building shadows using the Android render profile.</summary>
    public sealed class CloudShadowRenderTests
    {
        /// <summary>The expanded town's width and depth in world units.</summary>
        private static readonly Vector2 MapSize = new Vector2(36f, 28f);

        /// <summary>Parent of the test world and all temporary scene objects.</summary>
        private GameObject _root = null!;

        /// <summary>The quality level to restore after rendering with the mobile profile.</summary>
        private int _previousQuality;

        /// <summary>Switches to the tracked Mobile URP asset for the test.</summary>
        [SetUp]
        public void UseMobileProfile()
        {
            _previousQuality = QualitySettings.GetQualityLevel();
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                Assert.Ignore("There is no graphics device to render the cloud mask.");
            }

            int mobile = Array.IndexOf(QualitySettings.names, "Mobile");
            Assert.That(mobile, Is.GreaterThanOrEqualTo(0));
            QualitySettings.SetQualityLevel(mobile);
            Assert.That(GraphicsSettings.currentRenderPipeline.name, Is.EqualTo("Mobile_RPAsset"));
            _root = new GameObject("Cloud shadow test");
        }

        /// <summary>Releases the temporary scene and restores its quality level.</summary>
        [TearDown]
        public void RestoreQuality()
        {
            Object.DestroyImmediate(_root);
            QualitySettings.SetQualityLevel(_previousQuality);
        }

        /// <summary>Normal town refresh, zoom and grid replacement preserve the live mask.</summary>
        [UnityTest]
        public IEnumerator CityUpdatesAndCamera_KeepTheSameMask()
        {
            var world = _root.AddComponent<CityWorld>();
            world.ShowGrid(new CityGrid(8, 8));
            yield return null;
            Light sun = world.Sun!;
            Texture mask = sun.cookie;
            Assert.That(mask, Is.InstanceOf<RenderTexture>());

            var city = new CityState(20, 1, 1, 0, Array.Empty<Building>(), Array.Empty<ResearchId>(), null);
            world.ShowCity(city);
            world.Rig!.Zoom(0.5f);
            world.Rig.Apply();
            yield return null;
            Assert.That(sun.cookie, Is.SameAs(mask));

            world.ShowGrid(new CityGrid(36, 28));
            world.ShowCity(city);
            yield return null;
            Assert.That(sun.cookie, Is.SameAs(mask));
        }

        /// <summary>The sun uses its old cookie at night, the moon stays clear, and teardown restores the light settings.</summary>
        [UnityTest]
        public IEnumerator LightingCycle_DisablesTheMaskAtNightAndRestoresThePreviousCookie()
        {
            Light sun = CreateLight("Sun", LightType.Directional);
            Light moon = CreateLight("Moon", LightType.Directional);
            sun.cookie = Texture2D.whiteTexture;
            UniversalAdditionalLightData data = sun.GetUniversalAdditionalLightData();
            var originalSize = new Vector2(2f, 3f);
            var originalOffset = new Vector2(0.2f, -0.5f);
            data.lightCookieSize = originalSize;
            data.lightCookieOffset = originalOffset;
            var cycle = new DayNightLightCycle(CreateCamera(), sun, moon, 0d);
            Texture? mask = null;
            try
            {
                cycle.SetCloudShadowBounds(MapSize, 0d);
                mask = sun.cookie;
                Assert.That(mask, Is.InstanceOf<RenderTexture>());
                Assert.That(data.lightCookieSize.x, Is.GreaterThan(MapSize.x));

                cycle.Tick(1200d);
                Assert.That(sun.enabled, Is.False);
                Assert.That(sun.cookie, Is.SameAs(Texture2D.whiteTexture));
                Assert.That(moon.enabled, Is.True);
                Assert.That(moon.cookie, Is.Null);

                cycle.Tick(1560d);
                Assert.That(sun.cookie, Is.SameAs(Texture2D.whiteTexture), "the low sun starts with a clear mask");
                cycle.Tick(1800d);
                Assert.That(sun.cookie, Is.SameAs(mask));
            }
            finally
            {
                cycle.RestoreSceneLighting();
            }

            Assert.That(sun.cookie, Is.SameAs(Texture2D.whiteTexture));
            Assert.That(data.lightCookieSize, Is.EqualTo(originalSize));
            Assert.That(data.lightCookieOffset, Is.EqualTo(originalOffset));
            yield return null;
            Assert.That(mask == null, Is.True, "the render texture was destroyed");
        }

        /// <summary>A building's mobile shadow reaches its footprint and leaves nearby terrain recognizably lit.</summary>
        [UnityTest]
        public IEnumerator MobileProfile_BuildingShadowKeepsContactAndADefinedEdge()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = Color.gray };
            CreateSurface(PrimitiveType.Plane, Vector3.zero, new Vector3(4f, 1f, 4f), material);
            CreateSurface(PrimitiveType.Cube, Vector3.up, Vector3.one * 2f, material);

            Camera camera = CreateCamera();
            camera.transform.SetPositionAndRotation(Vector3.up * 24f, Quaternion.Euler(90f, 0f, 0f));
            camera.orthographic = true;
            RenderTexture target = RenderTexture.GetTemporary(640, 640, 24);
            camera.targetTexture = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            Light sun = CreateLight("Sun", LightType.Directional);
            sun.transform.rotation = Quaternion.Euler(45f, 0f, 0f);

            try
            {
                yield return null;
                var contact = new Vector3(0f, 0f, 1.1f);
                var insideEdge = new Vector3(0.85f, 0f, 2f);
                var outsideEdge = new Vector3(1.15f, 0f, 2f);

                camera.orthographicSize = 5f;
                sun.shadows = LightShadows.Hard;
                Capture(camera, picture);
                var edgePoints = new Vector3[21];
                var hardEdge = new float[edgePoints.Length];
                for (int i = 0; i < edgePoints.Length; i++)
                {
                    edgePoints[i] = new Vector3(0.8f + i * 0.02f, 0f, 2f);
                    hardEdge[i] = RedAt(camera, picture, edgePoints[i]);
                }

                sun.shadows = LightShadows.Soft;
                Capture(camera, picture);
                float filteringEffect = 0f;
                for (int i = 0; i < edgePoints.Length; i++)
                {
                    filteringEffect = Mathf.Max(filteringEffect,
                        Mathf.Abs(hardEdge[i] - RedAt(camera, picture, edgePoints[i])));
                }

                Assert.That(filteringEffect, Is.GreaterThan(0.02f), "soft filtering changes the rendered edge");

                foreach (float viewSize in new[] { 5f, 20f })
                {
                    camera.orthographicSize = viewSize;
                    sun.shadows = LightShadows.None;
                    Capture(camera, picture);
                    float litContact = RedAt(camera, picture, contact);
                    float litInside = RedAt(camera, picture, insideEdge);
                    float litOutside = RedAt(camera, picture, outsideEdge);

                    sun.shadows = LightShadows.Soft;
                    Capture(camera, picture);
                    Assert.That(litContact - RedAt(camera, picture, contact),
                        Is.GreaterThan(0.12f), $"shadow meets the footprint at view size {viewSize}");
                    Assert.That(litInside - RedAt(camera, picture, insideEdge),
                        Is.GreaterThan(0.12f), $"silhouette remains shaded at view size {viewSize}");
                    Assert.That(litOutside - RedAt(camera, picture, outsideEdge),
                        Is.LessThan(0.04f), $"nearby ground remains lit at view size {viewSize}");
                }
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(material);
            }
        }

        /// <summary>The mobile renderer shades sunlit ground and roofs while point and spot lights still brighten a shaded tile.</summary>
        [UnityTest]
        public IEnumerator MobileProfile_RendersShadeOnTerrainAndRoofsAndPreservesLocalLights()
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = Color.gray };
            CreateSurface(PrimitiveType.Plane, new Vector3(18f, 0f, 14f), new Vector3(3.6f, 1f, 2.8f), material);
            var roofs = new List<Vector3>();
            for (int x = 6; x <= 30; x += 6)
            {
                for (int z = 5; z <= 23; z += 6)
                {
                    var center = new Vector3(x, 0.6f, z);
                    CreateSurface(PrimitiveType.Cube, center, new Vector3(2f, 1.2f, 2f), material);
                    roofs.Add(center + Vector3.up * 0.6f);
                }
            }

            Camera camera = CreateCamera();
            camera.transform.SetPositionAndRotation(new Vector3(18f, 38f, 14f), Quaternion.Euler(90f, 0f, 0f));
            camera.orthographic = true;
            camera.orthographicSize = 19f;
            RenderTexture target = RenderTexture.GetTemporary(256, 256, 24);
            camera.targetTexture = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            Light sun = CreateLight("Sun", LightType.Directional);
            var cycle = new DayNightLightCycle(camera, sun, CreateLight("Moon", LightType.Directional), 0d);
            try
            {
                yield return null;
                var ground = new List<Vector3>();
                for (int x = 3; x < 36; x += 6)
                {
                    for (int z = 2; z < 28; z += 2)
                    {
                        ground.Add(new Vector3(x, 0f, z));
                    }
                }

                cycle.Tick(30d);
                Capture(camera, picture);
                float[] clearGround = ground.ConvertAll(point => RedAt(camera, picture, point)).ToArray();
                float[] clearRoofs = roofs.ConvertAll(point => RedAt(camera, picture, point)).ToArray();

                cycle.SetCloudShadowBounds(MapSize, 30d);
                Assert.That(sun.cookie, Is.InstanceOf<RenderTexture>());
                Capture(camera, picture);
                var shadedGround = ground.ConvertAll(point => RedAt(camera, picture, point));
                float centerShade = 0f;
                float outerShade = 0f;
                float leastShade = 1f;
                int darkest = 0;
                for (int i = 0; i < ground.Count; i++)
                {
                    Vector3 point = ground[i];
                    float shade = clearGround[i] - shadedGround[i];
                    if (Mathf.Abs(point.x - 18f) < 8f && Mathf.Abs(point.z - 14f) < 7f)
                    {
                        centerShade = Mathf.Max(centerShade, shade);
                    }
                    else
                    {
                        outerShade = Mathf.Max(outerShade, shade);
                    }

                    leastShade = Mathf.Min(leastShade, Mathf.Abs(shade));
                    if (shade > clearGround[darkest] - shadedGround[darkest])
                    {
                        darkest = i;
                    }
                }

                float roofShade = 0f;
                for (int i = 0; i < roofs.Count; i++)
                {
                    roofShade = Mathf.Max(roofShade, clearRoofs[i] - RedAt(camera, picture, roofs[i]));
                }

                Assert.That(centerShade, Is.GreaterThan(0.05f), "shade reaches the town center");
                Assert.That(outerShade, Is.GreaterThan(0.05f), "shade reaches the outer districts");
                Assert.That(leastShade, Is.LessThan(0.02f), "some ground receives full sunlight");
                Assert.That(roofShade, Is.GreaterThan(0.05f), "the cookie shades roofs too");

                foreach (LightType type in new[] { LightType.Point, LightType.Spot })
                {
                    Light local = CreateLight(type.ToString(), type);
                    local.color = new Color(1f, 0.45f, 0.1f);
                    local.intensity = 4f;
                    local.range = 5f;
                    local.transform.SetPositionAndRotation(ground[darkest] + Vector3.up * 1.5f, Quaternion.Euler(90f, 0f, 0f));
                    Capture(camera, picture);
                    Assert.That(RedAt(camera, picture, ground[darkest]), Is.GreaterThan(shadedGround[darkest] + 0.05f), type.ToString());
                    local.enabled = false;
                }
            }
            finally
            {
                cycle.RestoreSceneLighting();
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(picture);
                Object.DestroyImmediate(material);
            }
        }

        /// <summary>Creates a test camera for explicit render calls.</summary>
        private Camera CreateCamera()
        {
            var cameraObject = new GameObject("Cloud test camera");
            cameraObject.transform.SetParent(_root.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.enabled = false;
            return camera;
        }

        /// <summary>Creates a realtime light that is cleaned up with the test root.</summary>
        private Light CreateLight(string name, LightType type)
        {
            var lightObject = new GameObject(name);
            lightObject.transform.SetParent(_root.transform, false);
            var light = lightObject.AddComponent<Light>();
            light.type = type;
            return light;
        }

        /// <summary>Adds a matte terrain or building surface at a known world position.</summary>
        private void CreateSurface(PrimitiveType shape, Vector3 position, Vector3 size, Material material)
        {
            GameObject surface = GameObject.CreatePrimitive(shape);
            surface.transform.SetParent(_root.transform, false);
            surface.transform.position = position;
            surface.transform.localScale = size;
            surface.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>Renders and reads the camera's color target, preserving the previous graphics state.</summary>
        private static void Capture(Camera camera, Texture2D picture)
        {
            RenderTexture previous = RenderTexture.active;
            camera.Render();
            RenderTexture.active = camera.targetTexture;
            picture.ReadPixels(new Rect(0f, 0f, picture.width, picture.height), 0, 0, false);
            RenderTexture.active = previous;
        }

        /// <summary>Samples the red channel at the projected test point, including the contribution from warm local light.</summary>
        private static float RedAt(Camera camera, Texture2D picture, Vector3 point)
        {
            Vector3 pixel = camera.WorldToScreenPoint(point);
            return picture.GetPixel((int)pixel.x, (int)pixel.y).r;
        }
    }
}
