#nullable enable

using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Presentation.Life;
using NUnit.Framework;
using UnityEngine;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Life
{
    /// <summary>
    /// Verifies the five accepted <c>AR-M1-08</c> ambient FBX models (<c>villager</c>, <c>villager_b</c>, <c>hen</c>, <c>goat</c>, <c>dog</c>):
    /// each loads from <c>Resources</c>, stays within 600 triangles, and carries a valid <see cref="MotionRig"/> walk cycle (M1-08 part C).
    /// </summary>
    public sealed class AmbientModelAssetsTests
    {
        /// <summary>Checks model availability, triangle budget, and <see cref="MotionRig"/> animation for each ambient model.</summary>
        [TestCase("villager", 4)]
        [TestCase("villager_b", 4)]
        [TestCase("hen", 2)]
        [TestCase("goat", 4)]
        [TestCase("dog", 4)]
        public void AmbientModel_LoadsWithinBudgetAndHasMotionRig(string modelId, int expectedParts)
        {
            string path = AmbientModelPaths.CommonFolder + modelId;
            GameObject? prefab = Resources.Load<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, $"Expected ambient model at Resources/{path}");

            int triangles = 0;
            foreach (MeshFilter filter in prefab!.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh != null)
                {
                    triangles += filter.sharedMesh.triangles.Length / 3;
                }
            }

            Assert.That(triangles, Is.InRange(1, LifeConfig.Default.MaxModelTriangles), $"{modelId} triangle count {triangles} exceeds {LifeConfig.Default.MaxModelTriangles}.");

            GameObject instance = Object.Instantiate(prefab);
            try
            {
                MotionRig? rig = MotionRig.Find(instance.transform);
                Assert.That(rig, Is.Not.Null, $"{modelId} must have a MotionRig walk cycle.");
                Assert.That(rig!.Count, Is.EqualTo(expectedParts), $"{modelId} moving part count mismatch.");

                Transform part0 = rig.PartAt(0);
                Quaternion restRot = part0.localRotation;
                rig.Advance(0.15f, 1f);
                Assert.That(Quaternion.Angle(restRot, part0.localRotation), Is.GreaterThan(0.1f), $"{modelId} first moving part should rotate during walk cycle.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
