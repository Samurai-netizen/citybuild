using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using CityBuilder.Simulation.Tests.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Checks atomic worker transfers and conservation of workers, stock and earned work.</summary>
public sealed class WorkforceTransferTests
{
    /// <summary>An invalid last assignment and a duplicate target both leave the first building's cycle intact.</summary>
    [Theory]
    [InlineData(3, 5, MutationErrorCode.WorkerLimit)]
    [InlineData(2, 1, MutationErrorCode.InvalidArgument)]
    public void TransferWorkers_InvalidLastEntry_DoesNotApplyTheFirst(int buildingId, int workers, MutationErrorCode error)
    {
        CityState city = WorkingTown();

        RulesAssert.Rejected(error, city,
            current => CityRules.TransferWorkers(current, TestContent, [(2, 0), (buildingId, workers)]));
    }

    /// <summary>The destination can be listed first even with nobody free and the original cycle keeps its earned work.</summary>
    [Fact]
    public void TransferWorkers_FullEmployment_UsesFinalCountsRegardlessOfOrder()
    {
        CityState destinationFirst = WorkingTown();
        CityState sourceFirst = WorkingTown();

        RulesAssert.Ok(CityRules.TransferWorkers(destinationFirst, TestContent, [(3, 3), (2, 0)]));
        RulesAssert.Ok(CityRules.TransferWorkers(sourceFirst, TestContent, [(2, 0), (3, 3)]));

        Assert.Equal(0, CityQueries.FreeWorkers(destinationFirst, TestContent));
        Assert.Equal(120, destinationFirst.Buildings[1].LaborRemaining);
        Assert.Null(destinationFirst.Buildings[1].PhaseEndsAt);
        Assert.Equal(3, destinationFirst.Buildings[2].AssignedWorkers);
        Assert.Equal(CityDump.Describe(sourceFirst), CityDump.Describe(destinationFirst));
    }

    /// <summary>The same resident cannot fill two jobs, and a manual trip's worker is unavailable for transfer.</summary>
    [Fact]
    public void TransferWorkers_TooManyJobsWhileWorkerOnTrip_RejectsWholeTransfer()
    {
        CityState city = City(buildings:
            [Idle(1, "hut", 0, 0), Idle(2, "lumber_camp", 1, 0, workers: 2), Idle(3, "lumber_camp", 2, 0, level: 2), Idle(4, "depot", 3, 0)],
            trips: [Trip(1, 2, 4, "wood", 1, 999, 1010)]);

        RulesAssert.Rejected(MutationErrorCode.InsufficientWorkers, city,
            current => CityRules.TransferWorkers(current, TestContent, [(2, 1), (3, 2)]));
        RulesAssert.Ok(CityRules.TransferWorkers(city, TestContent, [(2, 1), (3, 1)]));
        Assert.Equal(0, CityQueries.FreeWorkers(city, TestContent));
        Assert.Single(city.Trips);
    }

    /// <summary>Courier returns share the source's remaining space across stations, including when a return exactly fills it.</summary>
    [Theory]
    [InlineData(96)]
    [InlineData(95)]
    public void TransferWorkers_LoadedCouriers_ShareReturnCapacity(int wood)
    {
        CityState city = City(buildings:
            [Idle(1, "hut", 0, 0), Idle(2, "post", 1, 0, workers: 1), Idle(3, "post", 2, 0, workers: 1),
             Idle(4, "lumber_camp", 3, 0, workers: 1, store: [("wood", wood)])],
            couriers: [Walking(2, 1, 1, 990, 1010, load: ("wood", 4, 3)), AtStation(3, 1, load: ("wood", 4, 2))],
            routes: [RouteOf(2, 1, (4, [(true, "wood", "all")]), (1, [(false, "wood", "all")]))]);
        (int, int)[] transfer = [(2, 0), (3, 0), (4, 2)];
        if (wood == 96)
        {
            RulesAssert.Rejected(MutationErrorCode.CourierBusy, city,
                current => CityRules.TransferWorkers(current, TestContent, transfer));
            return;
        }

        RulesAssert.Ok(CityRules.TransferWorkers(city, TestContent, transfer));
        Assert.Equal(100, CityQueries.Total(city, TestContent, new ItemId("wood")));
        Assert.Empty(city.Couriers);
        Assert.True(city.TryGetRoute(2, 1, out _));
        Assert.Equal(1, CityQueries.FreeWorkers(city, TestContent));
    }

