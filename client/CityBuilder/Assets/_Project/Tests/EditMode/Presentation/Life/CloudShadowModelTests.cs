#nullable enable

using CityBuilder.Client.Presentation.Life;
using NUnit.Framework;
using UnityEngine;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Life
{
    /// <summary>Checks world-space drift, the periodic mask and the daylight fade in CR-0027.</summary>
    public sealed class CloudShadowModelTests
    {
        /// <summary>Both layers drift in the same direction with a visible speed difference.</summary>
        [Test]
        public void DriftAt_MovesBothLayersAlongTheSameHeading()
        {
            Vector4 offsets = CloudShadowModel.DriftAt(60d) - CloudShadowModel.DriftAt(30d);
            Vector2 first = new Vector2(offsets.x, offsets.y);
            Vector2 second = new Vector2(offsets.z, offsets.w);

            Assert.That(Vector2.Dot(first.normalized, second.normalized), Is.EqualTo(1f).Within(0.0001f));
            // Measure in world units because the two noise layers have different cell sizes.
            Assert.That(second.magnitude * 7f, Is.GreaterThan(first.magnitude * 8f * 1.3f));
            Assert.That(first.magnitude * 8f / 30f, Is.InRange(0.1f, 0.35f));
        }

        /// <summary>Each layer wraps by whole periods, so the repeating shader sees continuous motion.</summary>
        [TestCase(1600d, 0)]
        [TestCase(960d, 2)]
        public void DriftAt_WrapsSeamlessly(double period, int layer)
        {
            Vector4 before = CloudShadowModel.DriftAt(period - 0.1d);
            Vector4 after = CloudShadowModel.DriftAt(period + 0.1d);
            for (int axis = layer; axis < layer + 2; axis++)
            {
                float distance = Mathf.Repeat(after[axis] - before[axis] + 8f, 16f) - 8f;
                Assert.That(distance, Is.GreaterThan(0f).And.LessThan(0.01f));
            }
        }

        /// <summary>Cosmetic drift continues past the 20-minute town lighting cycle.</summary>
        [Test]
        public void DriftAt_DoesNotResetWithDayNightCycle()
        {
            Assert.That(CloudShadowModel.DriftAt(1200d), Is.Not.EqualTo(CloudShadowModel.DriftAt(0d)));
        }

        /// <summary>Cloud shade grows gradually above the horizon and leaves some direct sunlight at full strength.</summary>
        [Test]
        public void StrengthAt_FadesAtLowSunAndDisappearsAtNight()
        {
            float night = CloudShadowModel.StrengthAt(-0.2f);
            float horizon = CloudShadowModel.StrengthAt(0f);
            float lowSun = CloudShadowModel.StrengthAt(0.32f);
            float highSun = CloudShadowModel.StrengthAt(0.8f);

            Assert.That(night, Is.Zero);
            Assert.That(horizon, Is.Zero);
            Assert.That(lowSun, Is.GreaterThan(0f).And.LessThan(highSun));
            Assert.That(highSun, Is.InRange(0.3f, 0.65f));
            Assert.That(CloudShadowModel.StrengthAt(0.321f) - lowSun, Is.InRange(0f, 0.01f));
        }

        /// <summary>At both sides of the daylight arc, the cookie covers the expanded map and projects back to the same ground.</summary>
        [TestCase(160d)]
        [TestCase(680d)]
        public void Projection_CoversTheMapAndKeepsWorldCoordinates(double lightTime)
        {
            Vector3 direction = new DayNightLightModel().Evaluate(lightTime).Sun.DirectionToSource;
            Quaternion rotation = Quaternion.LookRotation(-direction);
            var position = new Vector3(3f, 2f, -4f);
            var size = new Vector2(36f, 28f);
            CloudShadowProjection projection = CloudShadowProjection.Create(size, position, rotation);

            foreach (float x in new[] { 0f, 18f, size.x })
            {
                foreach (float z in new[] { 0f, 14f, size.y })
                {
                    var point = new Vector3(x, 0f, z);
                    Vector3 lightPoint = Quaternion.Inverse(rotation) * (point - position);
                    Vector2 uv = (new Vector2(lightPoint.x, lightPoint.y) - projection.Offset) / projection.Size
                        + new Vector2(0.5f, 0.5f);
                    Vector2 ground = projection.GroundOrigin + projection.GroundAcross * uv.x + projection.GroundUp * uv.y;

                    Assert.That(uv.x, Is.InRange(0.05f, 0.95f));
                    Assert.That(uv.y, Is.InRange(0.05f, 0.95f));
                    Assert.That(Vector2.Distance(ground, new Vector2(x, z)), Is.LessThan(0.0001f));
                }
            }
        }
    }
}
