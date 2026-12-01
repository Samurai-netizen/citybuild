using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Settlement;

/// <summary>
/// The Chronicle inside <see cref="Simulator.Advance"/> (<c>04</c> section 20, M1-04): each condition kind completes its goal at the exact
/// second the city meets it, also in a long absence and however the time is split; goals complete once; a chapter opens at the second the
/// last goal of the one before completes, and only the open chapter's goals complete; the produced counters count from the chapter's
/// opening and never go down. Fixture numbers (<see cref="Content.ContentFixture.Chronicle"/>): chapter 1 wants a hut, 3 wood and
/// carpentry; chapter 2 two path tiles, a route and a level-2 lumber camp; chapter 3 a name, an order, a caravan, every type at level 2 and
/// 2 boards. A hut provides 3 workers; a lumber camp makes 1 wood from 40 labor, so with 2 workers every 20 s.
/// </summary>
public sealed class ChronicleAdvanceTests
{
    /// <summary>The rule tests' content with the fixture's Chronicle.</summary>
    private static GameContent ChronicleContent => State.CityFixture.ChronicleContent;

    /// <summary>The lumber camp's output.</summary>
    private static readonly ItemId _wood = new("wood");

    /// <summary>A new city's first advance opens chapter 1 at its clock.</summary>
    [Fact]
    public void Advance_NoChapterOpenYet_OpensChapterOneAtTheClock()
    {
        CityState city = City();

        Simulator.Advance(city, ChronicleContent, 0);

        Assert.Equal(1, city.Chronicle.OpenChapter);
    }

    /// <summary>A building goal completes at the second the construction completes, inside a long absence, and the report names it.</summary>
    [Fact]
    public void BuildingCount_ConstructionCompletesDuringAnAbsence_CompletesAtThatSecond()
    {
        CityState city = City(buildings: [Constructing(1, "hut", 0, 0, 900, 5000)]);

        SettlementReport report = Simulator.Advance(city, ChronicleContent, 20_000, absentFrom: 1000);

        Assert.Equal(5000, CompletedAt(city, "g_hut"));
        Assert.Contains(new GoalId("g_hut"), report.CompletedGoals);
    }

    /// <summary>A building under construction, or queued behind the two busy builders, doesn't count yet.</summary>
    [Fact]
    public void BuildingCount_StillConstructingOrQueued_DoesNotComplete()
    {
        CityState city = City(buildings: [Constructing(1, "hut", 0, 0, 900, 5000), Constructing(2, "hut", 1, 0, 900, 5000), Queued(3, "hut", 2, 0, 1)]);

        Simulator.Advance(city, ChronicleContent, 100);

        Assert.Null(CompletedAt(city, "g_hut"));
    }

    /// <summary>A produced goal completes at the second the cycle that makes the last unit ends (3 wood: cycles end at 1020, 1040, 1060).</summary>
    [Fact]
    public void Produced_ThirdUnitMade_CompletesAtThatSecond()
    {
        SettlementReport report = Simulator.Advance(CampCity(out CityState city), ChronicleContent, 500);

        Assert.Equal(1060, CompletedAt(city, "g_wood"));
        Assert.Equal(["g_hut", "g_wood"], report.CompletedGoals.Select(goal => goal.Value));
    }

    /// <summary>One advance or many give the same completion seconds and the same Chronicle (split invariance, <c>04</c> §10 invariant 2).</summary>
    [Theory]
    [InlineData(new long[] { 500 })]
    [InlineData(new long[] { 59, 1, 440 })]
    [InlineData(new long[] { 1, 19, 20, 20, 7, 433 })]
    public void Produced_TimeSplitAnyWay_SameCompletionSeconds(long[] pieces)
    {
        CityState city = CampCity(out _);
        var completed = new List<GoalId>();
        foreach (long piece in pieces)
        {
            completed.AddRange(Simulator.Advance(city, ChronicleContent, piece, absentFrom: 1000).CompletedGoals);
        }

        Assert.Equal((1000L, 1060L), (CompletedAt(city, "g_hut")!.Value, CompletedAt(city, "g_wood")!.Value));
        Assert.Equal(["g_hut", "g_wood"], completed.Select(goal => goal.Value).Order(StringComparer.Ordinal));
        Assert.Equal(25, city.Chronicle.ProducedOf(_wood));
    }

    /// <summary>Wood made before the chapter opened doesn't count: the goal counts from the chapter's baseline.</summary>
    [Fact]
    public void Produced_BeforeTheChapterOpened_DoesNotCount()
    {
        var chronicle = new ChronicleState(1, null, [Pair("wood", 10)], [Pair("wood", 10)], 0, 0, false);
        CityState city = CampCity(out _, chronicle);

        Simulator.Advance(city, ChronicleContent, 500);

        Assert.Equal(1060, CompletedAt(city, "g_wood"));
        Assert.Equal(35, city.Chronicle.ProducedOf(_wood));
    }

