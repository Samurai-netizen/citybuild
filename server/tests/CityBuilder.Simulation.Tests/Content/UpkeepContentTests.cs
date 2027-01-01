using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>Checks that the optional upkeep catalog has one valid pantry and integer demand values.</summary>
public sealed class UpkeepContentTests
{
    /// <summary>An ordinary catalog and a hall catalog with validated upkeep both load.</summary>
    [Fact]
    public void Create_OmittedOrValidUpkeep_IsValid()
    {
        ContentAssert.Valid(ContentFixture.Valid());
        ContentAssert.Valid(WithUpkeep());
    }

    /// <summary>A good used only for upkeep still has a use in the content graph.</summary>
    [Fact]
    public void Create_SupplyGoodHasNoOtherUse_IsValid()
    {
        ContentAssert.Valid(WithUpkeep(data =>
        {
            ContentFixture.Level(data, "post", 2).UpgradeCost = new() { ["gold"] = 35, ["wood"] = 4 };
            ResearchData node = data.Research!.OfType<ResearchData>().Single(research => research.Id == "better_saws");
            node.Cost = new() { ["gold"] = 60, ["wood"] = 5 };
        }));
    }

    /// <summary>Invalid roles, rates, thresholds and hall-level limits are rejected at their content paths.</summary>
    [Theory]
    [InlineData("founding", "upkeep")]
    [InlineData("missingGood", "upkeep.timber")]
    [InlineData("currency", "upkeep.bread")]
    [InlineData("duplicateGood", "upkeep.bread")]
    [InlineData("zeroCoverage", "upkeep.timberResidentSeconds")]
    [InlineData("negativeThreshold", "upkeep.cottageSelfFedResidents")]
    [InlineData("negativeGrace", "upkeep.foundingGraceSeconds")]
    [InlineData("missingLevel", "upkeep.hallCapacities")]
    [InlineData("fallingCapacity", "upkeep.hallCapacities[1]")]
    public void Create_InvalidUpkeep_ReportsTheField(string problem, string path)
    {
        GameContentData data = WithUpkeep();
        UpkeepData upkeep = data.Upkeep!;
        switch (problem)
        {
            case "founding": data.Founding = null; break;
            case "missingGood": upkeep.Timber = "missing"; break;
            case "currency": upkeep.Bread = "gold"; break;
            case "duplicateGood": upkeep.Bread = "wood"; break;
            case "zeroCoverage": upkeep.TimberResidentSeconds = 0; break;
            case "negativeThreshold": upkeep.CottageSelfFedResidents = -1; break;
            case "negativeGrace": upkeep.FoundingGraceSeconds = -1; break;
            case "missingLevel": upkeep.HallCapacities = [4]; break;
            case "fallingCapacity": upkeep.HallCapacities = [4, 3]; break;
        }

        GameContentResult result = GameContentFactory.Create(data);
        Assert.False(result.IsValid);
        Assert.Null(result.Content);
        Assert.Contains(result.Errors, error => error.Path == path);
    }

    /// <summary>Creates a founding catalog with a two-level hall and synthetic wood and board supply roles.</summary>
    internal static GameContentData WithUpkeep(Action<GameContentData>? change = null) => ContentFixture.ValidWithChronicle(data =>
    {
        BuildingData hall = ContentFixture.Building(data, "depot");
        hall.MaxPerCity = 1;
        hall.Demolishable = false;
        hall.Cost = new();
        data.Founding = new FoundingData { Founders = 5, Hall = "depot", Cottage = "hut", CottageLimits = [3, 4] };
        data.Upkeep = new UpkeepData
        {
            Timber = "wood",
            Bread = "boards",
            TimberResidentSeconds = 7_200,
            BreadResidentSeconds = 3_600,
            CottageSelfFedResidents = 5,
            FoundingGraceSeconds = 3_600,
            HallCapacities = [4, 10],
        };
        change?.Invoke(data);
    });
}
