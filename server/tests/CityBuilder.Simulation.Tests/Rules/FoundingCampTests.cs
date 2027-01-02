using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Exercises the opt-in founding camp through the same engine commands used by the game.</summary>
public sealed class FoundingCampTests
{
    /// <summary>The fixture depot is the founding hall.</summary>
    private static readonly BuildingTypeId _hall = new("depot");

    /// <summary>The fixture hut is an ordinary building available in the starting era.</summary>
    private static readonly BuildingTypeId _cottage = new("hut");

    /// <summary>An ordinary building stays locked until the camp finishes, and the camp is unique and permanent.</summary>
    [Fact]
    public void PlaceBuilding_OnlyTheCampCanOpenTheTown()
    {
        GameContent content = WithFounding();
        CityState city = CityFactory.CreateStarterCity(content);

        RulesAssert.Rejected(MutationErrorCode.BuildingLocked, city, c => CityRules.PlaceBuilding(c, content, _cottage, 1, 0));
        RulesAssert.Moved(CityRules.PlaceBuilding(city, content, _hall, 0, 0), spent: "", refunded: "");
        int hallId = Assert.Single(city.Buildings).Id;
        RulesAssert.Rejected(MutationErrorCode.BuildingLimit, city, c => CityRules.PlaceBuilding(c, content, _hall, 1, 0));
        RulesAssert.Rejected(MutationErrorCode.BuildingLocked, city, c => CityRules.PlaceBuilding(c, content, _cottage, 1, 0));
        RulesAssert.Rejected(MutationErrorCode.NotDemolishable, city, c => CityRules.DemolishBuilding(c, content, hallId, true));

        Simulator.Advance(city, content, 6);

        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _cottage, 1, 0));
        RulesAssert.Rejected(MutationErrorCode.BuildingLimit, city, c => CityRules.PlaceBuilding(c, content, _hall, 2, 0));
        RulesAssert.Rejected(MutationErrorCode.NotDemolishable, city, c => CityRules.DemolishBuilding(c, content, hallId, true));
        RulesAssert.Ok(CityRules.MoveBuilding(city, content, hallId, 2, 0));
        Assert.Equal(hallId, city.Buildings[0].Id);
    }

    /// <summary>The camp completes without spending stock or coins even in a city that starts with no supplies.</summary>
    [Fact]
    public void PlaceBuilding_EmptyPurseAndStores_FoundsTheCamp()
    {
        GameContent content = WithFounding();
        CityState city = City(clock: 0, purse: 0);
        Assert.Empty(city.Buildings);

        RulesAssert.Moved(CityRules.PlaceBuilding(city, content, _hall, 0, 0), spent: "", refunded: "");
        Building hall = Assert.Single(city.Buildings);
        Assert.Equal(BuildingPhase.Constructing, hall.Phase);
        Assert.Empty(hall.Needs);

        Simulator.Advance(city, content, 6);

        Assert.Equal(BuildingPhase.Idle, hall.Phase);
        Assert.Equal(0, city.Purse);
    }

    /// <summary>A valid road is refused both on the empty map and on the last second of founding work.</summary>
    [Fact]
    public void PlaceRoads_BeforeTheCampCompletes_IsLocked()
    {
        GameContent content = WithFounding();
        CityState city = CityFactory.CreateStarterCity(content);

        RulesAssert.Rejected(MutationErrorCode.BuildingLocked, city, c => RoadRules.PlaceRoads(c, content, [(1, 0)]));
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _hall, 0, 0));
        Simulator.Advance(city, content, 5);
        RulesAssert.Rejected(MutationErrorCode.BuildingLocked, city, c => RoadRules.PlaceRoads(c, content, [(1, 0)]));

        Simulator.Advance(city, content, 1);
        RulesAssert.Ok(RoadRules.PlaceRoads(city, content, [(1, 0)]));
    }

    /// <summary>Owning a decoration does not let the city place it before the camp is built.</summary>
    [Fact]
    public void PlaceDecoration_BeforeTheCampCompletes_IsLocked()
    {
        GameContent content = WithFounding();
        CityState city = City(clock: 0, decorations: [("lamp", 1)]);
        var lamp = new DecorationId("lamp");

        RulesAssert.Rejected(MutationErrorCode.BuildingLocked, city, c => DecorationRules.PlaceDecoration(c, content, lamp, 1, 0));
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _hall, 0, 0));
        RulesAssert.Rejected(MutationErrorCode.BuildingLocked, city, c => DecorationRules.PlaceDecoration(c, content, lamp, 1, 0));

        Simulator.Advance(city, content, 6);
        RulesAssert.Ok(DecorationRules.PlaceDecoration(city, content, lamp, 1, 0));
    }

    /// <summary>Starting and restarting use the same fixed resident baseline, and building a hall does not grant residents twice.</summary>
    [Theory]
    [InlineData(true, 5)]
    [InlineData(false, 0)]
    public void WorkersProvided_FoundersArePresentBeforeTheFirstBuilding(bool usesFounding, int expected)
    {
        GameContent content = usesFounding ? WithFounding() : TestContent;
        CityState city = CityFactory.CreateStarterCity(content);

        Assert.Equal(expected, CityQueries.FreeWorkers(city, content));
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _hall, 0, 0));
        Assert.Equal(expected, CityQueries.FreeWorkers(city, content));
        Simulator.Advance(city, content, 6);
        Assert.Equal(expected, CityQueries.FreeWorkers(city, content));

        RulesAssert.Ok(CityFactory.Restart(city, content, clockOriginUnixSec: 123));
        Assert.Empty(city.Buildings);
        Assert.Equal(expected, CityQueries.FreeWorkers(city, content));
    }

    /// <summary>Every hall level permits its final cottage slot and counts queued sites against the cap.</summary>
    [Theory]
    [InlineData(1, 3)]
    [InlineData(2, 4)]
    [InlineData(3, 4)]
    [InlineData(4, 5)]
    [InlineData(5, 6)]
    public void PlaceBuilding_CountsCottageSitesAgainstTheCurrentHallLevel(int hallLevel, int limit)
    {
        GameContent content = WithFiveLevels();
        CityState city = CityFactory.CreateStarterCity(content);
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _hall, 0, 0));
        Simulator.Advance(city, content, 6);
        Building hall = Assert.Single(city.Buildings);

        for (int level = 1; level < hallLevel; level++)
        {
            RulesAssert.Ok(CityRules.UpgradeBuilding(city, content, hall.Id));
            Simulator.Advance(city, content, 9);
        }

        Assert.Equal(hallLevel, hall.Level);
        for (int slot = 0; slot < limit; slot++)
        {
            RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _cottage, 1 + slot % 5, slot / 5));
        }

        Building lastSite = city.Buildings[^1];
        Assert.Equal(BuildingPhase.Queued, lastSite.Phase);
        RulesAssert.Rejected(MutationErrorCode.BuildingLimit, city, c => CityRules.PlaceBuilding(c, content, _cottage, 5, 4));

        RulesAssert.Ok(CityRules.DemolishBuilding(city, content, lastSite.Id, confirmLoss: false));
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _cottage, 5, 4));
    }

    /// <summary>The next cottage slot becomes available only when the hall's upgrade completes.</summary>
    [Fact]
    public void PlaceBuilding_HallUpgradeUsesItsCompletedLevelUntilTheTimerEnds()
    {
        GameContent content = WithFiveLevels();
        CityState city = CityFactory.CreateStarterCity(content);
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _hall, 0, 0));
        Simulator.Advance(city, content, 6);
        RulesAssert.Ok(CityRules.UpgradeBuilding(city, content, Assert.Single(city.Buildings).Id));

        for (int x = 1; x <= 3; x++)
        {
            RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _cottage, x, 0));
        }

        Simulator.Advance(city, content, 8);
        RulesAssert.Rejected(MutationErrorCode.BuildingLimit, city, c => CityRules.PlaceBuilding(c, content, _cottage, 4, 0));

        Simulator.Advance(city, content, 1);
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _cottage, 4, 0));
    }

    /// <summary>A cottage site uses a slot immediately, and its residents arrive when it finishes.</summary>
    [Fact]
    public void WorkersProvided_UnfinishedCottageDoesNotHouseResidents()
    {
        GameContent content = WithFounding();
        CityState city = CityFactory.CreateStarterCity(content);
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _hall, 0, 0));
        Simulator.Advance(city, content, 6);
        RulesAssert.Ok(CityRules.PlaceBuilding(city, content, _cottage, 1, 0));

        Simulator.Advance(city, content, 4);
        Assert.Equal(5, CityQueries.FreeWorkers(city, content));

        Simulator.Advance(city, content, 1);
        Assert.Equal(8, CityQueries.FreeWorkers(city, content));
    }

    /// <summary>A completed cottage keeps its residents during each upgrade and admits one more on reaching level IV or V.</summary>
    [Theory]
    [InlineData(3, 12, 13)]
    [InlineData(4, 13, 14)]
    public void WorkersProvided_CottageUpgradeAdmitsResidentsOnlyAtCompletion(int level, int before, int after)
    {
        GameContent content = WithFiveLevels();
        CityState city = City(clock: 0, purse: 100, buildings: [Idle(1, "depot", 0, 0), Idle(2, "hut", 1, 0, level)],
            completedResearch: ["carpentry", "tallying", "guild"]);

        RulesAssert.Ok(CityRules.UpgradeBuilding(city, content, 2));
        Simulator.Advance(city, content, 9);
        Assert.Equal(before, CityQueries.FreeWorkers(city, content));

        Simulator.Advance(city, content, 1);
        Assert.Equal(after, CityQueries.FreeWorkers(city, content));
        Assert.Equal(level + 1, city.Buildings[1].Level);

        RulesAssert.Ok(CityRules.DemolishBuilding(city, content, 2, confirmLoss: false));
        Assert.Equal(5, CityQueries.FreeWorkers(city, content));
    }

    /// <summary>Extends that fixture to five content levels with the proposed cottage and resident counts.</summary>
    private static GameContent WithFiveLevels() => WithFounding(data =>
    {
        data.StartingCity!.Purse = 300;
        data.Rules!.BuilderQueueLength = 6;
        data.Founding!.CottageLimits = [3, 4, 4, 5, 6];
        BuildingData hall = ContentFixture.Building(data, "depot");
        for (int level = 3; level <= 5; level++)
        {
            hall.Levels!.Add(new BuildingLevelData
            {
                Level = level,
                Storage = new() { ["wood"] = 200, ["boards"] = 200 },
                UpgradeCost = new() { ["gold"] = 25 },
                UpgradeSeconds = 9,
            });
        }

        BuildingData cottage = ContentFixture.Building(data, "hut");
        cottage.BaseMaxLevel = 4;
        ContentFixture.Level(data, "hut", 2).UpgradeCost = new() { ["gold"] = 20 };
        ContentFixture.Level(data, "hut", 3).UpgradeCost = new() { ["gold"] = 40 };
        cottage.Levels!.Add(new BuildingLevelData { Level = 4, WorkersProvided = 8, UpgradeCost = new() { ["gold"] = 50 }, UpgradeSeconds = 10 });
        cottage.Levels.Add(new BuildingLevelData { Level = 5, WorkersProvided = 9, UpgradeCost = new() { ["gold"] = 60 }, UpgradeSeconds = 10 });
    });

    /// <summary>Opts the fixture into founding with a free depot, two hall levels and the ordinary hut.</summary>
    private static GameContent WithFounding(Action<GameContentData>? change = null) => ContentAssert.Valid(ContentFixture.ValidWithChronicle(data =>
    {
        BuildingData hall = ContentFixture.Building(data, "depot");
        hall.MaxPerCity = 1;
        hall.Demolishable = false;
        hall.Cost = new();
        data.Founding = new FoundingData { Founders = 5, Hall = "depot", Cottage = "hut", CottageLimits = [3, 4] };
        change?.Invoke(data);
    }));
}
