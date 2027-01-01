using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>Checks that optional founding rules describe a legal first building and a consistent housing limit.</summary>
public sealed class FoundingContentTests
{
    /// <summary>A two-level hall cannot have fewer cottage places at its second level.</summary>
    [Fact]
    public void Create_CottageLimitDecreases_RejectsDefinition()
    {
        GameContentData data = WithFounding();
        data.Founding!.CottageLimits = [4, 3];

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.cottageLimits[1]");
    }

    /// <summary>There must be one positive limit for every hall level.</summary>
    [Fact]
    public void Create_CottageLimitMissingForHallLevel_RejectsDefinition()
    {
        GameContentData data = WithFounding();
        data.Founding!.CottageLimits = [3];

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.cottageLimits");
    }

    /// <summary>Founders must be present in a positive count that fits the worker limits.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(short.MaxValue + 1)]
    public void Create_FounderCountOutOfRange_RejectsDefinition(int founders)
    {
        GameContentData data = WithFounding();
        data.Founding!.Founders = founders;

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.founders");
    }

    /// <summary>The founding building must be unique and free to place.</summary>
    [Theory]
    [InlineData(2, 0)]
    [InlineData(1, 1)]
    public void Create_HallIsRepeatableOrCostsGoods_RejectsDefinition(int maxPerCity, long wood)
    {
        GameContentData data = WithFounding();
        BuildingData hall = data.Buildings!.OfType<BuildingData>().Single(building => building.Id == "depot");
        hall.MaxPerCity = maxPerCity;
        hall.Cost = new() { ["wood"] = wood };

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.hall");
    }

    /// <summary>The building designated as a cottage must provide housing.</summary>
    [Fact]
    public void Create_CottageIsNotAHouse_RejectsDefinition()
    {
        GameContentData data = WithFounding();
        data.Founding!.Cottage = "lumber_camp";

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.cottage");
    }

    /// <summary>A founding reference must resolve to a building definition.</summary>
    [Fact]
    public void Create_HallDoesNotExist_RejectsDefinition()
    {
        GameContentData data = WithFounding();
        data.Founding!.Hall = "missing";

        ContentAssert.SingleError(data, ContentErrorCode.UnknownReference, "founding.hall");
    }

    /// <summary>Uses the passive two-level depot as the unique founding building in the test catalog.</summary>
    private static GameContentData WithFounding()
    {
        GameContentData data = ContentFixture.Valid();
        BuildingData hall = data.Buildings!.OfType<BuildingData>().Single(building => building.Id == "depot");
        hall.MaxPerCity = 1;
        hall.Demolishable = false;
        hall.Cost = new();
        data.Founding = new FoundingData { Founders = 5, Hall = "depot", Cottage = "hut", CottageLimits = [3, 4] };
        return data;
    }
}
