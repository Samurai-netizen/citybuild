using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Map;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// M1-03 acceptance: the town the Chronicle of <c>29</c> asks for can be laid out on the Era I map. Every building of chapters 1–5 is placed
/// by the placement rule, in chapter order, each on a city holding the ones before it (built), with the research of its chapter done; the
/// eight road tiles and the bridge of chapters 2 and 3 are placed by the road rule; then every link of the three chains is walkable.
/// </summary>
public sealed class Era1TownLayoutTests
{
    /// <summary>The server's Era I content, with the map.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>The research done by the end of chapter 5, including the bridge and survey office unlocks.</summary>
    private static readonly string[] _research =
        ["trade_charter", "stone_cutting", "sturdy_boots", "land_survey", "bridge_building", "open_fields", "timber_framing", "milling", "masonry"];

    /// <summary>The town in the Chronicle's order: type and tile (area A, the farms on the east bank's fertile soil).</summary>
    private static readonly (string Type, int X, int Y)[] _town =
    [
        ("house", 13, 13), ("woodcutter", 15, 17), ("scriptorium", 12, 12), ("sawmill", 14, 14), ("trading_post", 16, 14),
        ("courier_station", 13, 15), ("warehouse", 17, 15),
        ("quarry", 16, 11), ("stonemason", 15, 12),
        ("farm", 21, 11), ("farm", 22, 12), ("windmill", 18, 18),
        ("bakery", 17, 18), ("town_hall", 11, 18),
    ];

    /// <summary>The chains' links as indices into <see cref="_town"/>: logs, planks, stone, cut stone, grain, flour, bread.</summary>
    private static readonly (int Source, int Target)[] _links = [(1, 3), (3, 4), (7, 8), (8, 6), (9, 11), (10, 11), (11, 12), (12, 6)];

    /// <summary>Each building of the town is allowed on its tile, after the ones before it.</summary>
    [Fact]
    public void PlaceBuilding_TheChroniclesTown_FitsTheMap()
    {
        for (int index = 0; index < _town.Length; index++)
        {
            (string type, int x, int y) = _town[index];
            CityState city = City(purse: 100_000, completedResearch: _research, buildings: [.. Built(index)], survey: FarBank());

            RulesAssert.Ok(CityRules.PlaceBuilding(city, _content, new BuildingTypeId(type), x, y));
        }
    }

    /// <summary>Eight road tiles and a bridge are placed, and every link of the chains is walkable over the bridge.</summary>
    [Fact]
    public void PlaceRoads_EightTilesAndABridge_JoinEveryChain()
    {
        CityState city = City(purse: 100_000, completedResearch: _research, buildings: [.. Built(_town.Length)], survey: FarBank());

        RulesAssert.Ok(RoadRules.PlaceRoads(city, _content, [(14, 16), (15, 16), (16, 16), (17, 16), (18, 16), (19, 16), (21, 16), (21, 17)]));
        RulesAssert.Ok(RoadRules.PlaceRoads(city, _content, [(20, 16)]));

        var paths = new PathFinder(_content);
        paths.Load(city);
        Assert.All(_links, link =>
        {
            Building source = city.Buildings[link.Source];
            Building target = city.Buildings[link.Target];
            Assert.True(paths.TryMeasure(source.X, source.Y, target.X, target.Y, out _), $"{source.TypeId.Value} → {target.TypeId.Value}");
        });
    }

    /// <summary>Discovered farm sites and the paths connecting them to the bridge landing.</summary>
    private static SurveyState FarBank() => new(
        from x in Enumerable.Range(21, 2)
        from y in Enumerable.Range(11, 7)
        select new SurveyTile(x, y));

    /// <summary>The first <paramref name="count"/> buildings of the town, built and idle, with ids from 1.</summary>
    private static IEnumerable<Building> Built(int count) =>
        _town.Take(count).Select((building, index) => Idle(index + 1, building.Type, building.X, building.Y));
}
