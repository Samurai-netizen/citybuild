using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>Checks the opt-in founding catalog and its level-five progression before the Town Charter.</summary>
public sealed class FoundingEra1ContentTests
{
    /// <summary>The separate catalog file used for the founding-era prototype.</summary>
    private const string CatalogFile = "era1-founding-content.json";

    /// <summary>The catalog has five levels for each of the 14 types and requires the other 15 nodes for the Charter.</summary>
    [Fact]
    public void Load_FoundingCatalog_HasAllLevelsAndResearch()
    {
        GameContent content = ContentAssert.Valid(ContentFile.ReadServer(CatalogFile));

        Assert.NotEqual(ContentAssert.Valid(ContentFile.ReadServer("era1-content.json")).ContentVersion, content.ContentVersion);
        FoundingDefinition founding = Assert.IsType<FoundingDefinition>(content.Founding);
        Assert.Equal(5, founding.Founders);
        Assert.Equal([3, 4, 4, 5, 6], founding.CottageLimits);
        BuildingDefinition hall = Assert.Single(content.Buildings, building => building.Id == founding.Hall);
        Assert.All(hall.Levels, level => Assert.Empty(level.Storage));
        Assert.Equal(14, content.Buildings.Count);
        Assert.All(content.Buildings, building => Assert.Equal(5, building.MaxLevel));
        Assert.Equal(16, content.Research.Count);
        ResearchDefinition charter = Assert.Single(content.Research, node => node.Effects.OfType<GrantCharterEffect>().Any());
        Assert.Equal(15, charter.Prerequisites.Count);
    }

    /// <summary>Without the Charter, the content graph can still reach every building level from the starting city.</summary>
    [Fact]
    public void Load_ExcludingTheCharter_ReachesEveryLevel()
    {
        GameContentData data = BeforeCharter();

        GameContent content = ContentAssert.Valid(data);

        Assert.Equal(70, content.Buildings.Sum(building => building.Levels.Count));
    }

    /// <summary>Removing one final upgrade effect is caught by the reachability check at the affected level.</summary>
    [Fact]
    public void Load_MissingTheFinalWoodcutterEffect_RejectsLevelFive()
    {
        GameContentData data = BeforeCharter();
        ResearchData guild = Assert.Single(data.Research!, node => node?.Id == "guild_of_masons")!;
        ResearchEffectData effect = Assert.Single(guild.Effects!, effect => effect?.Type == "maxLevelBonus" && effect.Building == "woodcutter")!;
        Assert.True(guild.Effects!.Remove(effect));

        ContentAssert.SingleError(data, ContentErrorCode.BuildingUnreachable, "buildings[woodcutter].levels[5]");
    }

    /// <summary>Removes the Charter and goals from a copy to exercise the content graph with pre-Charter opportunities alone.</summary>
    private static GameContentData BeforeCharter()
    {
        GameContentData data = ContentFile.ReadServer(CatalogFile);
        Assert.Equal(1, data.Research!.RemoveAll(node => node?.Id == "town_charter"));
        data.Chapters = null;
        return data;
    }
}
