#nullable enable

using System;
using CityBuilder.Client.Presentation.Tutorial;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Tutorial
{
    /// <summary>
    /// EditMode tests for <see cref="NotificationPromptModel"/> (M1-10 part C): triggers once when a long research (&gt; 15 min)
    /// is underway and never for short research or after it was already asked.
    /// </summary>
    public sealed class NotificationPromptModelTests
    {
        /// <summary>Real Era I content.</summary>
        private GameContent _content = null!;

        /// <summary>Loads Era I content.</summary>
        [SetUp]
        public void SetUp()
        {
            _content = Content();
        }

        /// <summary>No active research does not trigger the notification prompt.</summary>
        [Test]
        public void NoActiveResearch_DoesNotPrompt()
        {
            CityState city = CityFactory.CreateStarterCity(_content);
            Assert.That(NotificationPromptModel.ShouldPrompt(_content, city, alreadyAsked: false), Is.False);
        }

        /// <summary>Short research (trade_charter, 180 s) does not trigger the notification prompt.</summary>
        [Test]
        public void ShortResearch_DoesNotPrompt()
        {
            var city = new CityState(
                0,
                1,
                1,
                1000,
                Array.Empty<Building>(),
                Array.Empty<ResearchId>(),
                new ActiveResearch(new ResearchId("trade_charter"), 0, 180));

            Assert.That(NotificationPromptModel.ShouldPrompt(_content, city, alreadyAsked: false), Is.False);
        }

        /// <summary>First long research (sharp_axes, 1800 s) triggers the prompt once and stops once alreadyAsked is true.</summary>
        [Test]
        public void LongResearch_PromptsOnceThenStops()
        {
            var city = new CityState(
                0,
                1,
                1,
                1000,
                Array.Empty<Building>(),
                Array.Empty<ResearchId>(),
                new ActiveResearch(new ResearchId("sharp_axes"), 0, 1800));

            Assert.That(NotificationPromptModel.ShouldPrompt(_content, city, alreadyAsked: false), Is.True);
            Assert.That(NotificationPromptModel.ShouldPrompt(_content, city, alreadyAsked: true), Is.False);
        }
    }
}
