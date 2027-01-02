using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Exercises the Charter milestone and the voluntary transformation of the fixture's founding depot.</summary>
public sealed class TownHallTransformationTests
{
    /// <summary>The founding fixture uses the existing charter-granting node and a unique permanent depot.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFixture.ValidWith(data =>
    {
        BuildingData hall = ContentFixture.Building(data, "depot");
        hall.MaxPerCity = 1;
        hall.Demolishable = false;
        hall.Cost = new();
        data.Founding = new FoundingData { Founders = 5, Hall = "depot", Cottage = "hut", CottageLimits = [3, 4] };
    }));

    /// <summary>Even when settlement runs past the event, it records the exact second and leaves the camp form in place.</summary>
    [Fact]
    public void Advance_PastCharterCompletion_RecordsTheEventSecondAndKeepsTheCamp()
    {
        CityState city = CityWithCharterInProgress();
        Simulator.Advance(city, _content, 29);
        Assert.Null(city.CharteredAt);

        Simulator.Advance(city, _content, 100, absentFrom: 1029);

        Assert.Equal(1030, city.CharteredAt);
        Assert.True(CityQueries.IsChartered(city, _content));
        Assert.False(city.TownHallTransformed);
        Assert.Equal(1, city.Era);
    }

    /// <summary>The camp becomes the permanent hall in place, preserving its stock, route and identity and paying no reward.</summary>
    [Fact]
    public void TransformTownHall_AfterCharter_PreservesTheHallAndRejectsReplay()
    {
        CityState city = CityWithCharterInProgress();
        Building hall = city.Buildings[0];
        Route route = Assert.Single(city.Routes);
        RulesAssert.Rejected(MutationErrorCode.TownHallTransformationUnavailable, city, c => CityRules.TransformTownHall(c, _content));

        Simulator.Advance(city, _content, 30);
        RulesAssert.Moved(CityRules.TransformTownHall(city, _content), spent: "", refunded: "");
        RulesAssert.Rejected(MutationErrorCode.TownHallAlreadyTransformed, city, c => CityRules.TransformTownHall(c, _content));

        Assert.True(city.TownHallTransformed);
        Assert.Same(hall, city.Buildings[0]);
        Assert.Equal((1, 0, 0, 1), (hall.Id, hall.X, hall.Y, hall.Level));
        Assert.Equal(7, hall.Store[new ItemId("wood")]);
        Assert.Same(route, Assert.Single(city.Routes));
        Assert.Equal(100, city.Purse);
        Assert.Empty(city.OwnedDecorations);

        RulesAssert.Ok(CityRules.UpgradeBuilding(city, _content, hall.Id));
        Simulator.Advance(city, _content, 9);
        Assert.Equal(2, hall.Level);
        Assert.True(city.TownHallTransformed);
    }

    /// <summary>A chartered city must finish a Hall upgrade before it can choose the permanent form.</summary>
    [Fact]
    public void TransformTownHall_DuringAnUpgrade_WaitsForTheCurrentProject()
    {
        CityState city = CityWithCharterInProgress();
        Building hall = city.Buildings[0];
        Simulator.Advance(city, _content, 30);
        RulesAssert.Ok(CityRules.UpgradeBuilding(city, _content, hall.Id));

        RulesAssert.Rejected(MutationErrorCode.BuildingBusy, city, c => CityRules.TransformTownHall(c, _content));
        Assert.False(city.TownHallTransformed);
        Simulator.Advance(city, _content, 9);
        RulesAssert.Ok(CityRules.TransformTownHall(city, _content));
        Assert.Equal(2, hall.Level);
    }

    /// <summary>Legacy content still derives the Charter from research and has no voluntary Hall transformation.</summary>
    [Fact]
    public void TransformTownHall_LegacyContent_RemainsUnavailable()
    {
        CityState city = CityWithCharterInProgress();
        Simulator.Advance(city, TestContent, 30);
        Assert.True(CityQueries.IsChartered(city, TestContent));
        Assert.Null(city.CharteredAt);
        RulesAssert.Rejected(MutationErrorCode.TownHallTransformationUnavailable, city, c => CityRules.TransformTownHall(c, TestContent));
    }

    /// <summary>A settled camp with a stock-bearing depot on a courier's route and the Charter 30 seconds from completion.</summary>
    private static CityState CityWithCharterInProgress() => City(
        purse: 100,
        buildings: [Idle(1, "depot", 0, 0, store: [("wood", 7)]), Idle(2, "post", 1, 0), Idle(3, "school", 2, 0)],
        completedResearch: ["guild"],
        activeResearch: new ActiveResearch(new ResearchId("charter"), 1000, 1030),
        routes: [RouteOf(2, 1, (1, [(true, "wood", "all")]), (3, [(false, "wood", "all")]))]);
}
