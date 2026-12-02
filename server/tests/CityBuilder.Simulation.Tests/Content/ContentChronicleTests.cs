using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using static CityBuilder.Simulation.Tests.Content.ContentFixture;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>
/// The Chronicle's content (M1-04, <c>04</c> sections 14 and 20, rule 17): how the decorations, chapters and goals are read, which values
/// each condition kind may carry, and that the factory refuses a Chronicle whose goals nothing in the content can satisfy. The fixture's
/// Chronicle has three chapters with every condition kind (<see cref="ContentFixture.Chronicle"/>, added by
/// <see cref="ContentFixture.ValidWithChronicle"/>).
/// </summary>
public sealed class ContentChronicleTests
{
    // "!" in these tests reaches into the valid fixture, which sets every value it touches (ContentFixture.Valid).

    /// <summary>The chapters keep their numbers, names and goals in file order, and every goal its condition and reward.</summary>
    [Fact]
    public void Create_Chapters_KeepTheirGoalsInFileOrderWithTheirValues()
    {
        GameContent content = ContentAssert.Valid(ValidWithChronicle());

        Assert.Equal([1, 2, 3], content.Chapters.Select(chapter => chapter.Number));
        Assert.Equal("Roads", content.Chapters[1].Name);
        Assert.Equal(["g_named", "g_all2", "g_boards"], content.Chapters[2].Goals.Select(goal => goal.Id.Value));
        Assert.True(content.TryGetGoal(new GoalId("g_camp2"), out GoalDefinition? camp));
        Assert.Equal((2, "builder", 20L, (DecorationId?)null), (camp.Chapter, camp.Advisor, camp.Coins, camp.Decoration));
        Assert.Equal(
            (GoalConditionKind.BuildingCount, (BuildingTypeId?)new BuildingTypeId("lumber_camp"), 2, 1L),
            (camp.Condition.Kind, camp.Condition.Building, camp.Condition.MinLevel, camp.Condition.Count));
        Assert.True(content.TryGetGoal(new GoalId("g_carpentry"), out GoalDefinition? carpentry));
        Assert.Equal((0L, (DecorationId?)new DecorationId("lamp")), (carpentry.Coins, carpentry.Decoration));
        Assert.Equal(new ResearchId("carpentry"), carpentry.Condition.Research);
        Assert.True(content.TryGetGoal(new GoalId("g_paths"), out GoalDefinition? paths));
        Assert.Equal((GoalConditionKind.RoadTiles, false, 2L), (paths.Condition.Kind, paths.Condition.Bridges, paths.Condition.Count));
        Assert.Equal(["flag", "lamp"], content.Decorations.Select(decoration => decoration.Id.Value));
    }

    /// <summary>A building count without <c>minLevel</c> counts level 1 and up; one without <c>building</c> counts any type.</summary>
    [Fact]
    public void Create_BuildingCountWithoutLevelOrType_CountsLevelOneOfAnyType()
    {
        GameContent content = ContentAssert.Valid(ValidWithChronicle(data => GoalOf(data, "g_hut").Condition!.Building = null));

        Assert.True(content.TryGetGoal(new GoalId("g_hut"), out GoalDefinition? hut));
        Assert.Equal((null, 1), (hut.Condition.Building, hut.Condition.MinLevel));
    }

    /// <summary>Content without chapters and decorations (the plain fixture, all M0 content, the golden fixtures) has no Chronicle.</summary>
    [Fact]
    public void Create_WithoutChaptersOrDecorations_HasNoChronicle()
    {
        GameContent content = ContentAssert.Valid(Valid());

        Assert.Empty(content.Chapters);
        Assert.Empty(content.Decorations);
    }

