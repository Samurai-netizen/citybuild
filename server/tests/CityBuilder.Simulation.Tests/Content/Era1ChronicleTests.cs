using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>
/// The Era I Chronicle of <c>server/content/era1-content.json</c> against <c>core-instructions/29-era1-chronicle.md</c> → The Chronicle and
/// Decorations (M1-04): six chapters with the names of <c>32</c>, 39 goals in chapters 1 to 5 whose coins add up to 7 100 (450 in chapter 1),
/// and the nine decorations; and a scripted walk on the engine in which a finished town completes every goal, chapter after chapter. The
/// walk sets what M1-05 and M1-06 will build (the name, the orders and the caravans) through the state, and refills the producers' stores
/// between hours in place of couriers (owner, M1-04 decision 7; the five-chapter walk over HTTP is M1-06's).
/// </summary>
public sealed class Era1ChronicleTests
{
    /// <summary>The content under test, read and checked once.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>Six chapters with the names of <c>32</c>: The Crossing … A Free Town.</summary>
    [Fact]
    public void Chapters_Era1_AreTheSixOf29()
    {
        Assert.Equal(
            ["The Crossing", "Roads and Carriers", "Stone and the River", "Bread for the Town", "The Charter", "A Free Town"],
            _content.Chapters.Select(chapter => chapter.Name));
    }

    /// <summary>Chapters 1 to 5 have 39 goals whose coins add up to 7 100, chapter 1's to 450 (<c>29</c>, G40).</summary>
    [Fact]
    public void Goals_Chapters1To5_Are39WorthTheCoinsOf29()
    {
        IReadOnlyList<GoalDefinition> goals = [.. _content.Chapters.Take(5).SelectMany(chapter => chapter.Goals)];

        Assert.Equal(39, goals.Count);
        Assert.Equal(7100, goals.Sum(goal => goal.Coins));
        Assert.Equal(450, _content.Chapters[0].Goals.Sum(goal => goal.Coins));
    }

    /// <summary>The nine decorations of <c>29</c>, and the chapter rewards give the seven a chapter gives (the hay cart only from caravans and the shop).</summary>
    [Fact]
    public void Decorations_Era1_AreTheNineOf29()
    {
        Assert.Equal(
            ["banner", "bench", "duke_statue", "flower_bed", "fountain", "hay_cart", "market_cross", "signpost", "well"],
            _content.Decorations.Select(decoration => decoration.Id.Value));
        Assert.Equal(
            ["banner", "bench", "duke_statue", "flower_bed", "fountain", "market_cross", "signpost", "well"],
            _content.Chapters.SelectMany(chapter => chapter.Goals).Where(goal => goal.Decoration.HasValue).Select(goal => goal.Decoration!.Value.Value).Order(StringComparer.Ordinal));
    }

    /// <summary>
    /// A finished town (every type at level 3, two farms, every node, roads, a bridge, a route, the name, 25 orders and 7 caravans) run hour
    /// by hour completes all 42 goals and ends in chapter 6; no goal of a chapter completes before the chapter before it finished (chapter 2,
    /// which counts no production, opens and finishes in the same second).
    /// </summary>
    [Fact]
    public void Walk_FinishedTown_CompletesEveryChapterInOrder()
    {
        CityState city = FinishedTown();
        for (int hour = 0; hour < 48 && !AllCompleted(city); hour++)
        {
            city = Refilled(city);
            Simulator.Advance(city, _content, 3600);
        }

        Assert.True(AllCompleted(city), "Open goals: " + string.Join(", ", OpenGoals(city)));
        Assert.Equal(6, city.Chronicle.OpenChapter);
        for (int number = 2; number <= 6; number++)
        {
            long previousDone = _content.Chapters[number - 2].Goals.Max(goal => CompletedAt(city, goal));
            long firstOfThis = _content.Chapters[number - 1].Goals.Min(goal => CompletedAt(city, goal));
            Assert.True(firstOfThis >= previousDone, $"Chapter {number} completed a goal at {firstOfThis}, before chapter {number - 1} finished at {previousDone}.");
        }
    }

    /// <summary>Whether every goal of every chapter is completed.</summary>
    private static bool AllCompleted(CityState city) => !OpenGoals(city).Any();

    /// <summary>The ids of the goals not completed yet.</summary>
    private static IEnumerable<string> OpenGoals(CityState city) =>
        _content.Chapters.SelectMany(chapter => chapter.Goals).Where(goal => !city.Chronicle.TryGetGoal(goal.Id, out _)).Select(goal => goal.Id.Value);

