using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Exercises the survey queue through rules and settlement with the live map.</summary>
public sealed class SurveyRulesTests
{
    /// <summary>The Era I map and survey station.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>The tiles finish individually and only accumulate work with an active crew.</summary>
    [Theory]
    [InlineData(1, 3, 200)]
    [InlineData(1, 4, 150)]
    [InlineData(2, 6, 100)]
    public void Advance_OnlyWorksWithMinimumCrew_AndFollowsQueueOrder(int level, int workers, long seconds)
    {
        CityState city = CreateCity(level);
        var first = new SurveyTile(10, 9);
        var second = new SurveyTile(10, 8);
        Assert.True(SurveyRules.SetQueue(city, _content, 1, [first, second]).IsOk);
        Simulator.Advance(city, _content, 700);
        Assert.False(CityQueries.IsLandOpen(city, _content, first.X, first.Y));

        Assert.True(CityRules.AssignWorkers(city, _content, 1, workers).IsOk);
        Simulator.Advance(city, _content, seconds - 1);
        Assert.False(CityQueries.IsLandOpen(city, _content, first.X, first.Y));

        Assert.True(CityRules.AssignWorkers(city, _content, 1, 2).IsOk);
        Simulator.Advance(city, _content, 701);
        Assert.True(CityRules.AssignWorkers(city, _content, 1, workers).IsOk);
        Simulator.Advance(city, _content, 1);
        Assert.True(CityQueries.IsLandOpen(city, _content, first.X, first.Y));
        Assert.False(CityQueries.IsLandOpen(city, _content, second.X, second.Y));

        Simulator.Advance(city, _content, seconds);
        Assert.True(CityQueries.IsLandOpen(city, _content, second.X, second.Y));
    }

    /// <summary>The far bank is reachable at a bridge landing, but a river tile itself is not a survey target.</summary>
    [Fact]
    public void SetQueue_RequiresBridgeForFirstFarBankTile()
    {
        CityState city = CreateCity(1);
        var landing = new SurveyTile(21, 14);
        Assert.Equal(MutationErrorCode.LandClosed, SurveyRules.SetQueue(city, _content, 1, [landing]).ErrorCode);
        Assert.True(RoadRules.PlaceRoads(city, _content, [(20, 14)]).IsOk);
        Assert.True(SurveyRules.SetQueue(city, _content, 1, [landing]).IsOk);
        Assert.Equal(MutationErrorCode.TerrainBlocked, SurveyRules.SetQueue(city, _content, 1, [new SurveyTile(20, 14)]).ErrorCode);
    }

    /// <summary>A chain can be planned ahead in order, within the current station's queue limit.</summary>
    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 8)]
    public void SetQueue_RejectsDuplicatesGapsAndOverflow(int level, int limit)
    {
        CityState city = CreateCity(level);
        SurveyTile[] chain = Enumerable.Range(1, limit + 1).Select(offset => new SurveyTile(10, 10 - offset)).ToArray();
        Assert.Equal(MutationErrorCode.LandClosed, SurveyRules.SetQueue(city, _content, 1, [chain[1]]).ErrorCode);
        Assert.Equal(MutationErrorCode.InvalidArgument, SurveyRules.SetQueue(city, _content, 1, [chain[0], chain[0]]).ErrorCode);
        Assert.Equal(MutationErrorCode.InvalidArgument, SurveyRules.SetQueue(city, _content, 1, chain).ErrorCode);
        Assert.True(SurveyRules.SetQueue(city, _content, 1, chain[..limit]).IsOk);
    }

    /// <summary>A built office and enough housing to exercise every supported crew size.</summary>
    private static CityState CreateCity(int level) => new(
        0, 1, 5, 1000,
        [
            new Building(1, new BuildingTypeId("survey_station"), 15, 15, level, 2, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new Building(2, new BuildingTypeId("house"), 16, 15, 2, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new Building(3, new BuildingTypeId("house"), 17, 15, 2, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new Building(4, new BuildingTypeId("house"), 18, 15, 2, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
        ],
        [new ResearchId("bridge_building"), new ResearchId("land_survey")],
        null);
}