    /// <summary>Shape errors of the Chronicle, by (code, path): missing values, unknown kinds, values of another kind.</summary>
    private static readonly Dictionary<string, (ContentErrorCode Code, Action<GameContentData> Change)> _shapeErrors = new()
    {
        ["chapters[1].goals[g_hut].condition"] = (ContentErrorCode.MissingValue, data => GoalOf(data, "g_hut").Condition = null),
        ["chapters[1].goals[g_hut].advisor"] = (ContentErrorCode.MissingValue, data => GoalOf(data, "g_hut").Advisor = null),
        ["chapters[1].goals[g_hut].condition.kind"] = (ContentErrorCode.InvalidValue, data => GoalOf(data, "g_hut").Condition!.Kind = "built"),
        ["chapters[1].goals[g_hut].condition.count"] = (ContentErrorCode.MissingValue, data => GoalOf(data, "g_hut").Condition!.Count = null),
        ["chapters[1].goals[g_wood].condition.item"] = (ContentErrorCode.MissingValue, data => GoalOf(data, "g_wood").Condition!.Item = null),
        ["chapters[1].goals[g_wood].condition.building"] = (ContentErrorCode.UnexpectedValue, data => GoalOf(data, "g_wood").Condition!.Building = "hut"),
        ["chapters[1].goals[g_carpentry].condition.count"] = (ContentErrorCode.UnexpectedValue, data => GoalOf(data, "g_carpentry").Condition!.Count = 1),
        ["chapters[2].goals[g_paths].condition.road"] = (ContentErrorCode.InvalidValue, data => GoalOf(data, "g_paths").Condition!.Road = "canal"),
        ["chapters[3].goals[g_all2].condition.minLevel"] = (ContentErrorCode.MissingValue, data => GoalOf(data, "g_all2").Condition!.MinLevel = null),
        ["chapters[1].goals[g_hut].decoration"] = (ContentErrorCode.InvalidId, data => GoalOf(data, "g_hut").Decoration = "Big Lamp"),
        ["decorations[lamp].name"] = (ContentErrorCode.MissingValue, data => data.Decorations![0]!.Name = null),
    };

    /// <summary>Rule 17 errors, by (code, path): numbering, duplicates, references, numbers, and goals nothing can satisfy.</summary>
    private static readonly Dictionary<string, (ContentErrorCode Code, Action<GameContentData> Change)> _ruleErrors = new()
    {
        ["chapters[4]"] = (ContentErrorCode.ChaptersNotContiguous, data => Chapter(data, 3).Number = 4),
        ["chapters[2].goals"] = (ContentErrorCode.ValueTooSmall, data => Chapter(data, 2).Goals!.Clear()),
        ["chapters[2].goals[g_hut]"] = (ContentErrorCode.DuplicateId, data => GoalOf(data, "g_paths").Id = "g_hut"),
        ["decorations[lamp]"] = (ContentErrorCode.DuplicateId, data => data.Decorations!.Add(new DecorationData { Id = "lamp", Name = "Second Lamp" })),
        ["chapters[1].goals[g_hut].condition.building"] = (ContentErrorCode.UnknownReference, data => GoalOf(data, "g_hut").Condition!.Building = "castle"),
        ["chapters[1].goals[g_wood].condition.item"] = (ContentErrorCode.UnknownReference, data => GoalOf(data, "g_wood").Condition!.Item = "iron"),
        ["chapters[1].goals[g_carpentry].condition.research"] = (ContentErrorCode.UnknownReference, data => GoalOf(data, "g_carpentry").Condition!.Research = "alchemy"),
        ["chapters[1].goals[g_carpentry].decoration"] = (ContentErrorCode.UnknownReference, data => GoalOf(data, "g_carpentry").Decoration = "statue"),
        ["chapters[1].goals[g_hut].condition.count"] = (ContentErrorCode.NotPositive, data => GoalOf(data, "g_hut").Condition!.Count = 0),
        ["chapters[1].goals[g_hut].condition.minLevel"] = (ContentErrorCode.NotPositive, data => GoalOf(data, "g_hut").Condition!.MinLevel = 0),
        ["chapters[1].goals[g_hut].coins"] = (ContentErrorCode.Negative, data => GoalOf(data, "g_hut").Coins = -1),
        ["chapters[2].goals[g_camp2].condition.minLevel"] = (ContentErrorCode.GoalUnreachable, data => GoalOf(data, "g_camp2").Condition!.MinLevel = 3),
        ["chapters[3].goals[g_all2].condition.minLevel"] = (ContentErrorCode.GoalUnreachable, data => GoalOf(data, "g_all2").Condition!.MinLevel = 4),
        ["chapters[3].goals[g_boards].condition.item"] = (ContentErrorCode.GoalUnreachable, data => GoalOf(data, "g_boards").Condition!.Item = "gold"),
        ["chapters[2].goals[g_paths].condition.road"] = (ContentErrorCode.GoalUnreachable, data => GoalOf(data, "g_paths").Condition!.Road = "bridge"),
    };

