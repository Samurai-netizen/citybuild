using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using CityBuilder.Simulation.Tests.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// Decorations on the map (M1-06; <c>22</c> → Ownership, <c>29</c> → Decorations): <see cref="DecorationRules.PlaceDecoration"/> puts an
/// owned decoration on a free tile, <see cref="DecorationRules.PutAwayDecoration"/> takes it back into the owned ones. A decoration takes the
/// tile, produces nothing, needs no workers and is never a building. The fixture's Chronicle content names the decorations <c>lamp</c> and
/// <c>flag</c>.
/// </summary>
public sealed class DecorationTests
{
    /// <summary>The lamp decoration of the fixture's Chronicle.</summary>
    private static readonly DecorationId _lamp = new("lamp");

    /// <summary>Placing takes one owned decoration onto the tile; nothing is paid.</summary>
    [Fact]
    public void Place_OwnedDecoration_TakesTheTile()
    {
        CityState city = City(decorations: [("lamp", 2)]);

        RulesAssert.Moved(DecorationRules.PlaceDecoration(city, ChronicleContent, _lamp, 2, 3), spent: "", refunded: "");

        Assert.Equal(1, city.OwnedDecorations[_lamp]);
        Assert.Equal([(_lamp, 2, 3)], city.PlacedDecorations.Select(placed => (placed.Id, placed.X, placed.Y)));
        Assert.Equal(TileContent.Decoration, CityQueries.TileAt(city, 2, 3));
    }

    /// <summary>The last owned one leaves the owned list.</summary>
    [Fact]
    public void Place_LastOwned_LeavesNoneOwned()
    {
        CityState city = City(decorations: [("lamp", 1)]);

        RulesAssert.Ok(DecorationRules.PlaceDecoration(city, ChronicleContent, _lamp, 2, 3));

        Assert.False(city.OwnedDecorations.ContainsKey(_lamp));
    }

    /// <summary>The refusals: unknown, not owned, outside the grid, a tile with a building, a road or a decoration.</summary>
    [Fact]
    public void Place_Refusals()
    {
        RulesAssert.Rejected(MutationErrorCode.UnknownDecoration, City(decorations: [("lamp", 1)]), city => Place(city, "statue", 2, 3));
        RulesAssert.Rejected(MutationErrorCode.DecorationNotOwned, City(decorations: [("lamp", 1)]), city => Place(city, "flag", 2, 3));
        RulesAssert.Rejected(MutationErrorCode.OutOfBounds, City(decorations: [("lamp", 1)]), city => Place(city, "lamp", 6, 3));
        RulesAssert.Rejected(
            MutationErrorCode.TileOccupied, City(buildings: [Idle(1, "depot", 2, 3)], decorations: [("lamp", 1)]), city => Place(city, "lamp", 2, 3));
        RulesAssert.Rejected(
            MutationErrorCode.TileOccupied, City(roads: [new RoadTile(2, 3, 1)], decorations: [("lamp", 1)]), city => Place(city, "lamp", 2, 3));
        RulesAssert.Rejected(
            MutationErrorCode.TileOccupied, City(decorations: [("lamp", 1)], placed: [("lamp", 2, 3)]), city => Place(city, "lamp", 2, 3));
    }

    /// <summary>A decoration stands on grass only, like a building: not on water.</summary>
    [Fact]
    public void Place_OnWater_IsTerrainBlocked()
    {
        GameContent era1 = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

        RulesAssert.Rejected(
            MutationErrorCode.TerrainBlocked,
            City(decorations: [("well", 1)]),
            city => DecorationRules.PlaceDecoration(city, era1, new DecorationId("well"), 12, 5));
    }

    /// <summary>A building or a road can't go onto a decoration's tile.</summary>
    [Fact]
    public void PlaceBuildingOrRoad_OnADecoration_IsTileOccupied()
    {
        RulesAssert.Rejected(
            MutationErrorCode.TileOccupied,
            City(purse: 100, placed: [("lamp", 2, 3)]),
            city => CityRules.PlaceBuilding(city, ChronicleContent, new BuildingTypeId("depot"), 2, 3));
        RulesAssert.Rejected(
            MutationErrorCode.TileOccupied,
            City(purse: 100, placed: [("lamp", 2, 3)]),
            city => RoadRules.PlaceRoads(city, ChronicleContent, [(2, 3)]));
    }

    /// <summary>A placed decoration gives nothing over time and takes no workers: the totals and the free workers stay.</summary>
    [Fact]
    public void Placed_GivesNothingAndNeedsNoWorkers()
    {
        CityState city = City(purse: 5, buildings: [Idle(1, "hut", 0, 4)], placed: [("lamp", 2, 3), ("flag", 3, 3)]);

        Simulator.Advance(city, ChronicleContent, 3600);

        Assert.Equal((5L, 3L), (city.Purse, CityQueries.FreeWorkers(city, ChronicleContent)));
        Assert.Single(city.Buildings);
    }

    /// <summary>Putting away takes the decoration off the map and back into the owned ones, for free.</summary>
    [Fact]
    public void PutAway_ReturnsItToTheOwned()
    {
        CityState city = City(decorations: [("lamp", 1)], placed: [("lamp", 2, 3)]);

        RulesAssert.Moved(DecorationRules.PutAwayDecoration(city, ChronicleContent, 2, 3), spent: "", refunded: "");

        Assert.Equal((2L, 0), (city.OwnedDecorations[_lamp], city.PlacedDecorations.Count));
        Assert.Equal(TileContent.Ground, CityQueries.TileAt(city, 2, 3));
    }

    /// <summary>Putting away a tile without a decoration is refused.</summary>
    [Fact]
    public void PutAway_NoDecorationThere_IsRefused() =>
        RulesAssert.Rejected(
            MutationErrorCode.DecorationNotFound,
            City(buildings: [Idle(1, "depot", 2, 3)], placed: [("lamp", 1, 1)]),
            city => DecorationRules.PutAwayDecoration(city, ChronicleContent, 2, 3));

    /// <summary>Places decoration <paramref name="id"/> with the Chronicle fixture.</summary>
    private static MutationResult Place(CityState city, string id, int x, int y) =>
        DecorationRules.PlaceDecoration(city, ChronicleContent, new DecorationId(id), x, y);
}
