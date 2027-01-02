using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.Content.ContentFixture;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Settlement;

/// <summary>Exercises the Chronicle's lifetime and post-Charter counters through the events that change them.</summary>
public sealed class CharterGoalCounterTests
{
    /// <summary>A chapter can credit production before it opens if its goal uses city lifetime production.</summary>
    [Fact]
    public void Advance_CityProductionGoal_CreditsGoodsMadeBeforeTheChapter()
    {
        GameContent content = ContentAssert.Valid(WithEpilogue(data =>
        {
            ChapterData chapter = Chapter(data, 2);
            chapter.OpensWithCharter = false;
            chapter.Goals = [Goal("g_first_wood", "builder", new() { Kind = "produced", Scope = "city", Item = "wood", Count = 1 })];
        }));
        var chronicle = new ChronicleState(1, null, [KeyValuePair.Create(new ItemId("wood"), 4L)], null, 0, 0, false);
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0, level: 2)], chronicle: chronicle);

        Simulator.Advance(city, content, 0);

        Assert.Equal(0, CompletedAt(city, "g_first_wood"));
    }

    /// <summary>The pantry goal records accepted deliveries rather than the sender's old stock or unaccepted excess.</summary>
    [Fact]
    public void Advance_RealPantryDelivery_RecordsOnlyWhatFitsAtArrival()
    {
        GameContent content = ContentAssert.Valid(WithEpilogue(data => Chapter(data, 1).Goals =
        [
            Goal("g_pantry", "builder", new() { Kind = "suppliesDelivered", Item = "wood", Count = 4 }),
            Goal("g_overflow", "builder", new() { Kind = "suppliesDelivered", Item = "wood", Count = 5 }),
        ]));
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 1, 0)],
            trips: [Trip(1, 2, 1, "wood", 6, 0, 5)]);

        Simulator.Advance(city, content, 4);
        Assert.Null(CompletedAt(city, "g_pantry"));
        Simulator.Advance(city, content, 12);

        Assert.Equal(5, CompletedAt(city, "g_pantry"));
        Assert.Null(CompletedAt(city, "g_overflow"));
    }

    /// <summary>Only goods consumed after the Charter count toward the epilogue, at the same second however the advance is split.</summary>
    [Theory]
    [InlineData(new long[] { 15 })]
    [InlineData(new long[] { 2, 1, 2, 1, 1, 8 })]
    public void Advance_UpkeepThreshold_CompletesAtTheExactSecond(long[] pieces)
    {
        GameContent content = ContentAssert.Valid(WithEpilogue(data =>
        {
            data.Upkeep!.FoundingGraceSeconds = 0;
            data.Upkeep.TimberResidentSeconds = 10;
            data.Upkeep.HallCapacities = [10, 10];
            Chapter(data, 2).Goals =
            [
                CompositeUpkeepGoal("g_paid", 1),
                CompositeUpkeepGoal("g_paid_and_upgraded", 2),
            ];
        }));
        CityState city = City(clock: 0, purse: 100,
            buildings: [Idle(1, "depot", 0, 0), Constructing(2, "hut", 1, 0, 0, 30)],
            activeResearch: CharterDue(3), completedResearch: ["guild"], supplies: new SupplyState(timberStock: 10));

        foreach (long piece in pieces)
        {
            Simulator.Advance(city, content, piece);
        }

        Assert.Equal(7, CompletedAt(city, "g_paid"));
        Assert.Null(CompletedAt(city, "g_paid_and_upgraded"));
        Assert.True(CityRules.UpgradeBuilding(city, content, 1).IsOk);
        Simulator.Advance(city, content, 9);
        Assert.Equal(24, CompletedAt(city, "g_paid_and_upgraded"));
    }

    /// <summary>The epilogue counts newly fulfilled orders while regular lifetime order counts still include old orders.</summary>
    [Fact]
    public void Advance_PostCharterOrder_UsesTheCharterBaseline()
    {
        GameContent content = ContentAssert.Valid(WithEpilogue(data =>
        {
            OrdersData orders = Orders();
            orders.Tiers!.RemoveAt(1);
            data.Orders = orders;
            Chapter(data, 1).Goals!.Add(Goal("g_regular_trade", "merchant", new() { Kind = "ordersFulfilled", Count = 4 }));
            Chapter(data, 2).Goals = [Goal("g_free_trade", "merchant", new() { Kind = "ordersFulfilled", Scope = "charter", Count = 1 })];
        }));
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0, store: [("wood", 90)])],
            activeResearch: CharterDue(2), completedResearch: ["guild"], chronicle: new ChronicleState(1, null, null, null, 4, 0, false));

        Simulator.Advance(city, content, 10);

        Assert.Equal(0, CompletedAt(city, "g_regular_trade"));
        Assert.Null(CompletedAt(city, "g_free_trade"));
        MerchantOrder order = Assert.IsType<MerchantOrder>(city.Orders.Slots[0].Order);
        Assert.True(MerchantRules.FulfilOrder(city, content, 1, 0, order.Number).IsOk);
        Simulator.Advance(city, content, 0);
        Assert.Equal(10, CompletedAt(city, "g_free_trade"));
    }

    /// <summary>Regional survey goals count only new eligible tiles, and a fully explored bank is credited at the Charter.</summary>
    [Theory]
    [InlineData(3, 10)]
    [InlineData(5, 2)]
    public void Advance_RegionalSurvey_ClampsTheTargetToTheUnexploredLand(int discovered, long completion)
    {
        GameContent content = ContentAssert.Valid(WithEpilogue(data =>
        {
            data.Map = MapContentFixture.Valid().Map;
            data.Map!.Survey = new SurveyData { MinimumWorkers = 1, TileWork = 5, QueueLimits = [2], SurveyableRows = 5 };
            data.Buildings!.Add(new BuildingData
            {
                Id = "survey",
                Name = "Survey",
                Kind = "surveyStation",
                Era = 1,
                AvailableAtStart = true,
                MaxPerCity = 1,
                BuildSeconds = 5,
                Cost = new() { ["gold"] = 5 },
                Levels = [new BuildingLevelData { Level = 1, MaxWorkers = 1 }],
            });
            Chapter(data, 2).Goals = [Goal("g_free_survey", "builder", new() { Kind = "tilesDiscovered", Scope = "charter", Area = "B", Count = 16 })];
        }));
        SurveyTile[] bank = Enumerable.Range(0, 5).Select(y => new SurveyTile(4, y)).ToArray();
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), Idle(2, "survey", 2, 1, workers: 1)],
            activeResearch: CharterDue(2), completedResearch: ["guild"], survey: new SurveyState(bank.Take(discovered), bank.Skip(discovered)));

        Simulator.Advance(city, content, 20);

        Assert.Equal(completion, CompletedAt(city, "g_free_survey"));
    }

    /// <summary>Invalid counter scopes and unavailable supply roles fail validation.</summary>
    [Theory]
    [InlineData("ordersFulfilled", "chapter", null, ".scope")]
    [InlineData("upkeepConsumed", null, "gold", ".item")]
    public void Content_RejectsIncompatibleGoalConditions(string kind, string? scope, string? item, string field)
    {
        GameContentData data = WithEpilogue(content => Chapter(content, 2).Goals =
            [Goal("g_invalid", "builder", new() { Kind = kind, Scope = scope, Item = item, Count = 1 })]);

        GameContentResult result = GameContentFactory.Create(data);
        Assert.Contains(result.Errors, error => error.Path == "chapters[2].goals[g_invalid].condition" + field);
    }

    /// <summary>Creates a founding catalog whose regular hall goal needs level 2, followed by its independent epilogue.</summary>
    private static GameContentData WithEpilogue(Action<GameContentData> change) => UpkeepContentTests.WithUpkeep(data =>
    {
        data.Chapters =
        [
            new ChapterData
            {
                Number = 1, Name = "Founding",
                Goals = [Goal("g_hall", "builder", new() { Kind = "buildingCount", Building = "depot", MinLevel = 2, Count = 1 })],
            },
            new ChapterData
            {
                Number = 2, Name = "Free Town", OpensWithCharter = true,
                Goals = [Goal("g_charter", "builder", new() { Kind = "researchDone", Research = "charter" })],
            },
        ];
        change(data);
    });

    /// <summary>Builds a combined goal for timber consumed after the Charter and a completed Hall level.</summary>
    private static GoalData CompositeUpkeepGoal(string id, int level)
    {
        GoalData goal = Goal(id, "builder", new() { Kind = "upkeepConsumed", Scope = "charter", Item = "wood", Count = 2 });
        goal.AdditionalConditions = [new() { Kind = "buildingCount", Building = "depot", MinLevel = level, Count = 1 }];
        return goal;
    }

    /// <summary>The fixture's Charter has funded research and will complete at the supplied city-clock second.</summary>
    private static ActiveResearch CharterDue(long second) => new(new ResearchId("charter"), 0, second);

    /// <summary>The second when a goal completed, or null until the engine records it.</summary>
    private static long? CompletedAt(CityState city, string goal) =>
        city.Chronicle.TryGetGoal(new GoalId(goal), out GoalRecord? record) ? record.CompletedAt : null;
}
