using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>Checks the opt-in founding catalog and its level-five progression before the Town Charter.</summary>
public sealed class FoundingEra1ContentTests
{
    /// <summary>The separate catalog file used for the founding-era prototype.</summary>
    private const string _catalogFile = "era1-founding-content.json";

    /// <summary>The catalog has five levels for each of the 14 types and requires the other 15 nodes for the Charter.</summary>
    [Fact]
    public void Load_FoundingCatalog_HasAllLevelsAndResearch()
    {
        GameContent content = ContentAssert.Valid(ContentFile.ReadServer(_catalogFile));

        Assert.NotEqual(ContentAssert.Valid(ContentFile.ReadServer("era1-content.json")).ContentVersion, content.ContentVersion);
        FoundingDefinition founding = Assert.IsType<FoundingDefinition>(content.Founding);
        Assert.Equal(5, founding.Founders);
        Assert.Equal([3, 4, 4, 5, 6], founding.CottageLimits);
        BuildingDefinition hall = Assert.Single(content.Buildings, building => building.Id == founding.Hall);
        Assert.All(hall.Levels, level => Assert.Empty(level.Storage));
        Assert.Equal(14, content.Buildings.Count);
        Assert.All(content.Buildings, building => Assert.Equal(5, building.MaxLevel));
        Assert.Equal(16, content.Research.Count);
        ResearchDefinition charter = Assert.Single(content.Research, node => node.Effects.OfType<GrantCharterEffect>().Any());
        Assert.Equal(15, charter.Prerequisites.Count);
    }

    /// <summary>Without the Charter, the content graph can still reach every building level from the starting city.</summary>
    [Fact]
    public void Load_ExcludingTheCharter_ReachesEveryLevel()
    {
        GameContentData data = BeforeCharter();

        GameContent content = ContentAssert.Valid(data);

        Assert.Equal(70, content.Buildings.Sum(building => building.Levels.Count));
    }

    /// <summary>Removing one final upgrade effect is caught by the reachability check at the affected level.</summary>
    [Fact]
    public void Load_MissingTheFinalWoodcutterEffect_RejectsLevelFive()
    {
        GameContentData data = BeforeCharter();
        ResearchData guild = Assert.Single(data.Research!, node => node?.Id == "guild_of_masons")!;
        ResearchEffectData effect = Assert.Single(guild.Effects!, effect => effect?.Type == "maxLevelBonus" && effect.Building == "woodcutter")!;
        Assert.True(guild.Effects!.Remove(effect));

        ContentAssert.SingleError(data, ContentErrorCode.BuildingUnreachable, "buildings[woodcutter].levels[5]");
    }

    /// <summary>The opening chapter rewards founding the camp and making the first ordinary sale.</summary>
    [Fact]
    public void Load_FoundingChapter_RequiresTheHallAndFirstSale()
    {
        GameContent content = ContentAssert.Valid(ContentFile.ReadServer(_catalogFile));

        ChapterDefinition opening = Assert.Single(content.Chapters, chapter => chapter.Number == 1);
        Assert.Contains(opening.Goals, goal => goal.Condition.Building == content.Founding!.Hall);
        Assert.Contains(opening.Goals, goal => goal.Condition.Kind == GoalConditionKind.Produced
            && goal.Condition.Item == content.Currency && goal.Condition.Count == 10);
        Assert.DoesNotContain(opening.Goals, goal => goal.Condition.Item == new ItemId("logs"));
    }

    /// <summary>The first five chapters use their approved budgets and retain earlier discoveries and first bread.</summary>
    [Fact]
    public void Load_RegularChapters_UseApprovedRewardsAndCityCounters()
    {
        GameContent content = ContentAssert.Valid(ContentFile.ReadServer(_catalogFile));

        ChapterDefinition[] chapters = content.Chapters.Where(chapter => !chapter.OpensWithCharter).ToArray();
        Assert.Equal([450L, 600L, 800L, 1_000L, 1_200L], chapters.Select(chapter => chapter.Goals.Sum(goal => goal.Coins)));
        Assert.Contains(chapters[1].Goals, goal => goal.Condition.Kind == GoalConditionKind.SuppliesDelivered
            && goal.Condition.Item == new ItemId("logs"));
        Assert.Contains(chapters[2].Goals, goal => goal.Condition.Kind == GoalConditionKind.TilesDiscovered
            && goal.Condition.Area == 'C' && goal.Condition.Scope == GoalCounterScope.City);
        Assert.Contains(chapters[3].Goals, goal => goal.Condition.Kind == GoalConditionKind.Produced
            && goal.Condition.Item == new ItemId("bread") && goal.Condition.Count == 1 && goal.Condition.Scope == GoalCounterScope.City);
        Assert.Contains(chapters[3].Goals, goal => goal.Condition.Kind == GoalConditionKind.OrdersFulfilled && goal.Condition.Count == 3);
    }

    /// <summary>The Charter opens two milestones for each specialization with post-Charter counters and distinct decoration rewards.</summary>
    [Fact]
    public void Load_CharterChapter_HasSixIndependentMilestones()
    {
        GameContent content = ContentAssert.Valid(ContentFile.ReadServer(_catalogFile));

        ChapterDefinition epilogue = Assert.Single(content.Chapters, chapter => chapter.OpensWithCharter);
        Assert.Equal(6, epilogue.Number);
        Assert.Equal(6, epilogue.Goals.Count);
        Assert.All(epilogue.Goals, goal => Assert.Equal(0, goal.Coins));
        Assert.Equal(3, epilogue.Goals.Where(goal => goal.Decoration.HasValue).Select(goal => goal.Decoration).Distinct().Count());
        Assert.Equal([60L, 120L], CharterCounts(epilogue, GoalConditionKind.UpkeepConsumed));
        Assert.Equal([8L, 15L], CharterCounts(epilogue, GoalConditionKind.OrdersFulfilled));
        Assert.Equal([6L, 16L], CharterCounts(epilogue, GoalConditionKind.TilesDiscovered));
        Assert.All(epilogue.Goals, goal => Assert.Contains(goal.Conditions, condition => condition.Kind == GoalConditionKind.BuildingCount));
    }

    /// <summary>Returns the two thresholds for a Charter specialization, checking their counter scope.</summary>
    private static long[] CharterCounts(ChapterDefinition chapter, GoalConditionKind kind)
    {
        GoalCondition[] counters = chapter.Goals.SelectMany(goal => goal.Conditions).Where(condition => condition.Kind == kind).ToArray();
        Assert.All(counters, counter => Assert.Equal(GoalCounterScope.Charter, counter.Scope));
        return counters.Select(counter => counter.Count).ToArray();
    }

    /// <summary>Removes the Charter and goals from a copy to exercise the content graph with pre-Charter opportunities alone.</summary>
    private static GameContentData BeforeCharter()
    {
        GameContentData data = ContentFile.ReadServer(_catalogFile);
        Assert.Equal(1, data.Research!.RemoveAll(node => node?.Id == "town_charter"));
        data.Chapters = null;
        return data;
    }
}