    /// <summary>The second a completed goal completed.</summary>
    private static long CompletedAt(CityState city, GoalDefinition goal) =>
        city.Chronicle.TryGetGoal(goal.Id, out GoalRecord? record) ? record.CompletedAt : long.MaxValue;

    /// <summary>
    /// The town at clock 0: one building of each type at level 3 (two farms, three cottages for the workers), two workers on every producer,
    /// every research node done, eight roads and a bridge, a route on the courier station, and the Chronicle's name, orders and caravans set.
    /// </summary>
    private static CityState FinishedTown()
    {
        string[] types =
        [
            "house", "house", "house", "woodcutter", "sawmill", "quarry", "stonemason", "farm", "farm", "windmill", "bakery", "trading_post",
            "scriptorium", "courier_station", "warehouse", "town_hall",
        ];
        var buildings = new List<Building>();
        for (int index = 0; index < types.Length; index++)
        {
            BuildingDefinition type = Definition(new BuildingTypeId(types[index]));
            int workers = type.Kind == BuildingKind.Producer ? 2 : 0;
            buildings.Add(new Building(
                index + 1, type.Id, 2 + (index % 8), 3 + (index / 8), type.MaxLevel, workers, BuildingPhase.Idle, 0, null, 0, 0, 0, 0));
        }

        RoadTile[] roads = [.. Enumerable.Range(2, 8).Select(x => new RoadTile(x, 6, 1)), new RoadTile(12, 6, 1, isBridge: true)];
        int station = types.ToList().IndexOf("courier_station") + 1;
        var route = new Route(station, 1, [
            new RouteStop(4, [new RouteAction(RouteActionKind.Take, new ItemId("logs"), Amount("all"))]),
            new RouteStop(5, [new RouteAction(RouteActionKind.Put, new ItemId("logs"), Amount("all"))]),
        ]);
        var chronicle = new ChronicleState(0, null, null, null, ordersFulfilled: 25, caravansFulfilled: 7, townNamed: true);
        return new CityState(
            0, 1, buildings.Count + 1, 0, buildings, _content.Research.Select(node => node.Id), null, roads, routes: [route], chronicle: chronicle);
    }

    /// <summary>A building type of the content.</summary>
    private static BuildingDefinition Definition(BuildingTypeId id) =>
        _content.TryGetBuilding(id, out BuildingDefinition? type) ? type : throw new ArgumentException(id.Value);

    /// <summary>An amount as the engine reads it.</summary>
    private static Amount Amount(string text) => Simulation.State.Amount.TryParse(text, out Amount? amount) ? amount : throw new ArgumentException(text);

    /// <summary>
    /// The city with every producer's inputs at its store limit and its outputs taken away, in place of the couriers a real town would run;
    /// everything else, the Chronicle included, as it was.
    /// </summary>
    private static CityState Refilled(CityState city)
    {
        var buildings = new List<Building>();
        foreach (Building building in city.Buildings)
        {
            BuildingLevelDefinition level = Definition(building.TypeId).GetLevel(building.Level);
            var store = new Dictionary<ItemId, long>(building.Store);
            if (level.Recipe is not null && building.Phase == BuildingPhase.Idle)
            {
                foreach (ItemQuantity input in level.Recipe.Inputs)
                {
                    level.TryGetStorageLimit(input.Item, out long limit);
                    store[input.Item] = limit;
                }

                foreach (ItemQuantity output in level.Recipe.Outputs)
                {
                    store.Remove(output.Item);
                }
            }

            buildings.Add(new Building(
                building.Id, building.TypeId, building.X, building.Y, building.Level, building.AssignedWorkers, building.Phase, building.PhaseStartedAt,
                building.PhaseEndsAt, building.TargetLevel, building.CycleLabor, building.LaborRemaining, building.SegmentStartedAt,
                store.Where(pair => pair.Value > 0).ToArray(), building.Needs.ToArray(), building.Paused, building.QueuedOrder));
        }

        ChronicleState chronicle = city.Chronicle;
        return new CityState(
            city.Clock, city.Era, city.NextBuildingId, city.Purse, buildings, city.CompletedResearch, city.ActiveResearch, city.Roads,
            routes: city.Routes,
            chronicle: new ChronicleState(
                chronicle.OpenChapter,
                chronicle.Goals,
                chronicle.Produced.ToArray(),
                chronicle.Baseline.ToArray(),
                chronicle.OrdersFulfilled,
                chronicle.CaravansFulfilled,
                chronicle.TownNamed));
    }
}
