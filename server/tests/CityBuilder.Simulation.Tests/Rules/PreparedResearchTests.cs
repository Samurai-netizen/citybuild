using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Checks financing, delivery priority and automatic handoff for a prepared research project.</summary>
public sealed class PreparedResearchTests
{
    /// <summary>The active prerequisite takes 50 seconds with the two assigned workers.</summary>
    private static readonly ResearchId _carpentry = new("carpentry");

    /// <summary>The prepared project takes 100 seconds after its prerequisite and five wood are in.</summary>
    private static readonly ResearchId _betterSaws = new("better_saws");

    /// <summary>Both projects receive wood at the school.</summary>
    private static readonly ItemId _wood = new("wood");

    /// <summary>Deliveries fill the active project first. The prepared project can work only after promotion and the last delivery.</summary>
    [Theory]
    [InlineData(10, 55)]
    [InlineData(55, 55)]
    [InlineData(100, 100)]
    public void Advance_PreparedProjectBeginsOnlyAfterPrerequisiteAndGoods(long lastArrival, long startsAt)
    {
        GameContent content = WithPreparation();
        CityState city = City(clock: 0, purse: 200,
            buildings: [Idle(1, "depot", 0, 0), Idle(2, "school", 1, 0, workers: 2), Idle(3, "hut", 2, 0)],
            trips: [Trip(1, 1, 2, "wood", 6, 0, 5), Trip(2, 1, 2, "wood", 2, 0, lastArrival)]);
        RulesAssert.Moved(CityRules.StartResearch(city, content, _carpentry), "gold=50", "");
        RulesAssert.Moved(CityRules.StartResearch(city, content, _betterSaws), "gold=61", "");
        Assert.Equal(8, CityQueries.ResearchNeedAt(city, content, city.Buildings[1], _wood));

        Assert.Equal(6, Simulator.Advance(city, content, 5).Delivered[_wood]);
        Assert.Equal(_carpentry, city.ActiveResearch?.Id);
        Assert.Equal(55, city.ActiveResearch?.EndsAt);
        Assert.Equal(2, CityQueries.ResearchNeedAt(city, content, city.Buildings[1], _wood));
        Assert.Empty(Simulator.Advance(city, content, 49).CompletedResearch);
        Assert.Equal(_carpentry, city.ActiveResearch?.Id);

        Assert.Equal(_carpentry, Assert.Single(Simulator.Advance(city, content, 1).CompletedResearch));
        Assert.Equal(_betterSaws, city.ActiveResearch?.Id);
        if (lastArrival > 55)
        {
            Assert.Null(city.ActiveResearch?.StartedAt);
            Simulator.Advance(city, content, lastArrival - 55);
        }

        Assert.Equal(startsAt, city.ActiveResearch?.StartedAt);
        Assert.Equal(startsAt + 100, city.ActiveResearch?.EndsAt);
        Assert.Equal(2, city.Buildings[1].AssignedWorkers);
        Assert.Equal(89, city.Purse);
        Assert.Equal(_betterSaws, Assert.Single(Simulator.Advance(city, content, 100).CompletedResearch));
    }

    /// <summary>Only a separate same-era project with no other missing prerequisites can be prepared, and only one fits.</summary>
    [Fact]
    public void StartResearch_InvalidPreparationKeepsExistingProjectsAndPurse()
    {
        GameContent content = WithPreparation();
        CityState city = City(purse: 112, buildings: [Idle(1, "school", 0, 0)]);
        RulesAssert.Ok(CityRules.StartResearch(city, content, _carpentry));
        RulesAssert.Rejected(MutationErrorCode.ResearchInProgress, city, c => CityRules.StartResearch(c, content, _carpentry));
        RulesAssert.Rejected(MutationErrorCode.ResearchLocked, city, c => CityRules.StartResearch(c, content, new ResearchId("guild")));
        RulesAssert.Rejected(MutationErrorCode.ResearchLocked, city, c => CityRules.StartResearch(c, content, new ResearchId("warehouses")));
        RulesAssert.Ok(CityRules.StartResearch(city, content, _betterSaws));
        RulesAssert.Rejected(MutationErrorCode.ResearchInProgress, city, c => CityRules.StartResearch(c, content, new ResearchId("tallying")));
        Assert.Equal(_carpentry, city.ActiveResearch?.Id);
        Assert.Equal(8, CityQueries.ResearchNeedAt(city, content, city.Buildings[0], _wood));
        Assert.Equal(1, city.Purse);
    }

    /// <summary>A staffed school and two funded projects that use the same material.</summary>
    private static GameContent WithPreparation() => ContentAssert.Valid(ContentFixture.ValidWith(data =>
    {
        data.Rules!.AllowPreparedResearch = true;
        data.Rules.ResearchBaselineWorkers = 1;
        ContentFixture.Level(data, "school", 1).MaxWorkers = 2;
        ContentFixture.Research(data, "carpentry").Cost!["wood"] = 3;
        ContentFixture.Research(data, "better_saws").Cost = new() { ["gold"] = 61, ["wood"] = 5 };
    }));
}
