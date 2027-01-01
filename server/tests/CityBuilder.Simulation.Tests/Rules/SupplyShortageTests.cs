using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Checks exact work and timer transitions when the founding city's supplies run out or are replenished.</summary>
public sealed class SupplyShortageTests
{
    /// <summary>A two-person crew takes 34 seconds supplied and 67 seconds with either shortage or both.</summary>
    [Theory]
    [InlineData(1, 1, 34)]
    [InlineData(0, 1, 67)]
    [InlineData(1, 0, 67)]
    [InlineData(0, 0, 67)]
    public void Advance_CrewSpeed_UsesOneShortageMultiplier(int timber, int bread, long end)
    {
        GameContent content = WithSupplies();
        CityState city = City(clock: 0, purse: 100,
            buildings: [Idle(1, "depot", 0, 0), Idle(2, "hut", 1, 0, level: 3)],
            supplies: new SupplyState(timberStock: timber, breadStock: bread));
        Building project = OrderCamp(city, content);

        Simulator.Advance(city, content, end - 1);

        Assert.Equal(end, project.PhaseEndsAt);
        Assert.Equal(BuildingPhase.Constructing, project.Phase);
        Assert.Single(Simulator.Advance(city, content, 1).CompletedBuildings);
    }

    /// <summary>Grace protects a staffed crew even with an empty pantry, and a city with no bread demand needs only timber.</summary>
    [Theory]
    [InlineData(2, 0, 65)]
    [InlineData(0, 1, 34)]
    public void Advance_GraceAndSelfFedCottages_UseFullSpeedWhileCovered(long grace, int timber, long end)
    {
        GameContent content = WithSupplies(data => data.Upkeep!.FoundingGraceSeconds = grace);
        CityState city = City(clock: 0, purse: 100, buildings: [Idle(1, "depot", 0, 0)],
            supplies: new SupplyState(timberStock: timber));
        Building project = OrderCamp(city, content);

        Simulator.Advance(city, content, end - 1);

        Assert.Equal(end, project.PhaseEndsAt);
        Assert.Single(Simulator.Advance(city, content, 1).CompletedBuildings);
    }

    /// <summary>Depletion, optional same-second refill, and later refill preserve all elapsed crew work.</summary>
    [Theory]
    [InlineData(2, 34)]
    [InlineData(5, 35)]
    public void Advance_CrewDepletionAndRefill_UsesExactWorkAndKeepsSplitInvariant(long arrival, long end)
    {
        GameContent content = WithSupplies();
        // Recreate the same paid coverage and incoming load for both settlement splits.
        CityState MakeCity() => City(clock: 0, purse: 100,
            buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 1, 0)],
            trips: [Trip(1, 2, 1, "wood", 1, 0, arrival)],
            supplies: new SupplyState(timberCoverage: 10));
        CityState whole = MakeCity();
        CityState split = MakeCity();
        Building wholeProject = OrderCamp(whole, content);
        Building splitProject = OrderCamp(split, content);

        Simulator.Advance(whole, content, arrival);
        Simulator.Advance(split, content, 2);
        Simulator.Advance(split, content, arrival - 2);

        Assert.Equal(end, wholeProject.PhaseEndsAt);
        Assert.Equal(wholeProject.PhaseEndsAt, splitProject.PhaseEndsAt);
        Assert.Equal(wholeProject.ConstructionWorkRemaining, splitProject.ConstructionWorkRemaining);
        Assert.Equal(whole.Supplies.TimberCoverage, split.Supplies.TimberCoverage);
        Assert.Single(Simulator.Advance(whole, content, end - arrival).CompletedBuildings);
        Assert.Single(Simulator.Advance(split, content, end - arrival).CompletedBuildings);
    }

    /// <summary>Builds a synthetic upkeep catalog with approved crew rates and a project that exposes finish rounding.</summary>
    private static GameContent WithSupplies(Action<GameContentData>? change = null) =>
        ContentAssert.Valid(UpkeepContentTests.WithUpkeep(data =>
        {
            data.Upkeep!.FoundingGraceSeconds = 0;
            data.ConstructionCrews = new ConstructionCrewData
            {
                BaseLimit = 5,
                WorkUnitsPerWorkerSecond = 1_000_000,
                ContributionNumerator = 4,
                ContributionDenominator = 5,
                ShortageSpeedPermille = 500,
            };
            ResearchData guild = data.Research!.OfType<ResearchData>().Single(research => research.Id == "guild");
            guild.Effects![1] = new ResearchEffectData { Type = "constructionCrewLimitBonus", Amount = 1 };
            ContentFixture.Building(data, "lumber_camp").BuildSeconds = 60;
            change?.Invoke(data);
        }));

    /// <summary>Orders and staffs a sixty-worker-second project at a fixed empty location.</summary>
    private static Building OrderCamp(CityState city, GameContent content)
    {
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, new BuildingTypeId("lumber_camp"), 3, 0));
        Building project = city.Buildings[^1];
        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, project.Id, 2));
        return project;
    }
}
