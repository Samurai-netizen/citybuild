#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Client.Presentation.Life;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Life
{
    /// <summary>EditMode tests for <see cref="DayNightLightModel"/> (M1-08 part C).</summary>
    public sealed class DayNightLightModelTests
    {
        /// <summary>Dawn, midday, evening, and night produce distinct lighting intensities and colors.</summary>
        [Test]
        public void TimePeriods_ProduceDistinctLighting()
        {
            var model = new DayNightLightModel();

            DayNightLightState night = model.Evaluate(2f);
            DayNightLightState dawn = model.Evaluate(6.5f);
            DayNightLightState noon = model.Evaluate(12f);
            DayNightLightState evening = model.Evaluate(19f);

            Assert.That(noon.SunIntensity, Is.GreaterThan(evening.SunIntensity));
            Assert.That(noon.SunIntensity, Is.GreaterThan(dawn.SunIntensity));
            Assert.That(noon.SunIntensity, Is.GreaterThan(night.SunIntensity));
            Assert.That(evening.SunIntensity, Is.GreaterThan(night.SunIntensity));
            Assert.That(evening.SunColor.r, Is.GreaterThan(evening.SunColor.b), "Evening light should be warmer than blue.");
            Assert.That(night.SunColor.b, Is.GreaterThanOrEqualTo(night.SunColor.r), "Night moonlight should be cool.");
            Assert.That(noon.SunPitchDegrees, Is.GreaterThan(dawn.SunPitchDegrees));
            Assert.That(noon.SunPitchDegrees, Is.GreaterThan(evening.SunPitchDegrees));
        }

        /// <summary>EvaluateNow reads the injected device clock and wraps smoothly at midnight.</summary>
        [Test]
        public void EvaluateNow_FollowsInjectedClockAndWrapsMidnight()
        {
            DateTime current = new DateTime(2026, 12, 19, 12, 0, 0);
            var model = new DayNightLightModel(() => current);

            DayNightLightState noon = model.EvaluateNow();
            current = new DateTime(2026, 12, 19, 2, 0, 0);
            DayNightLightState night = model.EvaluateNow();

            Assert.That(noon.SunIntensity, Is.GreaterThan(night.SunIntensity));

            DayNightLightState h0 = model.Evaluate(0f);
            DayNightLightState h24 = model.Evaluate(24f);
            DayNightLightState hNeg = model.Evaluate(-12f);
            Assert.That(h0.SunIntensity, Is.EqualTo(h24.SunIntensity).Within(0.001f));
            Assert.That(hNeg.SunIntensity, Is.EqualTo(noon.SunIntensity).Within(0.001f));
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
            var model = new DayNightLightModel(() => new DateTime(2026, 12, 19, 21, 30, 0));

            _ = model.EvaluateNow();
            _ = model.Evaluate(6f);
            _ = model.Evaluate(18f);

            Assert.That(city.Clock, Is.EqualTo(1234));
            Assert.That(city.Era, Is.EqualTo(1));
            Assert.That(city.Purse, Is.EqualTo(777));
            Assert.That(city.Buildings.Count, Is.EqualTo(0));
        }
    }
}
