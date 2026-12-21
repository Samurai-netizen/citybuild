#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Bootstrap;
using CityBuilder.Client.Presentation.City;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.TestTools;

namespace CityBuilder.Client.Tests.PlayMode
{
    /// <summary>
    /// PlayMode performance and battery budget tests for the Android release client (M1-14 part B,
    /// <c>core-instructions/09-unity-client.md</c>): idle-town per-frame allocations, largest finished Era I town
    /// triangle and renderer budgets, 30 fps frame-rate cap, and background pause suspension.
    /// </summary>
    public sealed class TownPerformanceBudgetTests
    {
        /// <summary>Root GameObject created per test and destroyed on teardown.</summary>
        private GameObject? _host;

        /// <summary>Saved <see cref="Application.targetFrameRate"/> restored on teardown.</summary>
        private int _savedTargetFrameRate;

        /// <summary>Saved <see cref="Application.runInBackground"/> restored on teardown.</summary>
        private bool _savedRunInBackground;

        /// <summary>Captures initial Unity settings before each test.</summary>
        [SetUp]
        public void CaptureSettings()
        {
            _savedTargetFrameRate = Application.targetFrameRate;
            _savedRunInBackground = Application.runInBackground;
        }

        /// <summary>Cleans up test objects and restores Unity settings.</summary>
        [TearDown]
        public void CleanUp()
        {
            if (_host != null)
            {
                Object.DestroyImmediate(_host);
                _host = null;
            }

            Application.targetFrameRate = _savedTargetFrameRate;
            Application.runInBackground = _savedRunInBackground;
        }

        /// <summary><see cref="GameRoot"/> caps frame rate at 30 fps, disables run-in-background, and pauses the world on backgrounding (M1-14).</summary>
        [UnityTest]
        public IEnumerator GameRoot_Sets30FpsCap_DisablesRunInBackground_AndPausesWorld()
        {
            _host = new GameObject("GameRootBudgetTest");
            var root = _host.AddComponent<GameRoot>();
            yield return null;

            CityWorld? world = _host.GetComponentInChildren<CityWorld>(true);
            Assert.That(Application.targetFrameRate, Is.EqualTo(PerformanceBudgets.TargetFrameRate));
            Assert.That(Application.runInBackground, Is.False);
            Assert.That(world, Is.Not.Null);
            Assert.That(world!.enabled, Is.True);

            MethodInfo? pauseMethod = typeof(GameRoot).GetMethod("OnApplicationPause", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(pauseMethod, Is.Not.Null);

            pauseMethod!.Invoke(root, new object[] { true });
            Assert.That(world.enabled, Is.False);

            pauseMethod.Invoke(root, new object[] { false });
            Assert.That(world.enabled, Is.True);
        }

        /// <summary>An idle populated town stays within the per-frame managed allocation budget across steady-state frames (M1-14).</summary>
        [UnityTest]
        public IEnumerator IdleTown_SteadyState_AllocationsPerFrameStayUnderBudget()
        {
            _host = new GameObject("IdleTownBudgetTest");
            var world = _host.AddComponent<CityWorld>();
            world.ShowGrid(new CityGrid(24, 16));
            CityState city = BuildLargeTownState(16, 24, 16);
            world.ShowCity(city);

            // Warm up caches and first-frame allocations.
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }

            const int sampleFrames = 15;
            long totalAllocated = 0;
            using (var gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"))
            {
                for (int i = 0; i < sampleFrames; i++)
                {
                    yield return null;
                    if (gcAlloc.Valid)
                    {
                        totalAllocated += gcAlloc.LastValue;
                    }
                }
            }

            long bytesPerFrame = totalAllocated / sampleFrames;
            Assert.That(
                bytesPerFrame,
                Is.LessThanOrEqualTo(PerformanceBudgets.MaxIdleAllocBytesPerFrame),
                $"Idle town allocated {bytesPerFrame} B/frame (budget {PerformanceBudgets.MaxIdleAllocBytesPerFrame} B/frame).");
        }

        /// <summary>The largest finished Era I town stays under the triangle, renderer, and unique-material budgets (M1-14).</summary>
        [UnityTest]
        public IEnumerator LargestFinishedTown_TrianglesAndRenderers_StayUnderBudget()
        {
            _host = new GameObject("MaxTownBudgetTest");
            var world = _host.AddComponent<CityWorld>();
            world.ShowGrid(new CityGrid(36, 28));
            CityState city = BuildLargeTownState(48, 36, 28);
            world.ShowCity(city);
            yield return null;

            MeshFilter[] filters = _host.GetComponentsInChildren<MeshFilter>(false);
            int totalTriangles = 0;
            int activeRenderers = 0;
            var uniqueMaterials = new HashSet<Material>();

            for (int i = 0; i < filters.Length; i++)
            {
                MeshRenderer? renderer = filters[i].GetComponent<MeshRenderer>();
                if (renderer == null || !renderer.enabled || filters[i].sharedMesh == null)
                {
                    continue;
                }

                activeRenderers++;
                Mesh mesh = filters[i].sharedMesh;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    totalTriangles += (int)(mesh.GetIndexCount(s) / 3);
                }

                Material[] mats = renderer.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null)
                    {
                        uniqueMaterials.Add(mats[m]);
                    }
                }
            }

            Assert.That(totalTriangles, Is.GreaterThan(0));
            Assert.That(
                totalTriangles,
                Is.LessThanOrEqualTo(PerformanceBudgets.MaxTownTriangles),
                $"Max town triangles={totalTriangles} exceeds budget {PerformanceBudgets.MaxTownTriangles}.");
            Assert.That(
                activeRenderers,
                Is.LessThanOrEqualTo(PerformanceBudgets.MaxTownRenderers),
                $"Max town renderers={activeRenderers} exceeds budget {PerformanceBudgets.MaxTownRenderers}.");
            Assert.That(
                uniqueMaterials.Count,
                Is.LessThanOrEqualTo(PerformanceBudgets.MaxTownUniqueMaterials),
                $"Max town unique materials={uniqueMaterials.Count} exceeds budget {PerformanceBudgets.MaxTownUniqueMaterials}.");
        }

        /// <summary>Builds a finished Era I town with <paramref name="buildingCount"/> max-level buildings spaced across the grid.</summary>
        private static CityState BuildLargeTownState(int buildingCount, int width, int height)
        {
            string[] types = { BuildingLooks.House, BuildingLooks.Woodcutter, BuildingLooks.Sawmill, BuildingLooks.TradingPost };
            var buildings = new List<Building>(buildingCount);
            int placed = 0;

            for (int y = 2; y < height - 2 && placed < buildingCount; y += 3)
            {
                for (int x = 2; x < width - 2 && placed < buildingCount; x += 3)
                {
                    string typeId = types[placed % types.Length];
                    buildings.Add(new Building(placed + 1, new BuildingTypeId(typeId), x, y, 3, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0));
                    placed++;
                }
            }

            return new CityState(0, 1, placed + 1, 0, buildings, new List<ResearchId>(), null);
        }
    }
}
