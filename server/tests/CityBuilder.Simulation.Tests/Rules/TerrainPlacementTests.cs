using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// Placing a building on the Era I map (<c>04</c> section 8, <c>29</c> → Map, M1-03): a Woodcutter's Hut needs forest beside it, a Quarry
/// rock, a Farm fertile soil; nothing stands on water, forest or rock; nothing stands on land still under mist, and <c>openLand</c>
/// research remains supported on legacy maps. The survey map has a starter plot from x 10–20 and y 10–19, with the river at x = 20.
/// </summary>
public sealed class TerrainPlacementTests
{
    /// <summary>The server's Era I content, with the map.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>A Woodcutter's Hut on grass with forest beside it (8, 9) is placed.</summary>
    [Fact]
    public void PlaceBuilding_WoodcutterBesideForest_IsPlaced() => RulesAssert.Ok(Place(Rich(), "woodcutter", 15, 17));

    /// <summary>A Woodcutter's Hut with no forest in the four directions is refused.</summary>
    [Fact]
    public void PlaceBuilding_WoodcutterWithoutForestBeside_IsNeedsForest() =>
        RulesAssert.Rejected(MutationErrorCode.NeedsForest, Rich(), city => Place(city, "woodcutter", 13, 13));

    /// <summary>A forest only diagonally beside the tile is not beside it: (7, 8) touches (8, 9) at a corner only.</summary>
    [Fact]
    public void PlaceBuilding_WoodcutterWithForestOnlyDiagonally_IsNeedsForest() =>
        RulesAssert.Rejected(MutationErrorCode.NeedsForest, Rich(), city => Place(city, "woodcutter", 15, 16));

    /// <summary>A forest beside the tile may lie under mist: (2, 7) has forest at (1, 7), in the closed area B.</summary>
    [Fact]
    public void PlaceBuilding_WoodcutterBesideForestUnderMist_IsPlaced() => RulesAssert.Ok(Place(Rich(), "woodcutter", 10, 15));

    /// <summary>A Quarry beside rock (9, 3) is placed.</summary>
    [Fact]
    public void PlaceBuilding_QuarryBesideRock_IsPlaced() => RulesAssert.Ok(Place(Rich("stone_cutting"), "quarry", 16, 11));

    /// <summary>A Quarry with no rock beside it is refused.</summary>
    [Fact]
    public void PlaceBuilding_QuarryWithoutRockBeside_IsNeedsRock() =>
        RulesAssert.Rejected(MutationErrorCode.NeedsRock, Rich("stone_cutting"), city => Place(city, "quarry", 13, 13));

    /// <summary>A Farm on fertile soil of the opened area C is placed.</summary>
    [Fact]
    public void PlaceBuilding_FarmOnFertileSoil_IsPlaced() => RulesAssert.Ok(Place(City(purse: 100_000, completedResearch: ["open_fields"], survey: new SurveyState([new SurveyTile(21, 11)])), "farm", 21, 11));

    /// <summary>A Farm on grass, even in area C, is refused.</summary>
    [Fact]
    public void PlaceBuilding_FarmOffFertileSoil_IsNeedsFertileSoil() =>
        RulesAssert.Rejected(MutationErrorCode.NeedsFertileSoil, Rich("open_fields"), city => Place(city, "farm", 22, 19));

    /// <summary>A house cannot take a tile reserved for a farm.</summary>
    [Fact]
    public void PlaceBuilding_HouseOnFertileSoil_IsTerrainBlocked() =>
        RulesAssert.Rejected(MutationErrorCode.TerrainBlocked, Rich("open_fields"), city => Place(city, "house", 22, 11));

    /// <summary>Nothing stands on water, forest or rock: each is refused as blocked, whatever the type needs.</summary>
    [Theory]
    [InlineData("house", 20, 13)]
    [InlineData("house", 16, 17)]
    [InlineData("house", 17, 11)]
    [InlineData("woodcutter", 16, 17)]
    [InlineData("woodcutter", 20, 17)]
    public void PlaceBuilding_OnWaterForestOrRock_IsTerrainBlocked(string type, int x, int y) =>
        RulesAssert.Rejected(MutationErrorCode.TerrainBlocked, Rich(), city => Place(city, type, x, y));

    /// <summary>Grass under mist (area B, not yet surveyed) is refused as closed land.</summary>
    [Fact]
    public void PlaceBuilding_OnLandUnderMist_IsLandClosed() =>
        RulesAssert.Rejected(MutationErrorCode.LandClosed, Rich(), city => Place(city, "house", 14, 8));

    /// <summary>Blocked terrain is reported before closed land: the terrain never changes, the land opens (OD-13 can refuse it first).</summary>
    [Fact]
    public void PlaceBuilding_OnForestUnderMist_IsTerrainBlocked() =>
        RulesAssert.Rejected(MutationErrorCode.TerrainBlocked, Rich(), city => Place(city, "house", 8, 8));

    /// <summary>A site that lacks its terrain is reported before closed land, for the same reason.</summary>
    [Fact]
    public void PlaceBuilding_FarmOnGrassUnderMist_IsNeedsFertileSoil() =>
        RulesAssert.Rejected(MutationErrorCode.NeedsFertileSoil, Rich("bridge_building", "open_fields"), city => Place(city, "farm", 14, 8));

    /// <summary>Construction becomes available on the exact second a survey crew completes the selected tile.</summary>
    [Fact]
    public void PlaceBuilding_AtTheSurveysCompletionSecond_OpensTheLand()
    {
        CityState city = City(
            purse: 100_000,
            completedResearch: ["land_survey"],
            buildings: [Idle(1, "survey_station", 15, 15, workers: 3)],
            survey: new SurveyState(queue: [new SurveyTile(14, 20)]));

        Simulator.Advance(city, _content, 199);
        RulesAssert.Rejected(MutationErrorCode.LandClosed, city, state => Place(state, "house", 14, 20));
        Simulator.Advance(city, _content, 1);

        RulesAssert.Ok(Place(city, "house", 14, 20));
        Assert.False(CityQueries.IsLandOpen(city, _content, 15, 20));
    }

    /// <summary>Land Survey and Open Fields unlock buildings while any undiscovered tiles stay closed.</summary>
    [Fact]
    public void IsLandOpen_ByResearch_LeavesUndiscoveredLandClosed()
    {
        CityState start = Rich();
        CityState researched = Rich("land_survey", "open_fields");
        Assert.True(CityQueries.IsLandOpen(start, _content, 13, 13));
        Assert.False(CityQueries.IsLandOpen(researched, _content, 14, 8));
        Assert.False(CityQueries.IsLandOpen(researched, _content, 21, 11));
        RulesAssert.Rejected(MutationErrorCode.LandClosed, researched, city => Place(city, "farm", 21, 11));
    }

    /// <summary>Content without a map: every tile is open.</summary>
    [Fact]
    public void IsLandOpen_ContentWithoutMap_IsAlwaysOpen() =>
        Assert.True(CityQueries.IsLandOpen(City(), ContentAssert.Valid(ContentFixture.Valid()), 13, 12));

    /// <summary>A city with coins for anything and the research named done (the unlocks a type needs, and their building unlocks).</summary>
    private static CityState Rich(params string[] research) => City(purse: 100_000, completedResearch: research);

    /// <summary>Places a building of the Era I content.</summary>
    private static MutationResult Place(CityState city, string type, int x, int y) =>
        CityRules.PlaceBuilding(city, _content, new BuildingTypeId(type), x, y);
}