    /// <summary>The produced counter never goes down and lives in the city: an upgrade makes nothing while it runs and keeps the count.</summary>
    [Fact]
    public void Produced_BuildingUpgrades_CounterStaysAndGrowsAfter()
    {
        var chronicle = new ChronicleState(1, null, [Pair("wood", 5)], null, 0, 0, false);
        CityState city = City(buildings: [Idle(1, "hut", 0, 0), Upgrading(2, "lumber_camp", 2, 0, 1, 2, 990, 1100)], chronicle: chronicle);

        Simulator.Advance(city, ChronicleContent, 100);
        long during = city.Chronicle.ProducedOf(_wood);
        Simulator.Advance(city, ChronicleContent, 20);

        Assert.Equal((5L, 6L), (during, city.Chronicle.ProducedOf(_wood)));
    }

    /// <summary>A research goal completes at the second the research completes.</summary>
    [Fact]
    public void ResearchDone_ResearchCompletes_CompletesAtThatSecond()
    {
        CityState city = City(activeResearch: new ActiveResearch(new ResearchId("carpentry"), 950, 1100));

        Simulator.Advance(city, ChronicleContent, 1000);

        Assert.Equal(1100, CompletedAt(city, "g_carpentry"));
    }

    /// <summary>
    /// When chapter 1's last goal completes, chapter 2 opens in that second with its baseline taken, and its goals the city already meets
    /// (two path tiles) complete in that second too.
    /// </summary>
    [Fact]
    public void Chapter_LastGoalCompletes_OpensTheNextAtThatSecond()
    {
        var chronicle = new ChronicleState(1, [new GoalRecord(new GoalId("g_hut"), 0), new GoalRecord(new GoalId("g_wood"), 0)], [Pair("wood", 4)], null, 0, 0, false);
        CityState city = City(
            activeResearch: new ActiveResearch(new ResearchId("carpentry"), 950, 1100),
            roads: [new RoadTile(3, 3, 1), new RoadTile(3, 4, 1)],
            chronicle: chronicle);

        Simulator.Advance(city, ChronicleContent, 1000);

        Assert.Equal(2, city.Chronicle.OpenChapter);
        Assert.Equal(1100, CompletedAt(city, "g_paths"));
        Assert.Equal(4, city.Chronicle.Baseline[_wood]);
    }

    /// <summary>A goal of a chapter that is not open never completes, even when the city meets it.</summary>
    [Fact]
    public void Chapter_NotOpen_ItsGoalsNeverComplete()
    {
        CityState city = City(roads: [new RoadTile(3, 3, 1), new RoadTile(3, 4, 1)]);

        Simulator.Advance(city, ChronicleContent, 1000);

        Assert.Equal(1, city.Chronicle.OpenChapter);
        Assert.Null(CompletedAt(city, "g_paths"));
    }

    /// <summary>A goal a mutation meets (the second path tile) completes at the clock, in the closing zero-length advance.</summary>
    [Fact]
    public void RoadTiles_MutationPlacesTheSecondTile_CompletesAtTheClock()
    {
        CityState city = City(purse: 50, roads: [new RoadTile(3, 3, 1)], chronicle: Chapter(2));
        Simulator.Advance(city, ChronicleContent, 0);
        Assert.Null(CompletedAt(city, "g_paths"));

        Assert.True(RoadRules.PlaceRoads(city, ChronicleContent, [(3, 4)]).IsOk);
        Simulator.Advance(city, ChronicleContent, 0);

        Assert.Equal(1000, CompletedAt(city, "g_paths"));
    }

    /// <summary>A bridge doesn't count as a road tile on land.</summary>
    [Fact]
    public void RoadTiles_ABridgeAndOneRoad_IsNotTwoRoadTiles()
    {
        CityState city = City(roads: [new RoadTile(3, 3, 1), new RoadTile(3, 4, 1, isBridge: true)], chronicle: Chapter(2));

        Simulator.Advance(city, ChronicleContent, 0);

        Assert.Null(CompletedAt(city, "g_paths"));
    }

    /// <summary>A courier slot with a route completes the route goal at the clock.</summary>
    [Fact]
    public void RoutesSet_ASlotHasARoute_CompletesAtTheClock()
    {
        CityState city = City(
            buildings: [Idle(1, "post", 0, 0), Idle(2, "lumber_camp", 2, 0), Idle(3, "depot", 4, 0)],
            routes: [RouteOf(1, 1, (2, [(true, "wood", "all")]), (3, [(false, "wood", "all")]))],
            chronicle: Chapter(2));

        Simulator.Advance(city, ChronicleContent, 0);

        Assert.Equal(1000, CompletedAt(city, "g_route"));
    }

