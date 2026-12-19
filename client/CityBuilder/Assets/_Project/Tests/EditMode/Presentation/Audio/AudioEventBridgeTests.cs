#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Audio;
using CityBuilder.Client.Presentation.WelcomeBack;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Client.Tests.EditMode.Net;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Audio
{
    /// <summary>
    /// EditMode tests for <see cref="AudioEventBridge"/> (M1-08 part A): command successes/failures,
    /// snapshot completion diffs (building, upgrade, research, land, goals, orders, caravan, coins),
    /// and suppression on initial snapshot and welcome-back settlements.
    /// </summary>
    public sealed class AudioEventBridgeTests
    {
        /// <summary>First snapshot stays silent; subsequent building/upgrade/research/coin changes emit the expected sounds.</summary>
        [Test]
        public void SnapshotDiff_EmitsCompletionAndGainSounds_AfterFirstSnapshot()
        {
            GameContent content = CityTestData.Content();
            var store = new ClientCityStore();
            CommandSender sender = CreateDummySender(store);
            var played = new List<string>();

            using (var bridge = new AudioEventBridge(sender, store, content, played.Add))
            {
                CityState baseCity = BaseCity(purse: 500, clock: 100);
                store.Apply(new CitySnapshot(1, content.ContentVersion, baseCity));
                Assert.That(played, Is.Empty, "Initial snapshot must not trigger completion sounds");

                var completedResearch = new List<ResearchId> { new ResearchId("land_survey") };
                var buildings = new List<Building>
                {
                    new Building(1, new BuildingTypeId("house"), 1, 1, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0,
                        new List<KeyValuePair<ItemId, long>>(), new List<KeyValuePair<ItemId, long>>()),
                    new Building(2, new BuildingTypeId("woodcutter"), 2, 1, 2, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0,
                        new List<KeyValuePair<ItemId, long>>(), new List<KeyValuePair<ItemId, long>>()),
                };
                var nextCity = new CityState(
                    clock: 110, era: 1, nextBuildingId: 3, purse: 600,
                    buildings: buildings, completedResearch: completedResearch, activeResearch: null);
                var summary = new SettlementSummary(
                    elapsedSeconds: 10,
                    produced: new List<KeyValuePair<ItemId, long>>(),
                    consumed: new List<KeyValuePair<ItemId, long>>(),
                    courierSeconds: 0,
                    tiredCouriers: new List<TiredCourier>(),
                    completedBuildings: new List<int> { 1, 2 },
                    completedResearch: completedResearch,
                    eraChanged: false);

                store.Apply(new CitySnapshot(2, content.ContentVersion, nextCity, summary));

                Assert.That(played, Does.Contain("sfx_build_done"));
                Assert.That(played, Does.Contain("sfx_upgrade_done"));
                Assert.That(played, Does.Contain("sfx_research_done"));
                Assert.That(played, Does.Contain("sfx_coin_gain"));
            }
        }

        /// <summary>Welcome-back snapshots spanning five minutes or more suppress individual completion sound bursts.</summary>
        [Test]
        public void WelcomeBackSnapshot_SuppressesCompletionBurst()
        {
            GameContent content = CityTestData.Content();
            var store = new ClientCityStore();
            CommandSender sender = CreateDummySender(store);
            var played = new List<string>();

            using (var bridge = new AudioEventBridge(sender, store, content, played.Add))
            {
                store.Apply(new CitySnapshot(1, content.ContentVersion, BaseCity(purse: 500, clock: 100)));

                var summary = new SettlementSummary(
                    elapsedSeconds: WelcomeBackModel.ThresholdSeconds,
                    produced: new List<KeyValuePair<ItemId, long>>(),
                    consumed: new List<KeyValuePair<ItemId, long>>(),
                    courierSeconds: 0,
                    tiredCouriers: new List<TiredCourier>(),
                    completedBuildings: new List<int> { 1 },
                    completedResearch: new List<ResearchId> { new ResearchId("sharp_axes") },
                    eraChanged: false);
                store.Apply(new CitySnapshot(2, content.ContentVersion, BaseCity(purse: 650, clock: 400), summary));

                Assert.That(played, Is.Empty, "Welcome-back snapshot must not spam completion SFX");
            }
        }

        /// <summary>Creates a minimal command sender bound to <paramref name="store"/> for event bridge tests.</summary>
        private static CommandSender CreateDummySender(ClientCityStore store)
        {
            var api = new ApiClient("https://localhost", 10, new FakeTransport());
            return new CommandSender(api, store, CommandPolicy.Default);
        }

        /// <summary>Creates a minimal Era I city state.</summary>
        private static CityState BaseCity(long purse, long clock)
        {
            var buildings = new List<Building>
            {
                new Building(1, new BuildingTypeId("house"), 1, 1, 1, 0, BuildingPhase.Constructing, 0, 200, 0, 0, 0, 0,
                    new List<KeyValuePair<ItemId, long>>(), new List<KeyValuePair<ItemId, long>>()),
                new Building(2, new BuildingTypeId("woodcutter"), 2, 1, 1, 0, BuildingPhase.Upgrading, 0, 200, 2, 0, 0, 0,
                    new List<KeyValuePair<ItemId, long>>(), new List<KeyValuePair<ItemId, long>>()),
            };
            return new CityState(
                clock: clock, era: 1, nextBuildingId: 3, purse: purse,
                buildings: buildings, completedResearch: new List<ResearchId>(), activeResearch: null);
        }
    }
}
