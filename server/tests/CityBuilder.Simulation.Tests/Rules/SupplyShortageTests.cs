using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Display;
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

    /// <summary>A supplied recipe keeps its exact fractional work and reservations through staffing, manual pause and a refill.</summary>
    [Fact]
    public void Advance_ProductionShortage_PreservesWorkAndReservationsAcrossStaffing()
    {
        GameContent content = WithSupplies(data =>
        {
            ContentFixture.Building(data, "workshop").ShortageSpeedPermille = 500;
            data.Rules!.MinCycleSeconds = 1;
            ContentFixture.Level(data, "workshop", 1).Recipe!.Labor = 5;
        });
        var wood = new ItemId("wood");
        var boards = new ItemId("boards");
        Building workshop = Idle(3, "workshop", 2, 0, workers: 1, store: [("wood", 4)]);
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 1, 0), workshop],
            trips: [Trip(1, 2, 1, "wood", 1, 0, 4)], supplies: new SupplyState(timberCoverage: 5));

        Assert.Equal(2, Simulator.Advance(city, content, 2).Consumed[wood]);
        Assert.Equal(300, ProgressDisplay.ProgressPermille(workshop, city.Clock));
        Assert.Equal(9, workshop.PhaseEndsAt);
        Assert.Equal(1, CityQueries.Reserved(content, workshop, boards));
        RulesAssert.Ok(CityRules.SetPaused(city, content, workshop.Id, true));
        RulesAssert.Ok(CityRules.AssignWorkers(city, content, workshop.Id, 0));

        Assert.Empty(Simulator.Advance(city, content, 2).Produced);
        Assert.Equal(300, ProgressDisplay.ProgressPermille(workshop, city.Clock));
        Assert.Null(workshop.PhaseEndsAt);
        Assert.Equal(1, CityQueries.Reserved(content, workshop, boards));
        RulesAssert.Ok(CityRules.AssignWorkers(city, content, workshop.Id, 2));
        Assert.Empty(Simulator.Advance(city, content, 1).Produced);
        Assert.Equal(700, ProgressDisplay.ProgressPermille(workshop, city.Clock));
        Assert.Equal(6, workshop.PhaseEndsAt);

        SettlementReport finish = Simulator.Advance(city, content, 10);
        Assert.Equal(1, finish.Produced[boards]);
        Assert.Empty(finish.Consumed);
        Assert.Equal(2, workshop.GetStock(wood));
        Assert.True(workshop.Paused);
    }

    /// <summary>A whole advance and a split at shortage and refill boundaries finish exactly the same recipe batches.</summary>
    [Theory]
    [InlineData(0, 8)]
    [InlineData(500, 7)]
    public void Advance_RecipeSpeedChanges_KeepIdenticalStateWhenTimeIsSplit(int speed, long firstFinish)
    {
        GameContent content = WithSupplies(data =>
        {
            ContentFixture.Building(data, "workshop").ShortageSpeedPermille = speed;
            data.Rules!.MinCycleSeconds = 1;
            ContentFixture.Level(data, "workshop", 1).Recipe!.Labor = 5;
        });
        var boards = new ItemId("boards");

        // A single paid second is followed by a delivery at second four.
        CityState MakeCity() => City(clock: 0,
            buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 1, 0), Idle(3, "workshop", 2, 0, workers: 1, store: [("wood", 4)])],
            trips: [Trip(1, 2, 1, "wood", 1, 0, 4)], supplies: new SupplyState(timberCoverage: 5));

        CityState whole = MakeCity();
        CityState split = MakeCity();
        Assert.Empty(Simulator.Advance(whole, content, firstFinish - 1).Produced);
        Simulator.Advance(split, content, 1);
        Assert.Empty(Simulator.Advance(split, content, 3).Produced);
        Assert.Equal(firstFinish, split.Buildings[2].PhaseEndsAt);
        Assert.Empty(Simulator.Advance(split, content, firstFinish - 5).Produced);

        Assert.Equal(1, Simulator.Advance(whole, content, 1).Produced[boards]);
        Assert.Equal(1, Simulator.Advance(split, content, 1).Produced[boards]);
        Assert.Equal(whole.Buildings[2].PhaseEndsAt, split.Buildings[2].PhaseEndsAt);
        Assert.Equal(whole.Supplies.TimberCoverage, split.Supplies.TimberCoverage);
    }

    /// <summary>A stopped recipe keeps its inputs at the start; a delivery can start it while upkeep time is stopped.</summary>
    [Fact]
    public void Advance_ZeroSpeedRecipe_WaitsForRefillBeforeUsingInputs()
    {
        GameContent content = WithSupplies(data => ContentFixture.Building(data, "workshop").ShortageSpeedPermille = 0);
        Building workshop = Idle(3, "workshop", 2, 0, workers: 1, store: [("wood", 2)]);
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 1, 0), workshop],
            trips: [Trip(1, 2, 1, "wood", 1, 0, 4)]);

        Assert.Empty(Simulator.Advance(city, content, 3).Consumed);
        Assert.Equal(BuildingPhase.Idle, workshop.Phase);
        Assert.Equal(2, Simulator.Advance(city, content, 1).Consumed[new ItemId("wood")]);
        Assert.Equal(94, workshop.PhaseEndsAt);
        Assert.Equal(1, city.Supplies.TimberStock);
    }

    /// <summary>Research keeps its paid work while either supply is missing and still needs workers after both refills.</summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(1, true)]
    public void Advance_ResearchShortage_WaitsForBothGoodsAndStaff(int baseline, bool unstaff)
    {
        GameContent content = WithSupplies(data =>
        {
            data.Rules!.ResearchBaselineWorkers = baseline;
            ContentFixture.Building(data, "school").ShortageSpeedPermille = 0;
            ContentFixture.Level(data, "school", 1).MaxWorkers = baseline;
            ContentFixture.Research(data, "carpentry").DurationSeconds = 6;
        });
        var research = new ResearchId("carpentry");
        Building school = Idle(4, "school", 3, 0, workers: baseline);
        CityState city = City(clock: 0, purse: 100,
            buildings: [Idle(1, "depot", 0, 0), Idle(2, "hut", 1, 0, level: 3), Idle(3, "lumber_camp", 2, 0), school],
            trips: [Trip(1, 3, 1, "wood", 1, 0, 4), Trip(2, 3, 1, "boards", 1, 0, 7)],
            supplies: new SupplyState(timberCoverage: 12, breadCoverage: 2));
        RulesAssert.Ok(CityRules.StartResearch(city, content, research));

        Assert.Empty(Simulator.Advance(city, content, 4).CompletedResearch);
        Assert.Null(city.ActiveResearch!.EndsAt);
        Assert.Equal(166, ProgressDisplay.ResearchProgressPermille(city, city.Clock));
        if (unstaff)
        {
            RulesAssert.Ok(CityRules.AssignWorkers(city, content, school.Id, 0));
        }

        Assert.Empty(Simulator.Advance(city, content, 3).UpkeepConsumed);
        Assert.Equal(166, ProgressDisplay.ResearchProgressPermille(city, city.Clock));
        Assert.Equal(1, city.Supplies.TimberStock);
        Assert.Equal(1, city.Supplies.BreadStock);
        if (unstaff)
        {
            Assert.Null(city.ActiveResearch!.EndsAt);
            Simulator.Advance(city, content, 2);
            RulesAssert.Ok(CityRules.AssignWorkers(city, content, school.Id, 1));
        }

        Assert.Equal(city.Clock + 5, city.ActiveResearch!.EndsAt);
        Assert.Empty(Simulator.Advance(city, content, 4).CompletedResearch);
        Assert.Equal(research, Assert.Single(Simulator.Advance(city, content, 1).CompletedResearch));
    }

    /// <summary>A survey keeps its frontier, progress and manual pause while delivery reopens work.</summary>
    [Theory]
    [InlineData(false, 9)]
    [InlineData(true, 11)]
    public void Advance_SurveyShortage_KeepsWorkQueueAndManualPause(bool pause, long finish)
    {
        GameContent content = WithSupplies(data =>
        {
            data.Map = MapContentFixture.Valid().Map;
            data.Map!.Survey = new SurveyData { MinimumWorkers = 1, TileWork = 5, QueueLimits = [2], SurveyableRows = 5 };
            data.Buildings!.Add(new BuildingData
            {
                Id = "survey",
                Name = "Survey",
                Kind = "surveyStation",
                Era = 1,
                MaxPerCity = 1,
                AvailableAtStart = true,
                BuildSeconds = 5,
                ShortageSpeedPermille = 0,
                Cost = new() { ["gold"] = 5 },
                Levels = [new BuildingLevelData { Level = 1, MaxWorkers = 1 }],
            });
        });
        var first = new SurveyTile(4, 0);
        var second = new SurveyTile(4, 1);
        Building office = Idle(3, "survey", 2, 1, workers: 1);
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 1, 0), office],
            trips: [Trip(1, 2, 1, "wood", 1, 0, 5)], supplies: new SupplyState(timberCoverage: 5));
        RulesAssert.Ok(SurveyRules.SetQueue(city, content, office.Id, [first, second]));

        Simulator.Advance(city, content, 4);
        Assert.Equal(1, city.Survey.WorkDone);
        Assert.Equal(new[] { first, second }, city.Survey.Queue);
        if (pause)
        {
            RulesAssert.Ok(CityRules.SetPaused(city, content, office.Id, true));
        }

        Assert.Empty(Simulator.Advance(city, content, 1).UpkeepConsumed);
        Assert.Equal(1, city.Survey.WorkDone);
        if (pause)
        {
            Assert.True(office.Paused);
            Assert.Empty(Simulator.Advance(city, content, 2).UpkeepConsumed);
            Assert.Equal(1, city.Survey.WorkDone);
            RulesAssert.Ok(CityRules.SetPaused(city, content, office.Id, false));
        }

        Simulator.Advance(city, content, finish - 1 - city.Clock);
        Assert.Empty(city.Survey.Discovered);
        Simulator.Advance(city, content, 1);
        Assert.Equal(first, Assert.Single(city.Survey.Discovered));
        Assert.Equal(second, Assert.Single(city.Survey.Queue));
        Assert.Equal(0, city.Survey.WorkDone);
    }

    /// <summary>Depletion keeps an in-flight leg intact and makes the next leg slower with a single rounding at arrival.</summary>
    [Fact]
    public void Advance_CourierLeavesAfterDepletion_UsesNewSpeedOnNextLeg()
    {
        GameContent content = WithSupplies(data =>
        {
            data.Rules!.GroundTileMillis = 4_250;
            ContentFixture.Building(data, "post").ShortageSpeedPermille = 500;
        });
        Building source = Idle(2, "lumber_camp", 1, 0, workers: 1, store: [("wood", 1)]);
        Courier courier = AtStation(3, 1);
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), source, Idle(3, "post", 2, 0, workers: 1)],
            couriers: [courier], supplies: new SupplyState(timberCoverage: 5),
            routes: [RouteOf(3, 1, (2, [(true, "wood", "all")]), (1, [(false, "wood", "all")]))]);

        Simulator.Advance(city, content, 2);
        Assert.Equal(5, courier.ArrivesAt);
        Simulator.Advance(city, content, 3);

        Assert.Equal(1, courier.Carried);
        Assert.Equal(14, courier.ArrivesAt);
        Assert.Empty(Simulator.Advance(city, content, 8).Moved);
        Assert.Equal(1, Simulator.Advance(city, content, 1).Moved[new ItemId("wood")]);
        Assert.Equal(19, courier.ArrivesAt);
    }

    /// <summary>All arrivals at the same second apply before any courier picks the speed of its next leg.</summary>
    [Fact]
    public void Advance_SameSecondCouriers_UseRefillFromLaterSlotAndRetainSurplus()
    {
        GameContent content = WithSupplies(data =>
        {
            ContentFixture.Building(data, "post").ShortageSpeedPermille = 500;
            data.Upkeep!.HallCapacities = [4, 10];
        });
        Courier taking = Walking(4, 1, 1, 0, 4);
        Courier supplying = Walking(4, 2, 2, 0, 4, load: ("wood", 2, 5));
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 1, 0, store: [("wood", 1)]),
                Idle(3, "hut", 0, 1), Idle(4, "post", 2, 0, workers: 2)],
            couriers: [taking, supplying],
            routes: [RouteOf(4, 1, (2, [(true, "wood", "all")]), (1, [(false, "wood", "all")])),
                RouteOf(4, 2, (2, [(true, "wood", "all")]), (1, [(false, "wood", "all")]))]);

        Assert.Equal(4, Simulator.Advance(city, content, 4).Moved[new ItemId("wood")]);
        Assert.Equal(8, taking.ArrivesAt);
        Assert.Equal(8, supplying.ArrivesAt);
        Assert.Equal(1, taking.Carried);
        Assert.Equal(1, supplying.Carried);
    }

    /// <summary>A station configured for zero shortage speed holds its courier and cargo until delivery restores coverage.</summary>
    [Fact]
    public void Advance_CourierWithZeroSpeed_KeepsLoadUntilRefill()
    {
        GameContent content = WithSupplies(data => ContentFixture.Building(data, "post").ShortageSpeedPermille = 0);
        Courier courier = Walking(3, 1, 1, 0, 4);
        CityState city = City(clock: 0, buildings: [Idle(1, "depot", 0, 0),
                Idle(2, "lumber_camp", 1, 0, store: [("wood", 1)]), Idle(3, "post", 2, 0, workers: 1)],
            couriers: [courier], trips: [Trip(1, 2, 1, "wood", 1, 0, 8)],
            routes: [RouteOf(3, 1, (2, [(true, "wood", "all")]), (1, [(false, "wood", "all")]))]);

        Assert.Empty(Simulator.Advance(city, content, 7).Moved);
        Assert.Null(courier.ArrivesAt);
        Assert.Equal(1, courier.Carried);
        Assert.Equal(1, Simulator.Advance(city, content, 1).Moved[new ItemId("wood")]);
        Assert.Equal(12, courier.ArrivesAt);
        Assert.Equal(1, courier.Carried);
    }

    /// <summary>After 48 hours without supplies, residents can deliver both goods and resume paid research without a courier station.</summary>
    [Fact]
    public void Advance_TwoDayShortage_ResidentTripsRestoreResearchAtRegularWalkSpeed()
    {
        GameContent content = WithSupplies(data =>
        {
            data.Rules!.ResearchBaselineWorkers = 1;
            ContentFixture.Building(data, "school").ShortageSpeedPermille = 0;
            ContentFixture.Level(data, "school", 1).MaxWorkers = 1;
            ContentFixture.Research(data, "carpentry").DurationSeconds = 6;
        });
        var wood = new ItemId("wood");
        var boards = new ItemId("boards");
        var research = new ResearchId("carpentry");
        Building hall = Idle(1, "depot", 0, 0, store: [("wood", 3)]);
        Building camp = Idle(3, "lumber_camp", 1, 0, store: [("wood", 2)]);
        Building workshop = Idle(4, "workshop", 0, 1, store: [("boards", 2)]);
        CityState city = City(clock: 0, purse: 100,
            buildings: [hall, Idle(2, "hut", 3, 0, level: 3), camp, workshop, Idle(5, "school", 2, 0, workers: 1)],
            supplies: new SupplyState(timberCoverage: 12, breadCoverage: 2));
        RulesAssert.Ok(CityRules.StartResearch(city, content, research));

        SettlementReport absent = Simulator.Advance(city, content, 172_800, absentFrom: 0);
        Assert.Empty(absent.CompletedResearch);
        Assert.Empty(absent.UpkeepConsumed);
        Assert.Equal(5, city.ActiveResearch?.Work?.Remaining);
        Assert.Equal(12, CityQueries.WorkersProvided(city, content));
        Assert.Equal(50, city.Purse);
        Assert.Equal(3, hall.GetStock(wood));
        Assert.Equal(2, camp.GetStock(wood));
        Assert.Equal(2, workshop.GetStock(boards));
        Assert.Empty(city.Couriers);
        Assert.True(Amount.TryParse("all", out Amount? all));
        RulesAssert.Ok(TripRules.StartTrip(city, content, camp.Id, hall.Id, wood, all!));
        Assert.Equal(city.Clock + 4, Assert.Single(city.Trips).ArrivesAt);
        Assert.Equal(2, Simulator.Advance(city, content, 4).Moved[wood]);
        Assert.Null(city.ActiveResearch!.EndsAt);

        RulesAssert.Ok(TripRules.StartTrip(city, content, workshop.Id, hall.Id, boards, all!));
        Assert.Equal(city.Clock + 4, Assert.Single(city.Trips).ArrivesAt);
        Assert.Equal(2, Simulator.Advance(city, content, 4).Moved[boards]);
        Assert.Equal(city.Clock + 5, city.ActiveResearch!.EndsAt);
        Assert.Equal(research, Assert.Single(Simulator.Advance(city, content, 5).CompletedResearch));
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