    /// <summary>The paths of <see cref="_shapeErrors"/>.</summary>
    public static TheoryData<string> ShapeErrorPaths => new(_shapeErrors.Keys);

    /// <summary>The paths of <see cref="_ruleErrors"/>.</summary>
    public static TheoryData<string> RuleErrorPaths => new(_ruleErrors.Keys);

    /// <summary>A missing, unknown or misplaced value of the Chronicle gives exactly its shape error.</summary>
    [Theory]
    [MemberData(nameof(ShapeErrorPaths))]
    public void Create_ChronicleShapeError_ReportsItsCode(string path) =>
        ContentAssert.SingleError(ValidWithChronicle(_shapeErrors[path].Change), _shapeErrors[path].Code, path);

    /// <summary>A Chronicle that breaks rule 17 gives exactly its error.</summary>
    [Theory]
    [MemberData(nameof(RuleErrorPaths))]
    public void Create_ChronicleRuleError_ReportsItsCode(string path) =>
        ContentAssert.SingleError(ValidWithChronicle(_ruleErrors[path].Change), _ruleErrors[path].Code, path);

    /// <summary>More buildings of a type than its <c>maxPerCity</c> can never stand: the goal is unreachable.</summary>
    [Fact]
    public void Create_CountAboveMaxPerCity_ReportsGoalUnreachable() =>
        ContentAssert.SingleError(
            ValidWithChronicle(data => GoalOf(data, "g_hut").Condition!.Building = "school").Also(data => GoalOf(data, "g_hut").Condition!.Count = 2),
            ContentErrorCode.GoalUnreachable,
            "chapters[1].goals[g_hut].condition.count");

    /// <summary>With merchant orders in the content, goals that count fulfilled orders and caravans are valid (M1-05).</summary>
    [Fact]
    public void Create_OrderGoalsWithOrders_AreKept()
    {
        GameContent content = ContentAssert.Valid(ValidWithOrders());

        Assert.Equal(["g_named", "g_order", "g_caravan", "g_all2", "g_boards"], content.Chapters[2].Goals.Select(goal => goal.Id.Value));
    }

    /// <summary>
    /// Without merchant orders nothing is ever fulfilled: a goal counting orders or caravans can never be met (rule 17; owner, 2026-12-01:
    /// refused only when the content has no orders).
    /// </summary>
    [Theory]
    [InlineData(0, "g_order")]
    [InlineData(1, "g_caravan")]
    public void Create_OrderGoalWithoutOrders_ReportsGoalUnreachable(int index, string goal) =>
        ContentAssert.SingleError(
            ValidWithChronicle(data => Chapter(data, 3).Goals!.Add(OrderGoals()[index])),
            ContentErrorCode.GoalUnreachable,
            "chapters[3].goals[" + goal + "].condition");

    /// <summary>A route goal in content without a courier station can never be met.</summary>
    [Fact]
    public void Create_RoutesWithoutACourierStation_ReportsGoalUnreachable() =>
        ContentAssert.SingleError(
            ValidWithChronicle(data => data.Buildings!.RemoveAll(building => building!.Kind == "courierStation")),
            ContentErrorCode.GoalUnreachable,
            "chapters[2].goals[g_route].condition");
}

/// <summary>A small helper for chaining two changes of fixture data in one expression.</summary>
internal static class GameContentDataChange
{
    /// <summary>Applies <paramref name="change"/> to the data and returns it.</summary>
    public static GameContentData Also(this GameContentData data, Action<GameContentData> change)
    {
        change(data);
        return data;
    }
}
