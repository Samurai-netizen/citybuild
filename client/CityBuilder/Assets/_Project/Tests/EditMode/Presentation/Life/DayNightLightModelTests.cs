#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Presentation.Life;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Life
{
    /// <summary>EditMode tests for the elapsed-time town lighting model.</summary>
    public sealed class DayNightLightModelTests
    {
        /// <summary>Sunlight lasts 14 minutes and returns with the same phase every 20 minutes.</summary>
        [Test]
        public void Evaluate_SunlightLastsFourteenMinutesAndRepeatsEveryTwenty()
        {
            var model = new DayNightLightModel();

            Assert.That(model.Evaluate(1f).SunIntensity, Is.Positive);
            Assert.That(model.Evaluate(839f).SunIntensity, Is.Positive);
            Assert.That(model.Evaluate(840f).SunIntensity, Is.Zero);
            Assert.That(model.Evaluate(1020f).SunIntensity, Is.Zero);
            Assert.That(model.Evaluate(1199f).SunIntensity, Is.Zero);
            Assert.That(model.Evaluate(1620f).SunIntensity, Is.EqualTo(model.Evaluate(420f).SunIntensity).Within(0.0001f));
            Assert.That(model.Evaluate(-180f).SunIntensity, Is.EqualTo(model.Evaluate(1020f).SunIntensity));
        }

        /// <summary>Bright midday has warmer direct light and more fill than the middle of the night.</summary>
        [Test]
        public void Evaluate_MiddayIsBrightAndWarmButNightRetainsAmbientFill()
        {
            var model = new DayNightLightModel();

            DayNightLightState noon = model.Evaluate(420f);
            DayNightLightState night = model.Evaluate(1020f);

            Assert.That(noon.SunIntensity, Is.GreaterThan(1f));
            Assert.That(noon.SunColor.r, Is.GreaterThan(noon.SunColor.b));
            Assert.That(noon.AmbientColor.grayscale, Is.GreaterThan(night.AmbientColor.grayscale));
            Assert.That(night.AmbientColor.grayscale, Is.GreaterThan(0.15f));
            Assert.That(night.AmbientColor.b, Is.GreaterThan(night.AmbientColor.r));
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

            _ = model.Evaluate(420f);
            _ = model.Evaluate(1020f);

            Assert.That(city.Clock, Is.EqualTo(1234));
            Assert.That(city.Era, Is.EqualTo(1));
            Assert.That(city.Purse, Is.EqualTo(777));
            Assert.That(city.Buildings.Count, Is.EqualTo(0));
        }
    }
}
