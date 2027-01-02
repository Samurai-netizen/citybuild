using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>Validates per-project crew limits, work precision and shortage rates before the catalog can load.</summary>
public sealed class ConstructionCrewContentTests
{
    /// <summary>The catalog with two independent research bonuses accepts a fully unlocked crew of seven.</summary>
    [Fact]
    public void Create_CrewResearchAndShortageRates_Loads()
    {
        GameContentData data = WithCrews(5);
        SetBonus(data, "guild", 1);
        SetBonus(data, "charter", 1);
        Building(data, "lumber_camp").ShortageSpeedPermille = 500;
        Building(data, "school").ShortageSpeedPermille = 0;

        GameContent content = ContentAssert.Valid(data);
        ConstructionCrewDefinition crews = Assert.IsType<ConstructionCrewDefinition>(content.ConstructionCrews);
        Assert.Equal(5, crews.BaseLimit);
        Assert.Equal(7, crews.MaxLimit);
        Assert.Equal(1_000_000L, crews.WorkUnitsPerWorkerSecond);

        long[] fullSpeed = [0, 1_000_000, 1_800_000, 2_440_000, 2_952_000, 3_361_600, 3_689_280, 3_951_424];
        long[] shortageSpeed = [0, 500_000, 900_000, 1_220_000, 1_476_000, 1_680_800, 1_844_640, 1_975_712];
        Assert.Equal(fullSpeed, Enumerable.Range(0, 8).Select(workers => crews.WorkUnitsPerSecond(workers, underShortage: false)));
        Assert.Equal(shortageSpeed, Enumerable.Range(0, 8).Select(workers => crews.WorkUnitsPerSecond(workers, underShortage: true)));

        Assert.Equal(500, content.Buildings.Single(building => building.Id.Value == "lumber_camp").ShortageSpeedPermille);
        Assert.Equal(0, content.Buildings.Single(building => building.Id.Value == "school").ShortageSpeedPermille);
        Assert.Equal(1_000, content.Buildings.Single(building => building.Id.Value == "depot").ShortageSpeedPermille);
    }

    /// <summary>The base crew limit is a positive, representable worker count.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(short.MaxValue + 1)]
    public void Create_BaseCrewLimitOutOfRange_RejectsDefinition(int baseLimit) =>
        ContentAssert.SingleError(WithCrews(baseLimit), ContentErrorCode.InvalidValue, "constructionCrews.baseLimit");