    /// <summary>An opted-in office requires zero workers or a full minimum crew, and both surveys and research keep their earned work.</summary>
    [Fact]
    public void TransferWorkers_SurveyAndScriptorium_PreserveWorkWhenCrewMoves()
    {
        GameContent content = WithFounding();
        CityState city = City(purse: 1000, buildings:
            [Idle(1, "warehouse", 12, 12), Idle(2, "survey_station", 13, 12, workers: 3), Idle(3, "scriptorium", 14, 12, workers: 2)]);
        RulesAssert.Ok(SurveyRules.SetQueue(city, content, 2, [new SurveyTile(10, 9)]));
        RulesAssert.Ok(CityRules.StartResearch(city, content, new ResearchId("sharp_axes")));
        Simulator.Advance(city, content, 10);

        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city,
            current => CityRules.TransferWorkers(current, content, [(3, 3), (2, 2)]));
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city,
            current => CityRules.AssignWorkers(current, content, 2, 2));
        RulesAssert.Ok(CityRules.TransferWorkers(city, content, [(3, 5), (2, 0)]));
        Assert.Equal(0, CityQueries.FreeWorkers(city, content));
        Assert.Equal(city.Clock + 536, city.ActiveResearch?.EndsAt);

        Simulator.Advance(city, content, 5);
        Assert.Equal(30, city.Survey.WorkDone);
        RulesAssert.Ok(CityRules.TransferWorkers(city, content, [(2, 3), (3, 2)]));
        Simulator.Advance(city, content, 5);
        Assert.Equal(45, city.Survey.WorkDone);
    }

    /// <summary>The same finished job is staffed under legacy rules and remains empty under founding rules.</summary>
    [Theory]
    [InlineData("woodcutter", 2)]
    [InlineData("courier_station", 2)]
    [InlineData("survey_station", 4)]
    [InlineData("scriptorium", 6)]
    public void Advance_CompletedBuilding_OnlyLegacyCatalogsAutoStaff(string type, int capacity)
    {
        GameContent legacyContent = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));
        CityState legacy = CompletionTown(type);
        Simulator.Advance(legacy, legacyContent, 10);
        Assert.True(legacy.Buildings[2].IsBuilt);
        Assert.Equal(capacity, legacy.Buildings[2].AssignedWorkers);

        GameContent foundingContent = WithFounding();
        CityState founded = CompletionTown(type);
        Simulator.Advance(founded, foundingContent, 10);
        Assert.True(founded.Buildings[2].IsBuilt);
        Assert.Equal(0, founded.Buildings[2].AssignedWorkers);
        Assert.Equal(11, CityQueries.FreeWorkers(founded, foundingContent));
        Assert.Empty(founded.Couriers);

        RulesAssert.Ok(CityRules.AssignWorkers(founded, foundingContent, 3, capacity));
        Assert.Equal(capacity, founded.Buildings[2].AssignedWorkers);
        Assert.Equal(type == "courier_station" ? capacity : 0, founded.Couriers.Count);
    }

    /// <summary>A hall, a six-resident cottage and a building ten seconds from completion.</summary>
    private static CityState CompletionTown(string type) => City(buildings:
        [Idle(1, "warehouse", 12, 12), Idle(2, "house", 13, 12, level: 2), Constructing(3, type, 14, 12, 990, 1010)],
        completedResearch: ["land_survey"]);

    /// <summary>A synthetic town with all three residents on a running lumber cycle and an unstaffed second camp.</summary>
    private static CityState WorkingTown() => City(clock: 1020, buildings:
        [Idle(1, "hut", 0, 0), Producing(2, "lumber_camp", 1, 0, 2, 3, 1000, 180, 180, 1000, 1060),
         Idle(3, "lumber_camp", 2, 0, level: 2)]);

    /// <summary>Uses the live survey and research settings with a free warehouse as the opt-in founding hall.</summary>
    private static GameContent WithFounding()
    {
        GameContentData data = ContentFile.ReadServer("era1-content.json");
        BuildingData hall = ContentFixture.Building(data, "warehouse");
        hall.MaxPerCity = 1;
        hall.Demolishable = false;
        hall.Cost = new();
        data.Founding = new FoundingData { Founders = 5, Hall = "warehouse", Cottage = "house", CottageLimits = [3, 4, 5] };
        return ContentAssert.Valid(data);
    }
}
