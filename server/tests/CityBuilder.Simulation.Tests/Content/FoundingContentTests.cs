using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>Checks that optional founding rules describe a legal first building and a consistent housing limit.</summary>
public sealed class FoundingContentTests
{
    /// <summary>The opt-in catalog exposes its starting residents and limits by hall level.</summary>
    [Fact]
    public void Create_ValidFoundingContent_ExposesDefinition()
    {
        FoundingDefinition founding = Assert.IsType<FoundingDefinition>(ContentAssert.Valid(WithFounding()).Founding);

        Assert.Equal(5, founding.Founders);
        Assert.Equal(new BuildingTypeId("depot"), founding.Hall);
        Assert.Equal(new BuildingTypeId("hut"), founding.Cottage);
        Assert.Equal([3, 4], founding.CottageLimits);
    }

    /// <summary>The shipped catalogs continue to load with the original opening.</summary>
    [Theory]
    [InlineData("mvp-content.json")]
    [InlineData("era1-content.json")]
    public void Create_ShippedCatalog_OmitsFoundingRules(string fileName) =>
        Assert.Null(ContentAssert.Valid(ContentFile.ReadServer(fileName)).Founding);

    /// <summary>A two-level hall cannot have fewer cottage places at its second level.</summary>
    [Fact]
    public void Create_CottageLimitDecreases_RejectsDefinition()
    {
        GameContentData data = WithFounding();
        Assert.IsType<FoundingData>(data.Founding).CottageLimits = [4, 3];

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.cottageLimits[1]");
    }

    /// <summary>There must be one positive limit for every hall level.</summary>
    [Fact]
    public void Create_CottageLimitMissingForHallLevel_RejectsDefinition()
    {
        GameContentData data = WithFounding();
        Assert.IsType<FoundingData>(data.Founding).CottageLimits = [3];

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.cottageLimits");
    }

    /// <summary>Founders must be present in a positive count that fits the worker limits.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(short.MaxValue + 1)]
    public void Create_FounderCountOutOfRange_RejectsDefinition(int founders)
    {
        GameContentData data = WithFounding();
        Assert.IsType<FoundingData>(data.Founding).Founders = founders;

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.founders");
    }

    /// <summary>The founding building must be unique and free to place.</summary>
    [Theory]
    [InlineData(2, 0)]
    [InlineData(1, 1)]
    public void Create_HallIsRepeatableOrCostsGoods_RejectsDefinition(int maxPerCity, long wood)
    {
        GameContentData data = WithFounding();
        Assert.NotNull(data.Buildings);
        BuildingData hall = data.Buildings.OfType<BuildingData>().Single(building => building.Id == "depot");
        hall.MaxPerCity = maxPerCity;
        hall.Cost = new() { ["wood"] = wood };

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.hall");
    }

    /// <summary>The building designated as a cottage must provide housing.</summary>
    [Fact]
    public void Create_CottageIsNotAHouse_RejectsDefinition()
    {
        GameContentData data = WithFounding();
        Assert.IsType<FoundingData>(data.Founding).Cottage = "lumber_camp";

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "founding.cottage");
    }

    /// <summary>A founding reference must resolve to a building definition.</summary>
    [Fact]
    public void Create_HallDoesNotExist_RejectsDefinition()
    {
        GameContentData data = WithFounding();
        Assert.IsType<FoundingData>(data.Founding).Hall = "missing";

        ContentAssert.SingleError(data, ContentErrorCode.UnknownReference, "founding.hall");
    }

    /// <summary>Uses the passive two-level depot as the unique founding building in the test catalog.</summary>
    private static GameContentData WithFounding()
    {
        GameContentData data = ContentFixture.Valid();
        Assert.NotNull(data.Buildings);
        BuildingData hall = data.Buildings.OfType<BuildingData>().Single(building => building.Id == "depot");
        hall.MaxPerCity = 1;
        hall.Demolishable = false;
        hall.Cost = new();
        data.Founding = new FoundingData { Founders = 5, Hall = "depot", Cottage = "hut", CottageLimits = [3, 4] };
        return data;
    }
}
