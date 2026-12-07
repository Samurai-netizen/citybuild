using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using CityBuilder.Simulation.Tests.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// Moving a building (M1-06; <c>22</c> → Ownership, <c>04</c> section 8): <see cref="CityRules.MoveBuilding"/> puts a finished building on
/// another free tile it may stand on, at once and for free, with its level, store, workers and progress; walks started afterwards find the
/// new way.
/// </summary>
public sealed class MoveBuildingTests
{
    /// <summary>The server's Era I content, with the map (for the terrain checks).</summary>
    private static readonly GameContent _era1 = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>Only the tile changes: level, workers, store, cycle and pause stay; nothing is paid.</summary>
    [Fact]
    public void Move_KeepsLevelStoreWorkersAndProgress()
    {
        CityState city = City(buildings: [Idle(1, "hut", 0, 4), Producing(2, "lumber_camp", 0, 0, 2, 2, 990, 40, 30, 995, 1010, store: [("wood", 9)])]);
        string before = CityDump.Describe(city).Replace("(0,0)", "(3,1)", StringComparison.Ordinal);

        RulesAssert.Moved(CityRules.MoveBuilding(city, TestContent, 2, 3, 1), spent: "", refunded: "");

        Assert.Equal((3, 1), (city.Buildings[1].X, city.Buildings[1].Y));
        Assert.Equal(before, CityDump.Describe(city));
        Assert.True(city.TryGetBuildingAt(3, 1, out _));
        Assert.False(city.TryGetBuildingAt(0, 0, out _));
    }

    /// <summary>The refusals: unknown; under construction, queued or upgrading; outside the grid; a tile with a building, a road or a decoration.</summary>
    [Fact]
    public void Move_Refusals()
    {
        RulesAssert.Rejected(MutationErrorCode.BuildingNotFound, Two(), city => Move(city, 9, 3, 3));
        RulesAssert.Rejected(MutationErrorCode.BuildingBusy, City(buildings: [Constructing(1, "depot", 0, 0, 990, 2000)]), city => Move(city, 1, 3, 3));
        RulesAssert.Rejected(MutationErrorCode.BuildingBusy, City(buildings: [Queued(1, "depot", 0, 0, 1)]), city => Move(city, 1, 3, 3));
        RulesAssert.Rejected(MutationErrorCode.BuildingBusy, City(buildings: [Upgrading(1, "depot", 0, 0, 1, 0, 990, 2000)]), city => Move(city, 1, 3, 3));
        RulesAssert.Rejected(MutationErrorCode.OutOfBounds, Two(), city => Move(city, 1, 6, 0));
        RulesAssert.Rejected(MutationErrorCode.OutOfBounds, Two(), city => Move(city, 1, 0, -1));
        RulesAssert.Rejected(MutationErrorCode.TileOccupied, Two(), city => Move(city, 1, 5, 0));
        RulesAssert.Rejected(MutationErrorCode.TileOccupied, Two(), city => Move(city, 1, 0, 0));
        RulesAssert.Rejected(MutationErrorCode.TileOccupied, City(buildings: [Idle(1, "depot", 0, 0)], roads: [new RoadTile(2, 2, 1)]), city => Move(city, 1, 2, 2));
        RulesAssert.Rejected(
            MutationErrorCode.TileOccupied,
            City(buildings: [Idle(1, "depot", 0, 0)], placed: [("lamp", 2, 2)]),
            city => Move(city, 1, 2, 2));
    }

    /// <summary>A building may not move onto terrain it may not stand on: water, or a tile without the forest its type needs.</summary>
    [Fact]
    public void Move_ForbiddenTerrain_IsRefused()
    {
        RulesAssert.Rejected(
            MutationErrorCode.TerrainBlocked,
            City(purse: 0, buildings: [Idle(1, "house", 5, 5)]),
            city => CityRules.MoveBuilding(city, _era1, 1, 12, 5));
        RulesAssert.Rejected(
            MutationErrorCode.NeedsForest,
            City(purse: 0, buildings: [Idle(1, "woodcutter", 7, 9)]),
            city => CityRules.MoveBuilding(city, _era1, 1, 5, 5));
        RulesAssert.Rejected(
            MutationErrorCode.LandClosed,
            City(purse: 0, buildings: [Idle(1, "house", 5, 5)]),
            city => CityRules.MoveBuilding(city, _era1, 1, 6, 0));
    }

    /// <summary>A trip started after the move walks to the new tile: moving the depot farther away makes the walk longer.</summary>
    [Fact]
    public void Move_LaterWalksFindTheNewWay()
    {
        CityState near = City(buildings: [Idle(1, "hut", 0, 4), Idle(2, "lumber_camp", 0, 0, store: [("wood", 10)]), Idle(3, "depot", 1, 0)]);
        CityState far = City(buildings: [Idle(1, "hut", 0, 4), Idle(2, "lumber_camp", 0, 0, store: [("wood", 10)]), Idle(3, "depot", 1, 0)]);
        RulesAssert.Ok(Move(far, 3, 5, 3));

        RulesAssert.Ok(TripRules.StartTrip(near, TestContent, 2, 3, new ItemId("wood"), Amount.Preset(new AmountPresetId("all"))));
        RulesAssert.Ok(TripRules.StartTrip(far, TestContent, 2, 3, new ItemId("wood"), Amount.Preset(new AmountPresetId("all"))));

        Assert.True(far.Trips[0].ArrivesAt > near.Trips[0].ArrivesAt);
    }

    /// <summary>Moves building <paramref name="id"/> of the fixture to (<paramref name="x"/>, <paramref name="y"/>).</summary>
    private static MutationResult Move(CityState city, int id, int x, int y) => CityRules.MoveBuilding(city, TestContent, id, x, y);

    /// <summary>A depot at (0,0) and a lumber camp at (5,0).</summary>
    private static CityState Two() => City(buildings: [Idle(1, "depot", 0, 0), Idle(2, "lumber_camp", 5, 0)]);
}
