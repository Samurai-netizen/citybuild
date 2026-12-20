#nullable enable

using System;
using CityBuilder.Client.Presentation.Hud;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Notifications;
using CityBuilder.Client.Core;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using static CityBuilder.Client.Tests.EditMode.Presentation.Chronicle.ChronicleTestData;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Notifications
{
    /// <summary>
    /// EditMode tests for <see cref="NextEventStripModel"/> and <see cref="HudModel.NextEventText"/> (M1-11 part C):
    /// earliest upcoming event selection, countdown updates as the city clock ticks, hiding when empty/elapsed,
    /// and HUD model change notifications.
    /// </summary>
    public sealed class NextEventStripTests
    {
        /// <summary>Reference timestamp for test events.</summary>
        private static readonly DateTimeOffset Noon = new DateTimeOffset(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

        /// <summary>Sets English localization before each test.</summary>
        [SetUp]
        public void SetUp()
        {
            Loc.SetLanguage(Language.En);
        }

        /// <summary>Picks the earliest upcoming event after the current city clock and formats it with countdown.</summary>
        [Test]
        public void Format_PicksEarliestUpcomingEvent_AndFormatsCountdown()
        {
            var events = new[]
            {
                new PlannedEvent(NotificationKind.CaravanArrived, 900, Noon.AddSeconds(900), NotificationTarget.Orders, 0, "Caravan", "A caravan has arrived."),
                new PlannedEvent(NotificationKind.ResearchDone, 300, Noon.AddSeconds(300), NotificationTarget.Research, 0, "Research", "Sharp Axes research is done."),
                new PlannedEvent(NotificationKind.ConstructionDone, 100, Noon.AddSeconds(100), NotificationTarget.Building, 5, "Construction", "Woodcutter is finished."),
            };

            string text = NextEventStripModel.Format(events, currentCityClock: 120);

            Assert.That(text, Does.Contain("Sharp Axes research is done."));
            Assert.That(text, Does.Contain("3m"));
            Assert.That(text, Does.StartWith("Next: "));
        }

        /// <summary>Returns empty string when there are no events or every planned event has already passed.</summary>
        [Test]
        public void Format_ReturnsEmpty_WhenNoUpcomingEvents()
        {
            Assert.That(NextEventStripModel.Format(Array.Empty<PlannedEvent>(), 0), Is.EqualTo(string.Empty));
            Assert.That(NextEventStripModel.Format(null, 0), Is.EqualTo(string.Empty));

            var past = new[]
            {
                new PlannedEvent(NotificationKind.ResearchDone, 300, Noon.AddSeconds(300), NotificationTarget.Research, 0, "Research", "Done."),
            };
            Assert.That(NextEventStripModel.Format(past, currentCityClock: 300), Is.EqualTo(string.Empty));
            Assert.That(NextEventStripModel.Format(past, currentCityClock: 400), Is.EqualTo(string.Empty));
        }

        /// <summary>Countdown decreases as the displayed city clock advances, and respects Russian localization.</summary>
        [Test]
        public void Format_UpdatesWithClock_AndLocalizesInRussian()
        {
            var events = new[]
            {
                new PlannedEvent(NotificationKind.ResearchDone, 600, Noon.AddSeconds(600), NotificationTarget.Research, 0, "Исследование", "Топоры готовы."),
            };

            Loc.SetLanguage(Language.Ru);
            string atStart = NextEventStripModel.Format(events, currentCityClock: 0);
            string halfway = NextEventStripModel.Format(events, currentCityClock: 300);

            Assert.That(atStart, Does.StartWith("Далее: "));
            Assert.That(atStart, Is.Not.EqualTo(halfway));
            Assert.That(halfway, Does.Contain("5"));
        }

        /// <summary><see cref="HudModel.SetNextEvent"/> raises Changed only when the formatted text actually changes.</summary>
        [Test]
        public void HudModel_SetNextEvent_RaisesChangedOnlyOnDiff()
        {
            var city = new CityState(
                clock: 0,
                era: 1,
                nextBuildingId: 1,
                purse: 100,
                buildings: Array.Empty<Building>(),
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: null);
            var model = new HudModel(Content(), city, ConnectionState.Connected);
            int changes = 0;
            model.Changed += () => changes++;

            model.SetNextEvent("Next: Research · 5m");
            Assert.That(model.NextEventText, Is.EqualTo("Next: Research · 5m"));
            Assert.That(changes, Is.EqualTo(1));

            model.SetNextEvent("Next: Research · 5m");
            Assert.That(changes, Is.EqualTo(1));

            model.SetNextEvent(string.Empty);
            Assert.That(model.NextEventText, Is.EqualTo(string.Empty));
            Assert.That(changes, Is.EqualTo(2));
        }
    }
}
