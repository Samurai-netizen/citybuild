using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Exercises the shared workforce and exact work at opt-in construction projects.</summary>
public sealed class ConstructionCrewTests
{
    /// <summary>The crew fixture builds a lumber camp in 900 worker-seconds.</summary>
    private static readonly BuildingTypeId _camp = new("lumber_camp");

    /// <summary>A third site can be ordered while ten residents build two sites of five each.</summary>
    [Fact]
    public void TransferWorkers_TwoSitesAtFiveEach_RejectsSixOnEitherSite()
    {
        GameContent content = WithCrews();
        CityState city = City(clock: 0, purse: 200, buildings: [Idle(1, "hut", 0, 0, level: 2), Idle(2, "hut", 1, 0, level: 2)]);
        Building first = PlaceCamp(city, content, 2);
        Building second = PlaceCamp(city, content, 3);
        Building third = PlaceCamp(city, content, 4);

        Assert.All(new[] { first, second, third }, site =>
        {
            Assert.Equal(BuildingPhase.Constructing, site.Phase);
            Assert.Null(site.PhaseEndsAt);
        });

        RulesAssert.Ok(CityRules.TransferWorkers(city, content, [], [(first.Id, 5), (second.Id, 5)]));
        Assert.Equal(0, CityQueries.FreeWorkers(city, content));
        Assert.Equal(268, first.PhaseEndsAt);
        Assert.Equal(first.PhaseEndsAt, second.PhaseEndsAt);
        Assert.Null(third.PhaseEndsAt);
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city, c => CityRules.AssignConstructionWorkers(c, content, first.Id, 6));
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city, c => CityRules.AssignConstructionWorkers(c, content, second.Id, 6));
        RulesAssert.Rejected(MutationErrorCode.InsufficientWorkers, city, c => CityRules.AssignConstructionWorkers(c, content, third.Id, 1));

        SettlementReport completion = Simulator.Advance(city, content, 268);
        Assert.Equal([first.Id, second.Id], completion.CompletedBuildings);
        Assert.Equal(10, CityQueries.FreeWorkers(city, content));
        Assert.False(third.IsBuilt);
    }

    /// <summary>Completed research adds slots per site and never adds residents to a crew.</summary>
    [Theory]
    [InlineData("guild", 6, 244)]
    [InlineData("boots", 7, 228)]
    public void AssignConstructionWorkers_CompletedResearchRaisesOnlyTheCrewLimit(string research, int cap, int duration)
    {
        GameContent content = WithCrews();
        CityState city = City(clock: 0, purse: 200, buildings: [Idle(1, "hut", 0, 0, level: 2), Idle(2, "hut", 1, 0, level: 2)],
            completedResearch: research == "guild" ? ["carpentry", "tallying"] : ["carpentry", "tallying", "guild"],
            activeResearch: new ActiveResearch(new ResearchId(research), 0, 1));
        Building site = PlaceCamp(city, content, 2);
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city, c => CityRules.AssignConstructionWorkers(c, content, site.Id, cap));

        Simulator.Advance(city, content, 1);
        Assert.Equal(0, site.ConstructionWorkers);
        Assert.Null(site.PhaseEndsAt);
        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, site.Id, cap));
        Assert.Equal(1 + duration, site.PhaseEndsAt);
        Assert.Equal(10 - cap, CityQueries.FreeWorkers(city, content));
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city, c => CityRules.AssignConstructionWorkers(c, content, site.Id, cap + 1));
    }

    /// <summary>The approved three-worker segment, pause and five-worker segment complete at second 336.</summary>
    [Theory]
    [InlineData(false, 0, 336)]
    [InlineData(true, 1_000, 1_336)]
    public void Advance_PauseAndResume_RetainsExactWork(bool split, long start, long finish)
    {
        GameContent content = WithCrews();
        CityState city = City(clock: start, purse: 100, buildings: [Idle(1, "hut", 0, 0, level: 2)]);
        Building site = PlaceCamp(city, content, 1);
        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, site.Id, 3));
        Simulator.Advance(city, content, split ? 37 : 100);
        if (split)
        {
            Simulator.Advance(city, content, 63);
        }

        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, site.Id, 0));
        Assert.Equal(656_000_000, site.ConstructionWorkRemaining);
        Assert.Null(site.PhaseEndsAt);
        Assert.Equal(5, CityQueries.FreeWorkers(city, content));
        Simulator.Advance(city, content, 40);
        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, site.Id, 5));

        Assert.Equal(finish, site.PhaseEndsAt);
        Simulator.Advance(city, content, 195);
        Assert.Equal(BuildingPhase.Constructing, site.Phase);
        Simulator.Advance(city, content, 1);
        Assert.Equal(BuildingPhase.Idle, site.Phase);
        Assert.Equal(0, site.ConstructionWorkers);
        Assert.Equal(0, site.ConstructionWorkRemaining);
        Assert.Equal(5, CityQueries.FreeWorkers(city, content));
    }

    /// <summary>A single transfer can release production staff and fill a crew, with no writes if a later site is invalid.</summary>
    [Fact]
    public void TransferWorkers_MovesResidentsBetweenProductionAndConstructionAtomically()
    {
        GameContent content = WithCrews();
        CityState city = City(clock: 0, purse: 100, buildings: [Idle(1, "hut", 0, 0), Idle(2, "lumber_camp", 1, 0, workers: 3)]);
        Building site = PlaceCamp(city, content, 2);
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city,
            c => CityRules.TransferWorkers(c, content, [(2, 0)], [(site.Id, 6)]));
        Assert.Equal(0, site.ConstructionWorkers);
        Assert.Null(site.PhaseEndsAt);

        RulesAssert.Ok(CityRules.TransferWorkers(city, content, [(2, 0)], [(site.Id, 3)]));
        Assert.Equal(0, CityQueries.FreeWorkers(city, content));
        Assert.Equal(0, city.Buildings[1].AssignedWorkers);
        RulesAssert.Ok(CityRules.DemolishBuilding(city, content, site.Id, confirmLoss: false));
        Assert.Equal(3, CityQueries.FreeWorkers(city, content));
    }

    /// <summary>Goods can reach either an empty or a staffed site, but labor starts only when both inputs are ready.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Advance_LastConstructionGood_RequiresAStaffedCrew(bool staffBeforeDelivery)
    {
        GameContent content = WithCrews();
        CityState city = City(clock: 0, purse: 100,
            buildings: [Idle(1, "hut", 0, 0), Idle(2, "depot", 1, 0, store: [("wood", 1)])],
            completedResearch: ["carpentry"]);
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, new BuildingTypeId("workshop"), 2, 0));
        Building site = city.Buildings[^1];
        if (staffBeforeDelivery)
        {
            RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, site.Id, 1));
            Assert.Null(site.PhaseEndsAt);
            Assert.Equal(2, CityQueries.FreeWorkers(city, content));
        }

        Assert.True(Amount.TryParse("all", out Amount? all));
        RulesAssert.Ok(TripRules.StartTrip(city, content, 2, site.Id, new ItemId("wood"), all!));
        long arrival = Assert.Single(city.Trips).ArrivesAt;
        Simulator.Advance(city, content, arrival);
        Assert.Empty(site.Needs);
        if (!staffBeforeDelivery)
        {
            Assert.Null(site.PhaseEndsAt);
            RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, site.Id, 1));
        }

        Assert.Equal(arrival + 900, site.PhaseEndsAt);
    }

    /// <summary>A ready upgrade keeps producing until staffed and retains its exact work and separate job assignments on pause.</summary>
    [Fact]
    public void UpgradeBuilding_CoinsOnly_WaitsForCrewAndPreservesWork()
    {
        GameContent content = WithCrews(data =>
        {
            Extend(data);
            ContentFixture.Level(data, "workshop", 2).UpgradeSeconds = 900;
        });
        Building workshop = Idle(3, "workshop", 2, 0, workers: 2, store: [("wood", 6)]);
        CityState city = City(clock: 0, purse: 100,
            buildings: [Idle(1, "hut", 0, 0, level: 2), Idle(2, "hut", 1, 0), workshop], completedResearch: ["carpentry"]);
        Simulator.Advance(city, content, 0);

        RulesAssert.Moved(CityRules.UpgradeBuilding(city, content, workshop.Id), spent: "gold=30", refunded: "");
        Assert.Equal(45, workshop.PhaseEndsAt);
        Assert.True(workshop.HasUpgradeWaiting);
        Assert.Equal(0, CityQueries.BuildersBusy(city));
        RulesAssert.Rejected(MutationErrorCode.BuildingBusy, city, c => CityRules.UpgradeBuilding(c, content, workshop.Id));
        RulesAssert.Rejected(MutationErrorCode.BuildingBusy, city, c => CityRules.DemolishBuilding(c, content, workshop.Id, confirmLoss: true));
        Simulator.Advance(city, content, 45);
        Assert.Equal(1, workshop.GetStock(new ItemId("boards")));

        RulesAssert.Moved(CityRules.TransferWorkers(city, content, [(workshop.Id, 1)], [(workshop.Id, 3)]), spent: "", refunded: "wood=2");
        Assert.Equal(BuildingPhase.Upgrading, workshop.Phase);
        Assert.Equal(4, workshop.GetStock(new ItemId("wood")));
        Simulator.Advance(city, content, 100);
        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, workshop.Id, 0));
        Assert.Equal(656_000_000, workshop.ConstructionWorkRemaining);
        Assert.Null(workshop.PhaseEndsAt);
        Assert.Equal(BuildingPhase.Upgrading, workshop.Phase);
        Simulator.Advance(city, content, 40);
        Assert.Equal(1, workshop.GetStock(new ItemId("boards")));

        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, workshop.Id, 5));
        Assert.Equal(45 + 336, workshop.PhaseEndsAt);
        Simulator.Advance(city, content, 195);
        Assert.Equal(1, workshop.Level);
        Simulator.Advance(city, content, 1);
        Assert.Equal(2, workshop.Level);
        Assert.Equal(1, workshop.AssignedWorkers);
        Assert.Equal(0, workshop.ConstructionWorkers);
        Assert.Equal(0, workshop.ConstructionWorkRemaining);
        Assert.Equal(7, CityQueries.FreeWorkers(city, content));
    }

    /// <summary>Local goods and delivered goods both wait for a crew and leave a producing building's timer alone until work starts.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void UpgradeBuilding_LastGood_StartsOnlyWithCrew(bool useLocalStock, bool staffBeforeGoods)
    {
        GameContent content = WithCrews(data => ContentFixture.Level(data, "lumber_camp", 2).UpgradeCost!["wood"] = 1);
        Building camp = Idle(2, "lumber_camp", 1, 0, workers: 1, store: useLocalStock ? [("wood", 1)] : []);
        CityState city = City(clock: 0, purse: 100,
            buildings: [Idle(1, "hut", 0, 0, level: 2), camp, Idle(3, "depot", 2, 0, store: [("wood", 1)])]);
        Simulator.Advance(city, content, 0);
        RulesAssert.Ok(CityRules.UpgradeBuilding(city, content, camp.Id));
        if (staffBeforeGoods)
        {
            RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, camp.Id, 1));
            Assert.Equal(40, camp.PhaseEndsAt);
        }

        if (useLocalStock)
        {
            RulesAssert.Moved(CityRules.SupplyUpgradeFromLocalStock(city, content, camp.Id), spent: "wood=1", refunded: "");
        }
        else
        {
            Assert.True(Amount.TryParse("all", out Amount? all));
            RulesAssert.Ok(TripRules.StartTrip(city, content, 3, camp.Id, new ItemId("wood"), all!));
            long arrival = Assert.Single(city.Trips).ArrivesAt;
            Assert.InRange(arrival, 1, 39);
            Simulator.Advance(city, content, arrival);
        }

        Assert.Empty(camp.Needs);
        if (!staffBeforeGoods)
        {
            Assert.True(camp.HasUpgradeWaiting);
            Assert.Equal(40, camp.PhaseEndsAt);
            Simulator.Advance(city, content, 40 - city.Clock);
            Assert.Equal(1, camp.GetStock(new ItemId("wood")));
            RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, camp.Id, 1));
        }

        Assert.Equal(BuildingPhase.Upgrading, camp.Phase);
        Assert.Equal(city.Clock + 12, camp.PhaseEndsAt);
        Simulator.Advance(city, content, 40);
        Assert.Equal(2, camp.Level);
        Assert.Equal(0, camp.ConstructionWorkers);
        Assert.Equal(4, CityQueries.FreeWorkers(city, content));
    }

    /// <summary>Founders can complete the first hall with no housing, coins or delivered goods.</summary>
    [Fact]
    public void PlaceBuilding_FoundersBuildTheirFreeFirstHall()
    {
        GameContent content = WithCrews(data =>
        {
            BuildingData hallDefinition = ContentFixture.Building(data, "depot");
            hallDefinition.MaxPerCity = 1;
            hallDefinition.Demolishable = false;
            hallDefinition.Cost = new();
            data.Founding = new FoundingData { Founders = 5, Hall = "depot", Cottage = "hut", CottageLimits = [3, 4] };
        }, withChronicle: true);
        CityState city = City(clock: 0);
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, new BuildingTypeId("depot"), 0, 0));
        Building hall = Assert.Single(city.Buildings);
        Assert.Null(hall.PhaseEndsAt);
        Assert.Empty(hall.Needs);

        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, hall.Id, 5));
        Assert.Equal(0, CityQueries.FreeWorkers(city, content));
        Simulator.Advance(city, content, 1);
        Assert.False(hall.IsBuilt);
        Simulator.Advance(city, content, 1);
        Assert.True(hall.IsBuilt);
        Assert.Equal(5, CityQueries.FreeWorkers(city, content));
    }

    /// <summary>The research-unlocked crew sizes use the approved rates without any contribution from the hall's level.</summary>
    [Theory]
    [InlineData(0, null)]
    [InlineData(1, 900)]
    [InlineData(2, 500)]
    [InlineData(3, 369)]
    [InlineData(4, 305)]
    [InlineData(5, 268)]
    [InlineData(6, 244)]
    [InlineData(7, 228)]
    public void AssignConstructionWorkers_TwoResearchBonuses_UseExactSiteRate(int workers, int? duration)
    {
        GameContent content = WithCrews();
        CityState city = City(clock: 0, purse: 100, buildings: [Idle(1, "hut", 0, 0, level: 2), Idle(2, "hut", 1, 0)],
            completedResearch: ["carpentry", "tallying", "guild", "boots"]);
        Building site = PlaceCamp(city, content, 2);
        Assert.Equal(0, site.ConstructionWorkers);
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city, c => CityRules.AssignConstructionWorkers(c, content, site.Id, 8));

        RulesAssert.Ok(CityRules.AssignConstructionWorkers(city, content, site.Id, workers));
        Assert.Equal((long?)duration, site.PhaseEndsAt);
    }

    /// <summary>A catalog without crews still starts a timer at placement and refuses a construction assignment.</summary>
    [Fact]
    public void PlaceBuilding_WithoutCrews_KeepsLegacyTimer()
    {
        CityState city = City(clock: 0, purse: 100);
        Building site = PlaceCamp(city, TestContent, 0);
        Assert.Equal(10, site.PhaseEndsAt);
        RulesAssert.Rejected(MutationErrorCode.InvalidArgument, city, c => CityRules.AssignConstructionWorkers(c, TestContent, site.Id, 1));
        Simulator.Advance(city, TestContent, 10);
        Assert.Equal(BuildingPhase.Idle, site.Phase);
    }

    /// <summary>Orders a camp through the normal placement rule and returns its site.</summary>
    private static Building PlaceCamp(CityState city, GameContent content, int x)
    {
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _camp, x, 0));
        return city.Buildings[^1];
    }

    /// <summary>Enables the approved crew rates and research bonuses, with optional changes for the project under test.</summary>
    private static GameContent WithCrews(Action<GameContentData>? change = null, bool withChronicle = false)
    {
        GameContentData data = withChronicle ? ContentFixture.ValidWithChronicle() : ContentFixture.Valid();
        ContentFixture.Building(data, "lumber_camp").BuildSeconds = 900;
        BuildingData workshop = ContentFixture.Building(data, "workshop");
        workshop.BuildSeconds = 900;
        workshop.Cost!["wood"] = 1;
        ResearchData guild = data.Research!.OfType<ResearchData>().Single(research => research.Id == "guild");
        guild.Effects![1] = new ResearchEffectData { Type = "constructionCrewLimitBonus", Amount = 1 };
        ResearchData boots = data.Research!.OfType<ResearchData>().Single(research => research.Id == "boots");
        boots.Effects = [.. boots.Effects!, new ResearchEffectData { Type = "constructionCrewLimitBonus", Amount = 1 }];
        data.ConstructionCrews = new ConstructionCrewData
        {
            BaseLimit = 5,
            WorkUnitsPerWorkerSecond = 1_000_000,
            ContributionNumerator = 4,
            ContributionDenominator = 5,
            ShortageSpeedPermille = 500,
        };
        change?.Invoke(data);
        return ContentAssert.Valid(data);
    }
}
