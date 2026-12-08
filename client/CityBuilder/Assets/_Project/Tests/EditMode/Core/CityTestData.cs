#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Tests.EditMode.Net;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Core
{
    /// <summary>
    /// What the city store and prediction tests share: the real content and snapshots of <c>Tests/Fixtures</c> in the engine's terms, and a text
    /// of every stored value of a city, so two cities compare exactly and a failure shows the difference.
    /// </summary>
    internal static class CityTestData
    {
        /// <summary>The real content of the fixtures, through the validating factory.</summary>
        public static GameContent Content()
        {
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(Fixtures.Read("content.json"))!;
            GameContentResult built = GameContentFactory.Create(ContentMapper.ToData(dto));
            Assert.That(built.IsValid, Is.True, "The content fixture must be valid.");
            return built.Content!;
        }

        /// <summary>The real content of the fixtures on an open grass map (<see cref="OnOpenGrass"/>), through the validating factory.</summary>
        public static GameContent OpenGrassContent()
        {
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(OnOpenGrass(Fixtures.Read("content.json")))!;
            GameContentResult built = GameContentFactory.Create(ContentMapper.ToData(dto));
            Assert.That(built.IsValid, Is.True, "The content fixture on open grass must be valid.");
            return built.Content!;
        }

        /// <summary>
        /// The content answer <paramref name="contentJson"/> on an open grass map (M1-03): every tile grass and in the start area A, but for the
        /// last tile of the last two rows, which keep the areas B and C so the research that opens them stays valid. For tests laid out on the
        /// old 8 × 8 grass grid whose subject is not the map: their walks and tiles mean what they did before the map.
        /// </summary>
        /// <param name="contentJson">A <c>GET /content</c> answer with a map.</param>
        /// <returns>The same answer with the open grass map.</returns>
        public static string OnOpenGrass(string contentJson)
        {
            string text = ReplaceRows(contentJson, "\"tiles\":[", (row, index, count) => new string('.', row.Length));
            return ReplaceRows(text, "\"areas\":[", (row, index, count) =>
            {
                char last = index == count - 2 ? 'B' : index == count - 1 ? 'C' : 'A';
                return new string('A', row.Length - 1) + last;
            });
        }

        /// <summary>Replaces each quoted row of the JSON array that starts with <paramref name="key"/> by what <paramref name="rowFor"/> makes of it.</summary>
        /// <param name="json">The JSON text.</param>
        /// <param name="key">The array's member name with its opening bracket, as written: <c>"tiles":[</c>.</param>
        /// <param name="rowFor">The new row from the old one, its index and the number of rows.</param>
        /// <returns>The text with the new rows.</returns>
        private static string ReplaceRows(string json, string key, Func<string, int, int, string> rowFor)
        {
            int start = json.IndexOf(key, StringComparison.Ordinal);
            Assert.That(start, Is.GreaterThanOrEqualTo(0), "the content fixture has no map: " + key);
            start += key.Length;
            int end = json.IndexOf(']', start);
            string[] rows = json.Substring(start, end - start).Split(',');
            for (int index = 0; index < rows.Length; index++)
            {
                string row = rows[index].Trim('"');
                rows[index] = "\"" + rowFor(row, index, rows.Length) + "\"";
            }

            return json.Substring(0, start) + string.Join(",", rows) + json.Substring(end);
        }

        /// <summary>
        /// The content the snapshot fixtures were recorded with (<c>content-mvp-2.json</c>, the M0 answer kept byte for byte, M1-02 decision 28):
        /// for the tests that check a recorded snapshot against what the server derived from it.
        /// </summary>
        public static GameContent SnapshotsContent()
        {
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(Fixtures.Read("content-mvp-2.json"))!;
            GameContentResult built = GameContentFactory.Create(ContentMapper.ToData(dto));
            Assert.That(built.IsValid, Is.True, "The snapshots' content fixture must be valid.");
            return built.Content!;
        }

        /// <summary>
        /// The content the answer <paramref name="dto"/> was recorded with, by its content version: the Era I answer (<c>content.json</c>,
        /// <c>era1-5</c>, M1-06) or the M0 one (<c>content-mvp-2.json</c>); a version no content fixture has fails the test. The <c>era1-2</c>
        /// map answer (M1-03), the <c>era1-3</c> Chronicle answers (M1-04) and the <c>era1-4</c> order answers (M1-05) go with <c>content.json</c>
        /// too: <c>era1-3</c> only added the Chronicle and the decorations, <c>era1-4</c> only the merchant orders, <c>era1-5</c> only the
        /// town-name rules and the refund shares, which no value the server derived for those answers reads (M1-04 decision 23, M1-05 decision 21).
        /// </summary>
        public static GameContent ContentOf(CitySnapshotDto dto)
        {
            if (dto.ContentVersion == "mvp-2")
            {
                return SnapshotsContent();
            }

            GameContent content = Content();
            string version = dto.ContentVersion == "era1-2" || dto.ContentVersion == "era1-3" || dto.ContentVersion == "era1-4" ? content.ContentVersion : dto.ContentVersion;
            Assert.That(version, Is.EqualTo(content.ContentVersion), "no content fixture has this answer's content version");
            return content;
        }

        /// <summary>
        /// The fixture content with a builder queue of <paramref name="builderQueueLength"/> places (CR-0013): the Era I fixture has two (M1-02),
        /// so 0 gives the rules without a queue.
        /// </summary>
        public static GameContent Content(int builderQueueLength)
        {
            const string recorded = "\"builderQueueLength\":2,";
            Assert.That(Fixtures.Read("content.json"), Does.Contain(recorded), "the fixture's queue length");
            string json = Fixtures.Read("content.json").Replace(recorded, "\"builderQueueLength\":" + builderQueueLength + ",");
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(json)!;
            GameContentResult built = GameContentFactory.Create(ContentMapper.ToData(dto));
            Assert.That(built.IsValid, Is.True, "The content fixture with a queue must be valid.");
            return built.Content!;
        }

        /// <summary>The decoded answer in the fixture file <paramref name="name"/>.</summary>
        public static CitySnapshotDto Dto(string name)
        {
            return new ApiJson().Deserialize<CitySnapshotDto>(Fixtures.Read(name))!;
        }

        /// <summary>The snapshot in the fixture file <paramref name="name"/>.</summary>
        public static CitySnapshot Snapshot(string name)
        {
            ApiResult<CitySnapshot> mapped = SnapshotMapper.ToSnapshot(Dto(name));
            Assert.That(mapped.IsSuccess, Is.True, name + ": " + mapped.Error);
            return mapped.Value!;
        }

        /// <summary>A snapshot of an empty city with the given version and clock, for tests about which snapshot wins.</summary>
        public static CitySnapshot EmptySnapshot(long stateVersion, long clock)
        {
            var city = new CityState(clock, 1, 1, 0, Array.Empty<Building>(), Array.Empty<ResearchId>(), null);
            return new CitySnapshot(stateVersion, "mvp-2", city);
        }

        /// <summary>The id of the warehouse <see cref="GoodsStore"/> makes; test cities keep their own ids below it.</summary>
        public const int GoodsStoreId = 99;

        /// <summary>
        /// A finished warehouse on the far corner tile (7, 7) holding <paramref name="logs"/> and <paramref name="planks"/>, or nothing when both
        /// are 0: since CR-0008 goods live in building stores, so a test city with goods keeps them here and its totals stay what the test says.
        /// </summary>
        public static IEnumerable<Building> GoodsStore(long logs, long planks)
        {
            if (logs == 0 && planks == 0)
            {
                yield break;
            }

            var store = new List<KeyValuePair<ItemId, long>>();
            if (logs != 0)
            {
                store.Add(new KeyValuePair<ItemId, long>(new ItemId("logs"), logs));
            }

            if (planks != 0)
            {
                store.Add(new KeyValuePair<ItemId, long>(new ItemId("planks"), planks));
            }

            yield return new Building(GoodsStoreId, new BuildingTypeId("warehouse"), 7, 7, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, store);
        }

        /// <summary>
        /// Every stored value of <paramref name="city"/> as text. A building's values are read by reflection, so a field added to
        /// <see cref="Building"/> later is compared too, and a copy that forgets it fails; its store and needs are listed by good. Trips,
        /// couriers with their loads and routes with their stops follow (CR-0008).
        /// </summary>
        public static string Describe(CityState city)
        {
            string research = city.ActiveResearch == null
                ? "none"
                : city.ActiveResearch.Id + " " + city.ActiveResearch.StartedAt + " to " + city.ActiveResearch.EndsAt + " needs "
                    + Amounts(city.ActiveResearch.Needs);
            IEnumerable<string> trips = city.Trips.Select(
                trip => "trip " + trip.Id + " " + trip.SourceId + "->" + trip.TargetId + " " + trip.Quantity + " " + trip.Item + " " + trip.DepartedAt
                    + " to " + trip.ArrivesAt);
            IEnumerable<string> couriers = city.Couriers.Select(
                courier => "courier " + courier.StationId + "/" + courier.Slot + " " + courier.State + " to " + courier.ToStop + " " + courier.DepartedAt
                    + " to " + courier.ArrivesAt + " stamina " + courier.Stamina + " load "
                    + string.Join(" ", courier.Loads.Select(part => part.Item + "@" + part.FromId + "=" + part.Quantity)));
            IEnumerable<string> routes = city.Routes.Select(
                route => "route " + route.StationId + "/" + route.Slot + " " + string.Join(" ", route.Stops.Select(
                    stop => stop.BuildingId + "[" + string.Join("; ", stop.Actions.Select(action => action.Kind + " " + action.Item + " " + action.Amount)) + "]")));
            return "clock " + city.Clock + ", era " + city.Era + ", next id " + city.NextBuildingId + ", next trip " + city.NextTripId + "\n"
                + "purse " + city.Purse + "\n"
                + "research " + research + ", completed " + string.Join(" ", city.CompletedResearch) + "\n"
                + string.Join("\n", city.Buildings.Select(Describe)) + "\n"
                + string.Join("\n", trips) + "\n"
                + string.Join("\n", couriers) + "\n"
                + string.Join("\n", routes);
        }

        /// <summary>Every public property of <paramref name="building"/> as text.</summary>
        private static string Describe(Building building)
        {
            IEnumerable<string> values = typeof(Building)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .OrderBy(property => property.Name, StringComparer.Ordinal)
                .Select(property => property.Name + "=" + Value(property.GetValue(building)));
            return string.Join(" ", values);
        }

        /// <summary>A property's value as text; a store or needs dictionary lists its goods.</summary>
        private static string Value(object? value)
        {
            return value is IReadOnlyDictionary<ItemId, long> amounts ? Amounts(amounts) : value?.ToString() ?? "null";
        }

        /// <summary>Goods and quantities in ordinal id order, such as <c>{logs=4 planks=2}</c>.</summary>
        private static string Amounts(IReadOnlyDictionary<ItemId, long> amounts)
        {
            return "{" + string.Join(" ", amounts.OrderBy(pair => pair.Key.Value, StringComparer.Ordinal).Select(pair => pair.Key + "=" + pair.Value)) + "}";
        }
    }
}
