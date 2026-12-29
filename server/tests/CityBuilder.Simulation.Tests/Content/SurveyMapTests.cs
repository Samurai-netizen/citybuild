using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>Checks the city-wide discovery map and its research unlock from the shipped content.</summary>
public sealed class SurveyMapTests
{
    /// <summary>The old starter plot is preserved and soil occurs only across the river.</summary>
    [Fact]
    public void Map_PreservesStarterAndPlacesSoilAcrossRiver()
    {
        GameContent content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));
        MapDefinition map = Assert.IsType<MapDefinition>(content.Map);

        Assert.Equal(50, map.Width);
        int starterLand = 0;
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                Terrain terrain = map.TerrainAt(x, y);
                if (map.AreaAt(x, y) == map.StartArea && terrain != Terrain.Water)
                {
                    starterLand++;
                }

                if (terrain == Terrain.Soil)
                {
                    Assert.True(x > 20);
                }
            }
        }

        Assert.Equal(100, starterLand);
    }

    /// <summary>Land Survey unlocks a building and leaves discovery to its workers.</summary>
    [Fact]
    public void LandSurvey_UnlocksBuildingWithoutOpeningAnArea()
    {
        GameContent content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));
        Assert.True(content.TryGetResearch(new ResearchId("land_survey"), out ResearchDefinition? research));

        Assert.Single(research.Effects.OfType<UnlockBuildingEffect>());
        Assert.Empty(research.Effects.OfType<OpenLandEffect>());
    }
}
