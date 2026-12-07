using CityBuilder.Simulation.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.State;

/// <summary>A new city is exactly the content's starting city.</summary>
public sealed class CityFactoryTests
{
    /// <summary>A new city has the content's starting era and purse, and no goods (CR-0008 D2).</summary>
    [Fact]
    public void CreateStarterCity_ValidContent_HasTheStartingEraAndPurse()
    {
        CityState city = CityFactory.CreateStarterCity(TestContent);

        Assert.Equal((1, 100L), (city.Era, city.Purse));
        Assert.Equal(0, CityQueries.Total(city, TestContent, new ItemId("wood")));
    }

    /// <summary>A new city starts at clock 0 with next id 1, no buildings, no research.</summary>
    [Fact]
    public void CreateStarterCity_ValidContent_StartsAtClockZeroWithNothingBuiltOrResearched()
    {
        CityState city = CityFactory.CreateStarterCity(TestContent);

        Assert.Equal((0L, 1), (city.Clock, city.NextBuildingId));
        Assert.Empty(city.Buildings);
        Assert.Empty(city.CompletedResearch);
        Assert.Null(city.ActiveResearch);
    }

    /// <summary>
    /// A new city keeps the order seed and clock origin it is given, its order board closed (M1-05, decisions 1 and 2); without them both
    /// are 0.
    /// </summary>
    [Fact]
    public void CreateStarterCity_SeedAndOrigin_ClosedBoardWithThem()
    {
        OrderBoard given = CityFactory.CreateStarterCity(TestContent, orderSeed: -7, clockOriginUnixSec: 1_790_000_000).Orders;
        OrderBoard none = CityFactory.CreateStarterCity(TestContent).Orders;

        Assert.Equal((-7L, 1_790_000_000L, false), (given.Seed, given.ClockOriginUnixSec, given.IsOpen));
        Assert.Equal((0L, 0L, false), (none.Seed, none.ClockOriginUnixSec, none.IsOpen));
    }

    /// <summary>Null content is a programmer error and throws.</summary>
    [Fact]
    public void CreateStarterCity_NullContent_Throws()
    {
        // The null is deliberate: missing content is a programmer error.
        Assert.Throws<ArgumentNullException>(() => CityFactory.CreateStarterCity(null!));
    }
}