    /// <summary>A scale that represents six contributors but rounds the seventh must fail validation.</summary>
    [Fact]
    public void Create_SeventhContributionWouldRound_RejectsDefinition()
    {
        GameContentData data = WithCrews(7);
        Assert.IsType<ConstructionCrewData>(data.ConstructionCrews).WorkUnitsPerWorkerSecond = 6_250;

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "constructionCrews.workUnitsPerWorkerSecond");
    }

    /// <summary>Converting the largest supported build cost in labor to work units must fit in a signed long.</summary>
    [Fact]
    public void Create_WorkScaleCanOverflow_RejectsDefinition()
    {
        GameContentData data = WithCrews(1);
        Assert.IsType<ConstructionCrewData>(data.ConstructionCrews).WorkUnitsPerWorkerSecond =
            long.MaxValue / GameContentFactory.MaxQuantity + 1;

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "constructionCrews.workUnitsPerWorkerSecond");
    }

    /// <summary>The contribution multiplier describes a positive, non-increasing contribution.</summary>
    [Theory]
    [InlineData(0, 5)]
    [InlineData(6, 5)]
    public void Create_ContributionMultiplierOutOfRange_RejectsDefinition(int numerator, int denominator)
    {
        GameContentData data = WithCrews(1);
        ConstructionCrewData crews = Assert.IsType<ConstructionCrewData>(data.ConstructionCrews);
        crews.ContributionNumerator = numerator;
        crews.ContributionDenominator = denominator;

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "constructionCrews.contributionNumerator");
    }

    /// <summary>All crew sizes must produce an integral rate even when the city has a shortage.</summary>
    [Fact]
    public void Create_ShortageRateWouldRound_RejectsDefinition()
    {
        GameContentData data = WithCrews(1);
        Assert.IsType<ConstructionCrewData>(data.ConstructionCrews).WorkUnitsPerWorkerSecond = 11;

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "constructionCrews.shortageSpeedPermille");
    }

    /// <summary>A shortage must leave a positive construction rate so the city can build its way out.</summary>
    [Fact]
    public void Create_ConstructionStopsDuringShortage_RejectsDefinition()
    {
        GameContentData data = WithCrews(1);
        Assert.IsType<ConstructionCrewData>(data.ConstructionCrews).ShortageSpeedPermille = 0;

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "constructionCrews.shortageSpeedPermille");
    }

    /// <summary>New construction crew bonuses require the matching catalog capability.</summary>
    [Fact]
    public void Create_CrewBonusWithoutCrews_RejectsEffect()
    {
        GameContentData data = ContentFixture.Valid();
        SetBonus(data, "guild", 1);

        ContentAssert.SingleError(data, ContentErrorCode.InvalidEffectTarget, "research[guild].effects[#1].type");
    }

    /// <summary>The research effect must add at least one builder position.</summary>
    [Fact]
    public void Create_ZeroCrewBonus_RejectsEffect()
    {
        GameContentData data = WithCrews(5);
        SetBonus(data, "guild", 0);

        ContentAssert.SingleError(data, ContentErrorCode.NotPositive, "research[guild].effects[#1].amount");
    }

    /// <summary>The combined limit after all research must fit the worker count bound.</summary>
    [Fact]
    public void Create_CombinedCrewLimitAboveBound_RejectsDefinition()
    {
        GameContentData data = WithCrews(short.MaxValue - 1);
        SetBonus(data, "guild", 1);
        SetBonus(data, "charter", 1);

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "constructionCrews.baseLimit");
    }

    /// <summary>A crew-based catalog must use the matching effect for additional construction capacity.</summary>
    [Fact]
    public void Create_LegacySlotBonusWithCrews_RejectsEffect()
    {
        GameContentData data = WithCrews(5);
        Assert.IsType<List<ResearchEffectData?>>(Research(data, "guild").Effects).Add(new ResearchEffectData { Type = "builderSlotBonus", Amount = 1 });

        ContentAssert.SingleError(data, ContentErrorCode.InvalidEffectTarget, "research[guild].effects[#1].type");
    }

    /// <summary>An invalid shortage speed is rejected even when a catalog has no construction crews.</summary>
    [Theory]
    [InlineData(-1)]
    [InlineData(1001)]
    public void Create_BuildingShortageSpeedOutOfRange_RejectsDefinition(int permille)
    {
        GameContentData data = ContentFixture.Valid();
        Building(data, "lumber_camp").ShortageSpeedPermille = permille;

        ContentAssert.SingleError(data, ContentErrorCode.InvalidValue, "buildings[lumber_camp].shortageSpeedPermille");
    }

    /// <summary>The live and frozen-era rules still use citywide builder slots and full work speed.</summary>
    [Theory]
    [InlineData("mvp-content.json")]
    [InlineData("era1-content.json")]
    public void Create_ShippedCatalog_OmitsCrewDefinitions(string fileName)
    {
        GameContent content = ContentAssert.Valid(ContentFile.ReadServer(fileName));

        Assert.Null(content.ConstructionCrews);
        Assert.All(content.Buildings, building => Assert.Equal(1_000, building.ShortageSpeedPermille));
    }

    /// <summary>The new crew definitions leave the ordinary graph check for researched levels in force.</summary>
    [Fact]
    public void Create_CrewCatalogWithUnreachableLevel_RejectsCatalog()
    {
        GameContentData data = WithCrews(5);
        Assert.IsType<List<ResearchEffectData?>>(Research(data, "guild").Effects).Clear();

        ContentAssert.SingleError(data, ContentErrorCode.BuildingUnreachable, "buildings[hut].levels[3]");
    }

    /// <summary>Uses the proposal's 4/5 multiplier, exact scale and half speed in a small content fixture.</summary>
    private static GameContentData WithCrews(int baseLimit)
    {
        GameContentData data = ContentFixture.Valid();
        Assert.IsType<List<ResearchEffectData?>>(Research(data, "guild").Effects).RemoveAt(1);
        data.ConstructionCrews = new ConstructionCrewData
        {
            BaseLimit = baseLimit,
            WorkUnitsPerWorkerSecond = 1_000_000,
            ContributionNumerator = 4,
            ContributionDenominator = 5,
            ShortageSpeedPermille = 500,
        };
        return data;
    }

    /// <summary>Finds one building in the test catalog by its known id.</summary>
    private static BuildingData Building(GameContentData data, string id)
    {
        Assert.NotNull(data.Buildings);
        return data.Buildings.OfType<BuildingData>().Single(building => building.Id == id);
    }

    /// <summary>Finds one research node in the test catalog by its known id.</summary>
    private static ResearchData Research(GameContentData data, string id)
    {
        Assert.NotNull(data.Research);
        return data.Research.OfType<ResearchData>().Single(node => node.Id == id);
    }

    /// <summary>Replaces any legacy slot bonus on this node and adds a per-crew bonus at the end of the effect list.</summary>
    private static void SetBonus(GameContentData data, string id, int amount)
    {
        ResearchData node = Research(data, id);
        Assert.NotNull(node.Effects);
        node.Effects.RemoveAll(effect => effect?.Type == "builderSlotBonus");
        node.Effects.Add(new ResearchEffectData { Type = "constructionCrewLimitBonus", Amount = amount });
    }
}
