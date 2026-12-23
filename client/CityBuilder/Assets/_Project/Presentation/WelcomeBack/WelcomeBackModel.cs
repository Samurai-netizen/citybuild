#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Research;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.WelcomeBack
{
    /// <summary>
    /// What the welcome-back report says (M0-53, localized in M1-07): the title, what was produced and used per item, which buildings
    /// were built or upgraded, and which research finished and what it does.
    /// </summary>
    public sealed class WelcomeBackModel
    {
        /// <summary>The shortest absence that is reported, in real seconds: five minutes.</summary>
        public const long ThresholdSeconds = 300;

        /// <summary>The line shown when nothing was produced, used or finished in the time away.</summary>
        public static string NothingHappenedText => Loc.Get("welcome.nothing_happened");

        /// <summary>The heading of the items the city made.</summary>
        public static string ProducedHeading => Loc.Get("welcome.heading.produced");

        /// <summary>The heading of the items production took.</summary>
        public static string UsedHeading => Loc.Get("welcome.heading.used");

        /// <summary>The heading of the goods couriers and trip workers took out of stores.</summary>
        public static string MovedHeading => Loc.Get("welcome.heading.moved");

        /// <summary>The heading of the goods couriers and trip workers put into buildings and projects.</summary>
        public static string DeliveredHeading => Loc.Get("welcome.heading.delivered");

        /// <summary>The heading of the couriers' working time and tiredness.</summary>
        public static string CouriersHeading => Loc.Get("welcome.heading.couriers");

        /// <summary>The text of the report's main button when couriers spent stamina.</summary>
        public static string ReenergizeText => Loc.Get("courier.reenergize");

        /// <summary>The heading of the finished constructions and upgrades.</summary>
        public static string BuildingsHeading => Loc.Get("welcome.heading.buildings");

        /// <summary>The heading of the finished research.</summary>
        public static string ResearchHeading => Loc.Get("welcome.heading.research");

        /// <summary>The heading of the Chronicle goals completed while away.</summary>
        public static string ChronicleHeading => Loc.Get("welcome.heading.chronicle");

        /// <summary>Seconds in a minute: unit of time, not a game number.</summary>
        private const long SecondsPerMinute = 60;

        /// <summary>Seconds in an hour.</summary>
        private const long SecondsPerHour = 3600;

        /// <summary>Creates the model; <see cref="Create"/> is the way in.</summary>
        private WelcomeBackModel(string title, IReadOnlyList<WelcomeBackSection> sections, bool canReenergize, bool requiresReenergize)
        {
            Title = title;
            Sections = sections;
            CanReenergize = canReenergize;
            RequiresReenergize = requiresReenergize;
        }

        /// <summary>The title, such as <c>While you were away (7 h 12 m)</c>.</summary>
        public string Title { get; }

        /// <summary>The blocks that have something to say; empty when nothing happened.</summary>
        public IReadOnlyList<WelcomeBackSection> Sections { get; }

        /// <summary>Whether the report offers <see cref="ReenergizeText"/>.</summary>
        public bool CanReenergize { get; }

        /// <summary>Whether the town requires its tired couriers re-energized before continuing.</summary>
        public bool RequiresReenergize { get; }

        /// <summary>Whether there is no section: <see cref="NothingHappenedText"/> is shown instead.</summary>
        public bool IsEmpty => Sections.Count == 0;

        /// <summary>Makes the report of <paramref name="snapshot"/>, or returns null when there is nothing to report.</summary>
        public static WelcomeBackModel? Create(GameContent content, CitySnapshot snapshot, int timeScale)
        {
            if (content == null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (timeScale < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(timeScale), timeScale, "The time scale must be at least 1.");
            }

            SettlementSummary? settlement = snapshot.Settlement;
            if (settlement == null || settlement.ElapsedSeconds < ThresholdSeconds * timeScale)
            {
                return null;
            }

            var sections = new List<WelcomeBackSection>();
            AddSection(sections, ProducedHeading, Quantities(content, settlement.Produced));
            AddSection(sections, UsedHeading, Quantities(content, settlement.Consumed));
            AddSection(sections, MovedHeading, Quantities(content, settlement.Moved));
            AddSection(sections, DeliveredHeading, Quantities(content, settlement.Delivered));
            CityState city = snapshot.CopyCity();
            AddSection(sections, CouriersHeading, CourierLines(content, city, settlement, snapshot.Clock));
            AddSection(sections, BuildingsHeading, BuildingLines(content, city, settlement.CompletedBuildings));
            AddSection(sections, ResearchHeading, ResearchLines(content, settlement.CompletedResearch));
            AddSection(sections, ChronicleHeading, GoalLines(content, settlement.CompletedGoals));
            bool canReenergize = settlement.CourierSeconds > 0 || settlement.TiredCouriers.Count > 0;
            return new WelcomeBackModel(Loc.Format("welcome.title", Duration(settlement.ElapsedSeconds)), sections, canReenergize, settlement.TiredCouriers.Count > 0);
        }

        /// <summary>The couriers' lines: longest working time and tired couriers.</summary>
        private static List<string> CourierLines(GameContent content, CityState city, SettlementSummary settlement, long clockNow)
        {
            var lines = new List<string>();
            if (settlement.CourierSeconds > 0)
            {
                lines.Add(Loc.Format("welcome.couriers_worked", Duration(settlement.CourierSeconds)));
            }

            long start = clockNow - settlement.ElapsedSeconds;
            foreach (TiredCourier tired in settlement.TiredCouriers)
            {
                string station = city.TryGetBuilding(tired.StationId, out Building? building)
                    ? Loc.BuildingName(content, building.TypeId)
                    : Loc.Format("welcome.station_fallback", tired.StationId.ToString(CultureInfo.InvariantCulture));
                lines.Add(Loc.Format(
                    "welcome.courier_tired",
                    tired.Slot.ToString(CultureInfo.InvariantCulture),
                    station,
                    Duration(Math.Max(0, tired.At - start))));
            }

            return lines;
        }

        /// <summary>Adds the section unless it has no line.</summary>
        private static void AddSection(List<WelcomeBackSection> sections, string heading, List<string> lines)
        {
            if (lines.Count > 0)
            {
                sections.Add(new WelcomeBackSection(heading, lines));
            }
        }

        /// <summary><c>960 Logs</c> for each item, in the order the server sent them.</summary>
        private static List<string> Quantities(GameContent content, IReadOnlyList<KeyValuePair<ItemId, long>> items)
        {
            var lines = new List<string>(items.Count);
            foreach (KeyValuePair<ItemId, long> item in items)
            {
                lines.Add(item.Value.ToString(CultureInfo.InvariantCulture) + " " + ItemText.ItemName(content, item.Key));
            }

            return lines;
        }

        /// <summary>Completed constructions and upgrades, grouped with ×N when identical.</summary>
        private static List<string> BuildingLines(GameContent content, CityState city, IReadOnlyList<int> completed)
        {
            var sentences = new List<string>();
            var counts = new Dictionary<string, int>();
            foreach (int id in completed)
            {
                if (!city.TryGetBuilding(id, out Building? building))
                {
                    continue;
                }

                string name = Loc.BuildingName(content, building.TypeId);
                string sentence = building.Level <= 1
                    ? Loc.Format("welcome.building_built", name)
                    : Loc.Format("welcome.building_upgraded", name, building.Level.ToString(CultureInfo.InvariantCulture));
                if (counts.TryGetValue(sentence, out int count))
                {
                    counts[sentence] = count + 1;
                }
                else
                {
                    counts[sentence] = 1;
                    sentences.Add(sentence);
                }
            }

            var lines = new List<string>(sentences.Count);
            foreach (string sentence in sentences)
            {
                int count = counts[sentence];
                lines.Add(count == 1 ? sentence : sentence + " ×" + count.ToString(CultureInfo.InvariantCulture));
            }

            return lines;
        }

        /// <summary>Completed research lines with localized names and effects.</summary>
        private static List<string> ResearchLines(GameContent content, IReadOnlyList<ResearchId> completed)
        {
            var lines = new List<string>(completed.Count);
            foreach (ResearchId id in completed)
            {
                if (!content.TryGetResearch(id, out ResearchDefinition? definition))
                {
                    lines.Add(id.Value);
                    continue;
                }

                string name = Loc.ResearchName(content, id);
                string effect = ResearchEffectText.Of(content, definition);
                lines.Add(effect.Length == 0 ? name : name + " — " + effect);
            }

            return lines;
        }

        /// <summary>Completed Chronicle goals with reward-ready suffix.</summary>
        private static List<string> GoalLines(GameContent content, IReadOnlyList<GoalId> completed)
        {
            string suffix = Loc.Get("welcome.reward_ready_suffix");
            var lines = new List<string>(completed.Count);
            foreach (GoalId id in completed)
            {
                lines.Add(content.TryGetGoal(id, out GoalDefinition? goal) ? GoalText.Of(content, goal) + suffix : id.Value);
            }

            return lines;
        }

        /// <summary>A span as hours and minutes with a space before the unit (<c>7 h 12 m</c> / <c>7 ч 12 м</c>).</summary>
        private static string Duration(long seconds)
        {
            string unitH = Loc.Get("time.unit.h");
            string unitM = Loc.Get("time.unit.m");
            string unitS = Loc.Get("time.unit.s");
            if (seconds < SecondsPerMinute)
            {
                return Math.Max(0, seconds).ToString(CultureInfo.InvariantCulture) + " " + unitS;
            }

            long hours = seconds / SecondsPerHour;
            long minutes = seconds % SecondsPerHour / SecondsPerMinute;
            string hourText = hours > 0 ? hours.ToString(CultureInfo.InvariantCulture) + " " + unitH : string.Empty;
            string minuteText = minutes > 0 ? minutes.ToString(CultureInfo.InvariantCulture) + " " + unitM : string.Empty;
            return hourText.Length > 0 && minuteText.Length > 0 ? hourText + " " + minuteText : hourText + minuteText;
        }
    }
}
