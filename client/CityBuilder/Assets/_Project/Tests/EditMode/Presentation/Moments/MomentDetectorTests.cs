#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Moments;
using CityBuilder.Client.Presentation.WelcomeBack;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Client.Tests.EditMode.Net;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Moments
{
    /// <summary>
    /// EditMode tests for <see cref="MomentDetector"/> (M1-08 part B): verifies each of the 9 finished event kinds
    /// queues exactly one moment and that a welcome-back settlement with 10 finished things collapses to one summary.
    /// </summary>
    public sealed class MomentDetectorTests
    {
        /// <summary>Each of the nine finished event kinds queues exactly one moment of the matching kind.</summary>
        [Test]
        public async Task EachFinishedEvent_QueuesExactlyOneMoment()
        {
            await AssertSingleSnapshotEvent(MomentKind.BuildingCompleted, content =>
            {
                var city = CityWithBuildings(100, new[] { MakeBuilding(1, "house", 1, BuildingPhase.Idle) });
                var summary = EmptySummary(10, completedBuildings: new[] { 1 });
                return new CitySnapshot(2, content.ContentVersion, city, summary);
            });

            await AssertSingleSnapshotEvent(MomentKind.UpgradeCompleted, content =>
            {
                var city = CityWithBuildings(100, new[] { MakeBuilding(1, "house", 2, BuildingPhase.Idle) });
                var summary = EmptySummary(10, completedBuildings: new[] { 1 });
                return new CitySnapshot(2, content.ContentVersion, city, summary);
            });

            await AssertSingleSnapshotEvent(MomentKind.ResearchCompleted, content =>
            {
                var res = new[] { new ResearchId("sharp_axes") };
                var city = CityWithResearch(100, res);
                var summary = EmptySummary(10, completedResearch: res);
                return new CitySnapshot(2, content.ContentVersion, city, summary);
            });

            await AssertSingleSnapshotEvent(MomentKind.GoalCompleted, content =>
            {
                var goalId = new GoalId("goal_1");
                var goals = new[] { new GoalProgress(goalId, 1, 1, 1, 100, null) };
                var chronicle = new ChronicleSnapshot(1, goals);
                var summary = EmptySummary(10, completedGoals: new[] { goalId });
                return new CitySnapshot(2, content.ContentVersion, CityWithBuildings(100, new Building[0]), summary, chronicle);
            });

            await AssertSingleSnapshotEvent(MomentKind.ChapterCompleted, content =>
            {
                var chronicle = new ChronicleSnapshot(2, new GoalProgress[0]);
                return new CitySnapshot(2, content.ContentVersion, CityWithBuildings(100, new Building[0]), EmptySummary(10), chronicle);
            });

            await AssertSingleSnapshotEvent(MomentKind.LandOpened, content =>
            {
                var res = new[] { new ResearchId("land_survey") };
                var city = CityWithResearch(100, res);
                var summary = EmptySummary(10, completedResearch: res);
                return new CitySnapshot(2, content.ContentVersion, city, summary);
            });

            await AssertSingleSnapshotEvent(MomentKind.CharterEarned, content =>
            {
                var res = new[] { new ResearchId("town_charter") };
                var city = CityWithResearch(100, res);
                var summary = EmptySummary(10, completedResearch: res);
                return new CitySnapshot(2, content.ContentVersion, city, summary);
            });

            await AssertCommandEvent(MomentKind.OrderFulfilled, CommandIntent.FulfilOrder(1, slot: 0, orderNumber: 1));
            await AssertCommandEvent(MomentKind.CaravanFulfilled, CommandIntent.FulfilCaravan(1, orderNumber: 1));
        }

        /// <summary>A welcome-back settlement containing 10 finished things queues exactly one summary moment.</summary>
        [Test]
        public void WelcomeBackWithTenFinishedThings_QueuesOneSummaryNotTenMoments()
        {
            GameContent content = CityTestData.Content();
            var store = new ClientCityStore();
            CommandSender sender = CreateSender(store, out _);
            var queue = new MomentQueue(MomentConfig.Default);

            using (var detector = new MomentDetector(sender, store, content, queue, timeScale: 1))
            {
                store.Apply(new CitySnapshot(1, content.ContentVersion, CityWithBuildings(100, new Building[0])));
                Assert.That(queue.TotalEnqueued, Is.EqualTo(0));

                var buildings = new[]
                {
                    MakeBuilding(1, "house", 1, BuildingPhase.Idle),
                    MakeBuilding(2, "house", 2, BuildingPhase.Idle),
                    MakeBuilding(3, "woodcutter", 1, BuildingPhase.Idle),
                    MakeBuilding(4, "sawmill", 2, BuildingPhase.Idle),
                };
                var research = new[]
                {
                    new ResearchId("sharp_axes"),
                    new ResearchId("land_survey"),
                    new ResearchId("town_charter"),
                };
                var goals = new[]
                {
                    new GoalId("g1"),
                    new GoalId("g2"),
                    new GoalId("g3"),
                };
                var city = new CityState(
                    clock: 500,
                    era: 1,
                    nextBuildingId: 5,
                    purse: 500,
                    buildings: buildings,
                    completedResearch: research,
                    activeResearch: null);
                var summary = new SettlementSummary(
                    elapsedSeconds: WelcomeBackModel.ThresholdSeconds,
                    produced: new List<KeyValuePair<ItemId, long>>(),
                    consumed: new List<KeyValuePair<ItemId, long>>(),
                    courierSeconds: 0,
                    tiredCouriers: new List<TiredCourier>(),
                    completedBuildings: new List<int> { 1, 2, 3, 4 },
                    completedResearch: research,
                    eraChanged: false,
                    completedGoals: goals);
                var chronicle = new ChronicleSnapshot(1, new[]
                {
                    new GoalProgress(goals[0], 1, 1, 1, 400, null),
                    new GoalProgress(goals[1], 1, 1, 1, 420, null),
                    new GoalProgress(goals[2], 1, 1, 1, 450, null),
                });

                store.Apply(new CitySnapshot(2, content.ContentVersion, city, summary, chronicle));

                Assert.That(queue.TotalEnqueued, Is.EqualTo(1));
                Assert.That(queue.Active, Is.Not.Null);
                Assert.That(queue.Active!.Kind, Is.EqualTo(MomentKind.WelcomeBackSummary));
                Assert.That(queue.Active.CollapsedCount, Is.EqualTo(10));
                Assert.That(queue.PendingCount, Is.EqualTo(0));
            }
        }

        /// <summary>An initial welcome-back snapshot collapses to one summary, while a normal initial snapshot stays silent.</summary>
        [Test]
        public void InitialSnapshot_OnlyQueuesSummaryWhenWelcomeBack()
        {
            GameContent content = CityTestData.Content();
            var store = new ClientCityStore();
            CommandSender sender = CreateSender(store, out _);
            var queue = new MomentQueue(MomentConfig.Default);

            using (var detector = new MomentDetector(sender, store, content, queue, timeScale: 1))
            {
                var summary = EmptySummary(WelcomeBackModel.ThresholdSeconds, completedBuildings: new[] { 1 });
                var city = CityWithBuildings(500, new[] { MakeBuilding(1, "house", 1, BuildingPhase.Idle) });
                store.Apply(new CitySnapshot(1, content.ContentVersion, city, summary));

                Assert.That(queue.TotalEnqueued, Is.EqualTo(1));
                Assert.That(queue.Active, Is.Not.Null);
                Assert.That(queue.Active!.Kind, Is.EqualTo(MomentKind.WelcomeBackSummary));
                Assert.That(queue.Active.CollapsedCount, Is.EqualTo(1));
            }
        }

        /// <summary>Asserts that applying one snapshot transition queues exactly one moment of <paramref name="expected"/>.</summary>
        private static Task AssertSingleSnapshotEvent(MomentKind expected, System.Func<GameContent, CitySnapshot> buildNext)
        {
            GameContent content = CityTestData.Content();
            var store = new ClientCityStore();
            CommandSender sender = CreateSender(store, out _);
            var queue = new MomentQueue(MomentConfig.Default);

            using (var detector = new MomentDetector(sender, store, content, queue, timeScale: 1))
            {
                var baseChronicle = new ChronicleSnapshot(1, new GoalProgress[0]);
                store.Apply(new CitySnapshot(1, content.ContentVersion, CityWithBuildings(100, new Building[0]), null, baseChronicle));
                Assert.That(queue.TotalEnqueued, Is.EqualTo(0));

                store.Apply(buildNext(content));

                Assert.That(queue.TotalEnqueued, Is.EqualTo(1), "Expected exactly one moment for " + expected);
                Assert.That(queue.Active, Is.Not.Null);
                Assert.That(queue.Active!.Kind, Is.EqualTo(expected));
                Assert.That(queue.PendingCount, Is.EqualTo(0));
            }

            return Task.CompletedTask;
        }

        /// <summary>Asserts that completing <paramref name="intent"/> successfully queues exactly one moment of <paramref name="expected"/>.</summary>
        private static async Task AssertCommandEvent(MomentKind expected, CommandIntent intent)
        {
            GameContent content = CityTestData.Content();
            var store = new ClientCityStore();
            CommandSender sender = CreateSender(store, out FakeTransport transport);
            var queue = new MomentQueue(MomentConfig.Default);

            string snapshotJson = Fixtures.Read("snapshot-city-start.json");
            transport.Answer(200, snapshotJson);

            using (var detector = new MomentDetector(sender, store, content, queue, timeScale: 1))
            {
                var baseChronicle = new ChronicleSnapshot(1, new GoalProgress[0]);
                store.Apply(new CitySnapshot(1, content.ContentVersion, CityWithBuildings(100, new Building[0]), null, baseChronicle));

                CommandOutcome outcome = await sender.SendAsync(intent, CancellationToken.None);
                Assert.That(outcome.IsSuccess, Is.True, "Command fixture must succeed for " + expected);
                Assert.That(queue.TotalEnqueued, Is.EqualTo(1), "Expected exactly one moment for " + expected);
                Assert.That(queue.Active, Is.Not.Null);
                Assert.That(queue.Active!.Kind, Is.EqualTo(expected));
            }
        }

        /// <summary>Creates a command sender backed by a controllable fake transport.</summary>
        private static CommandSender CreateSender(ClientCityStore store, out FakeTransport transport)
        {
            transport = new FakeTransport();
            var api = new ApiClient("https://localhost", 10, transport);
            return new CommandSender(api, store, CommandPolicy.Default);
        }

        /// <summary>Creates a minimal city with the given buildings.</summary>
        private static CityState CityWithBuildings(long clock, IReadOnlyList<Building> buildings)
        {
            return new CityState(
                clock: clock,
                era: 1,
                nextBuildingId: buildings.Count + 1,
                purse: 500,
                buildings: buildings,
                completedResearch: new List<ResearchId>(),
                activeResearch: null);
        }

        /// <summary>Creates a minimal city with completed research.</summary>
        private static CityState CityWithResearch(long clock, IReadOnlyList<ResearchId> completedResearch)
        {
            return new CityState(
                clock: clock,
                era: 1,
                nextBuildingId: 1,
                purse: 500,
                buildings: new List<Building>(),
                completedResearch: completedResearch,
                activeResearch: null);
        }

        /// <summary>Creates a building instance for detector tests.</summary>
        private static Building MakeBuilding(int id, string typeId, int level, BuildingPhase phase)
        {
            return new Building(
                id,
                new BuildingTypeId(typeId),
                id,
                1,
                level,
                0,
                phase,
                0,
                null,
                0,
                0,
                0,
                0,
                new List<KeyValuePair<ItemId, long>>(),
                new List<KeyValuePair<ItemId, long>>());
        }

        /// <summary>Creates a compact settlement summary containing only the requested completion lists.</summary>
        private static SettlementSummary EmptySummary(
            long elapsedSeconds,
            IReadOnlyList<int>? completedBuildings = null,
            IReadOnlyList<ResearchId>? completedResearch = null,
            IReadOnlyList<GoalId>? completedGoals = null)
        {
            return new SettlementSummary(
                elapsedSeconds: elapsedSeconds,
                produced: new List<KeyValuePair<ItemId, long>>(),
                consumed: new List<KeyValuePair<ItemId, long>>(),
                courierSeconds: 0,
                tiredCouriers: new List<TiredCourier>(),
                completedBuildings: completedBuildings ?? new List<int>(),
                completedResearch: completedResearch ?? new List<ResearchId>(),
                eraChanged: false,
                completedGoals: completedGoals);
        }
    }
}
