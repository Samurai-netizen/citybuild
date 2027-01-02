using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Settlement;

/// <summary>Exercises the founding Chronicle's independent Charter chapter and repeat-safe rewards.</summary>
public sealed class CharterChronicleTests
{
    /// <summary>The Charter chapter opens at research completion while regular goals and unclaimed rewards stay available.</summary>
    [Fact]
    public void Advance_CharterFinishesDuringARegularChapter_OpensTheEpilogueInParallel()
    {
        GameContent content = ContentAssert.Valid(EpilogueData());
        CityState city = City(buildings: [Idle(1, "depot", 0, 0), Idle(2, "school", 1, 0)],
            completedResearch: ["guild"], activeResearch: new ActiveResearch(new ResearchId("charter"), 1000, 1030));
        var epilogueGoal = new GoalId("g_free_hall");
        var regularGoal = new GoalId("g_regular_road");

        Simulator.Advance(city, content, 29);
        Assert.Equal(MutationErrorCode.GoalNotCompleted, GoalRules.ClaimGoalReward(city, content, epilogueGoal).ErrorCode);

        SettlementReport report = Simulator.Advance(city, content, 71);
        Assert.Equal(1, city.Chronicle.OpenChapter);
        Assert.True(ChronicleQueries.IsChapterOpen(city, content, 1));
        Assert.True(ChronicleQueries.IsChapterOpen(city, content, 2));
        Assert.True(city.Chronicle.TryGetGoal(epilogueGoal, out GoalRecord? completed));
        Assert.Equal(1030, completed.CompletedAt);
        Assert.Contains(epilogueGoal, report.CompletedGoals);
        Assert.False(city.TownHallTransformed);

        Assert.True(GoalRules.ClaimGoalReward(city, content, epilogueGoal).IsOk);
        Assert.Equal(MutationErrorCode.GoalAlreadyClaimed, GoalRules.ClaimGoalReward(city, content, epilogueGoal).ErrorCode);
        Assert.Equal(31, city.Purse);
        Assert.Equal(1, city.OwnedDecorations[new DecorationId("flag")]);

        Assert.True(RoadRules.PlaceRoads(city, content, [(0, 1)]).IsOk);
        Simulator.Advance(city, content, 0);
        Assert.True(city.Chronicle.TryGetGoal(regularGoal, out _));
        Assert.True(GoalRules.ClaimGoalReward(city, content, new GoalId("g_regular_hall")).IsOk);
        Assert.Equal(1, city.Chronicle.OpenChapter);
    }

    /// <summary>Completing the regular chapters early cannot open the Charter chapter.</summary>
    [Fact]
    public void Advance_RegularGoalsDoneBeforeCharter_KeepsEpilogueClosed()
    {
        GameContent content = ContentAssert.Valid(EpilogueData());
        CityState city = City(buildings: [Idle(1, "depot", 0, 0)], roads: [new RoadTile(0, 1, 1)]);

        Simulator.Advance(city, content, 100);

        Assert.Equal(1, city.Chronicle.OpenChapter);
        Assert.False(ChronicleQueries.IsChapterOpen(city, content, 2));
        Assert.False(city.Chronicle.TryGetGoal(new GoalId("g_free_hall"), out _));
    }

    /// <summary>A Charter chapter needs a regular predecessor and a reachable founding Charter.</summary>
    [Theory]
    [InlineData(true, false, 1)]
    [InlineData(false, true, 2)]
    public void Content_RejectsInvalidCharterChapter(bool misplaced, bool noFounding, int chapter)
    {
        GameContentData data = EpilogueData();
        if (misplaced)
        {
            data.Chapters![0]!.OpensWithCharter = true;
        }

        if (noFounding)
        {
            data.Founding = null;
        }

        GameContentResult result = GameContentFactory.Create(data);
        Assert.Contains(result.Errors, error => error.Path == $"chapters[{chapter}].opensWithCharter");
    }

    /// <summary>A founding catalog with one regular chapter and a two-form Hall that is already built for an epilogue goal.</summary>
    private static GameContentData EpilogueData() => ContentFixture.ValidWithChronicle(data =>
    {
        BuildingData hall = ContentFixture.Building(data, "depot");
        hall.MaxPerCity = 1;
        hall.Demolishable = false;
        hall.Cost = new();
        data.Founding = new FoundingData { Founders = 5, Hall = "depot", Cottage = "hut", CottageLimits = [3, 4] };
        data.Chapters =
        [
            new ChapterData
            {
                Number = 1, Name = "Founding",
                Goals =
                [
                    ContentFixture.Goal("g_regular_hall", "builder", new() { Kind = "buildingCount", Building = "depot", Count = 1 }),
                    ContentFixture.Goal("g_regular_road", "builder", new() { Kind = "roadTiles", Road = "road", Count = 1 }),
                ],
            },
            new ChapterData
            {
                Number = 2, Name = "Free Town", OpensWithCharter = true,
                Goals =
                [
                    ContentFixture.Goal("g_free_hall", "builder", new() { Kind = "buildingCount", Building = "depot", Count = 1 },
                        coins: 31, decoration: "flag"),
                ],
            },
        ];
    });
}