    /// <summary>A level goal counts an upgrading building at its current level, and completes when the upgrade does.</summary>
    [Fact]
    public void BuildingCount_UpgradeToTheLevelCompletes_CompletesAtThatSecond()
    {
        CityState city = City(buildings: [Idle(1, "hut", 0, 0), Upgrading(2, "lumber_camp", 2, 0, 1, 0, 990, 1200)], chronicle: Chapter(2));

        Simulator.Advance(city, ChronicleContent, 100);
        Assert.Null(CompletedAt(city, "g_camp2"));
        Simulator.Advance(city, ChronicleContent, 100);

        Assert.Equal(1200, CompletedAt(city, "g_camp2"));
    }

    /// <summary>The name, an order and a caravan (state M1-05 and M1-06 set) complete their goals at the clock.</summary>
    [Fact]
    public void NamedOrdersAndCaravans_StateMeetsThem_CompleteAtTheClock()
    {
        CityState city = City(chronicle: new ChronicleState(3, null, null, null, ordersFulfilled: 1, caravansFulfilled: 1, townNamed: true));

        Simulator.Advance(city, ChronicleContent, 0);

        Assert.Equal((1000L, 1000L, 1000L), (CompletedAt(city, "g_named")!.Value, CompletedAt(city, "g_order")!.Value, CompletedAt(city, "g_caravan")!.Value));
    }

    /// <summary>
    /// Every type of era 1 that can reach level 2 (hut, lumber camp, workshop, depot, post; not the one-level mint and school, not the era-2
    /// manor) needs a building at level 2: with all five it completes, and its progress counts the types.
    /// </summary>
    [Fact]
    public void EveryTypeAtLevel_AllFiveTypes_CompletesAndCountsTypes()
    {
        CityState missing = City(buildings: LevelTwoTown().Take(4).ToArray(), chronicle: Chapter(3));
        CityState all = City(buildings: LevelTwoTown(), chronicle: Chapter(3));
        ChronicleContent.TryGetGoal(new GoalId("g_all2"), out GoalDefinition? goal);

        Simulator.Advance(missing, ChronicleContent, 0);
        Simulator.Advance(all, ChronicleContent, 0);

        Assert.Null(CompletedAt(missing, "g_all2"));
        Assert.Equal((4L, 5L), (ChronicleQueries.Current(missing, ChronicleContent, goal!), ChronicleQueries.Target(missing, ChronicleContent, goal!)));
        Assert.Equal(1000, CompletedAt(all, "g_all2"));
    }

    /// <summary>A goal completes once: later advances keep its second and don't report it again.</summary>
    [Fact]
    public void Goal_Completed_NeverCompletesAgain()
    {
        Simulator.Advance(CampCity(out CityState city), ChronicleContent, 100);

        SettlementReport later = Simulator.Advance(city, ChronicleContent, 500);

        Assert.Equal(1060, CompletedAt(city, "g_wood"));
        Assert.Empty(later.CompletedGoals);
    }

    /// <summary>A hut and a lumber camp with 2 workers, both idle, at clock 1000: cycles end every 20 s from 1020.</summary>
    private static CityState CampCity(out CityState city, ChronicleState? chronicle = null)
    {
        city = City(buildings: [Idle(1, "hut", 0, 0), Idle(2, "lumber_camp", 2, 0, workers: 2)], chronicle: chronicle);
        return city;
    }

    /// <summary>One level-2 building of each era-1 type that can reach level 2.</summary>
    private static Building[] LevelTwoTown() =>
        [Idle(1, "hut", 0, 0, level: 2), Idle(2, "lumber_camp", 1, 0, level: 2), Idle(3, "workshop", 2, 0, level: 2), Idle(4, "depot", 3, 0, level: 2), Idle(5, "post", 4, 0, level: 2)];

    /// <summary>A Chronicle with <paramref name="number"/> open and nothing completed or counted.</summary>
    private static ChronicleState Chapter(int number) => new(number, null, null, null, 0, 0, false);

    /// <summary>A counter value as the engine takes it.</summary>
    private static KeyValuePair<ItemId, long> Pair(string item, long quantity) => new(new ItemId(item), quantity);

    /// <summary>The second a goal completed, or null while it is open.</summary>
    private static long? CompletedAt(CityState city, string goal) =>
        city.Chronicle.TryGetGoal(new GoalId(goal), out GoalRecord? record) ? record.CompletedAt : null;
}
