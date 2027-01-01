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

    /// <summary>Opts the fixture into founding with a free depot, two hall levels and the ordinary hut.</summary>
    private static GameContent WithFounding() => ContentAssert.Valid(ContentFixture.ValidWithChronicle(data =>
    {
        BuildingData hall = ContentFixture.Building(data, "depot");
        hall.MaxPerCity = 1;
        hall.Demolishable = false;
        hall.Cost = new();
        data.Founding = new FoundingData { Founders = 5, Hall = "depot", Cottage = "hut", CottageLimits = [3, 4] };
    }));
}
