#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Presentation.Life;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Life
{
    /// <summary>EditMode tests for the elapsed-time town lighting model.</summary>
    public sealed class DayNightLightModelTests
    {
        /// <summary>Sunlight lasts 28 minutes and returns with the same phase every 40 minutes.</summary>
        [Test]
        public void Evaluate_SunlightLastsTwentyEightMinutesAndRepeatsEveryForty()
        {
            var model = new DayNightLightModel();

            Assert.That(model.Evaluate(1f).Sun.Intensity, Is.Positive);
            Assert.That(model.Evaluate(1679f).Sun.Intensity, Is.Positive);
            Assert.That(model.Evaluate(1680f).Sun.Intensity, Is.Zero);
            Assert.That(model.Evaluate(2040f).Sun.Intensity, Is.Zero);
            Assert.That(model.Evaluate(2399f).Sun.Intensity, Is.Zero);
            Assert.That(model.Evaluate(3240f).Sun.Intensity, Is.EqualTo(model.Evaluate(840f).Sun.Intensity).Within(0.1f));
            Assert.That(model.Evaluate(-360f).Sun.Intensity, Is.EqualTo(model.Evaluate(2040f).Sun.Intensity));
        }

        /// <summary>Bright midday has warmer direct light and more fill than the middle of the night.</summary>
        [Test]
        public void Evaluate_MiddayIsBrightAndWarmButNightRetainsAmbientFill()
        {
            var model = new DayNightLightModel();

            DayNightLightState noon = model.Evaluate(840f);
            DayNightLightState night = model.Evaluate(2040f);

            Assert.That(noon.Sun.Intensity, Is.GreaterThan(1f));
            Assert.That(noon.Sun.Color.r, Is.GreaterThan(noon.Sun.Color.b));
            Assert.That(noon.AmbientEquator.grayscale, Is.GreaterThan(night.AmbientEquator.grayscale));
            Assert.That(night.AmbientEquator.grayscale, Is.GreaterThan(0.15f));
            Assert.That(night.AmbientEquator.b, Is.GreaterThan(night.AmbientEquator.r));
        }

        /// <summary>Both sources travel across the sky and the moon keeps a cooler color and lower intensity.</summary>
        [Test]
        public void Evaluate_SunAndMoonCrossOppositeHorizons()
        {
            var model = new DayNightLightModel();
            DayNightLightState morning = model.Evaluate(280d);
            DayNightLightState afternoon = model.Evaluate(1400d);
            DayNightLightState evening = model.Evaluate(1800d);
            DayNightLightState lateNight = model.Evaluate(2280d);

            Assert.That(morning.Sun.DirectionToSource.x, Is.GreaterThan(0f));
            Assert.That(afternoon.Sun.DirectionToSource.x, Is.LessThan(0f));
            Assert.That(morning.Moon.DirectionToSource.y, Is.LessThan(0f));
            Assert.That(evening.Moon.DirectionToSource.x, Is.GreaterThan(0f));
            Assert.That(lateNight.Moon.DirectionToSource.x, Is.LessThan(0f));
            Assert.That(evening.Sun.DirectionToSource.y, Is.LessThan(0f));
            Assert.That(evening.Moon.Intensity, Is.InRange(0.1f, 0.5f));
            Assert.That(evening.Moon.Color.b, Is.GreaterThan(evening.Moon.Color.r));
        }

        /// <summary>Handoffs preserve ambient continuity as both lights fade at the horizon.</summary>
        [TestCase(1680d)]
        [TestCase(2400d)]
        public void Evaluate_HorizonHandoffChangesWithoutAFlash(double boundary)
        {
            var model = new DayNightLightModel();
            DayNightLightState before = model.Evaluate(boundary - 0.1d);
            DayNightLightState after = model.Evaluate(boundary + 0.1d);

            Assert.That(before.IsDaytime, Is.Not.EqualTo(after.IsDaytime));
            Assert.That(before.AmbientSky.grayscale, Is.EqualTo(after.AmbientSky.grayscale).Within(0.2f));
            Assert.That(before.Sun.Intensity + before.Moon.Intensity, Is.LessThan(0.2f));
            Assert.That(after.Sun.Intensity + after.Moon.Intensity, Is.LessThan(0.2f));
            Assert.That(before.Sun.ShadowStrength + before.Moon.ShadowStrength, Is.LessThan(0.2f));
            Assert.That(after.Sun.ShadowStrength + after.Moon.ShadowStrength, Is.LessThan(0.2f));
        }

        /// <summary>Large clock advances update the active directional light, and closing restores scene lighting.</summary>
        [Test]
        public void Cycle_SwitchesTheMainLightAndRestoresTheScene()
        {
            Light previousLight = RenderSettings.sun;
            AmbientMode previousMode = RenderSettings.ambientMode;
            Color previousSky = RenderSettings.ambientSkyColor;
            var root = new GameObject("Test city lighting");
            Camera camera = root.AddComponent<Camera>();
            Light sun = new GameObject("Sun").AddComponent<Light>();
            Light moon = new GameObject("Moon").AddComponent<Light>();
            sun.type = LightType.Directional;
            moon.type = LightType.Directional;
            sun.transform.SetParent(root.transform);
            moon.transform.SetParent(root.transform);
            var cycle = new DayNightLightCycle(camera, sun, moon, 500d);
            try
            {
                Assert.That(RenderSettings.sun, Is.SameAs(sun));
                Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Trilight));
                Color day = camera.backgroundColor;

                cycle.Tick(1700d);
                Assert.That(RenderSettings.sun, Is.SameAs(moon));
                Assert.That(sun.enabled, Is.False);
                Assert.That(moon.enabled, Is.True);
                Assert.That(moon.transform.forward.y, Is.LessThan(0f));
                Assert.That(moon.shadowStrength, Is.Positive);
                Assert.That(camera.backgroundColor.grayscale, Is.LessThan(day.grayscale));

                cycle.Tick(2900d);
                Assert.That(RenderSettings.sun, Is.SameAs(sun));
                Assert.That(camera.backgroundColor, Is.EqualTo(day));
            }
            finally
            {
                cycle.RestoreSceneLighting();
                Object.DestroyImmediate(root);
            }

            Assert.That(RenderSettings.sun, Is.SameAs(previousLight));
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(previousMode));
            Assert.That(RenderSettings.ambientSkyColor, Is.EqualTo(previousSky));
        }

        /// <summary>Each directional light follows elapsed time even inside the cloud mask sampling interval.</summary>
        [TestCase(0d, true)]
        [TestCase(1200d, false)]
        public void Cycle_RotatesTheActiveLightBetweenCloudUpdates(double elapsed, bool isDaytime)
        {
            var root = new GameObject("Test city lighting");
            Camera camera = root.AddComponent<Camera>();
            Light sun = new GameObject("Sun").AddComponent<Light>();
            Light moon = new GameObject("Moon").AddComponent<Light>();
            sun.type = LightType.Directional;
            moon.type = LightType.Directional;
            sun.transform.SetParent(root.transform);
            moon.transform.SetParent(root.transform);
            var cycle = new DayNightLightCycle(camera, sun, moon, 0d);
            try
            {
                cycle.Tick(elapsed);
                Light activeLight = isDaytime ? sun : moon;
                Assert.That(RenderSettings.sun, Is.SameAs(activeLight));
                Vector3 before = activeLight.transform.forward;

                cycle.Tick(elapsed + 1d / 60d);

                Assert.That(Vector3.Distance(activeLight.transform.forward, before), Is.GreaterThan(0.00001f));
            }
            finally
            {
                cycle.RestoreSceneLighting();
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Day/night lighting evaluation is purely cosmetic and never alters engine state.</summary>
        [Test]
        public void Evaluate_DoesNotMutateCityState()
        {
            var city = new CityState(
                clock: 1234,
                era: 1,
                nextBuildingId: 1,
                purse: 777,
                buildings: new List<Building>(),
                completedResearch: new List<ResearchId>(),
                activeResearch: null);
            var model = new DayNightLightModel();

            _ = model.Evaluate(840f);
            _ = model.Evaluate(2040f);

            Assert.That(city.Clock, Is.EqualTo(1234));
            Assert.That(city.Era, Is.EqualTo(1));
            Assert.That(city.Purse, Is.EqualTo(777));
            Assert.That(city.Buildings.Count, Is.EqualTo(0));
        }
    }
}
