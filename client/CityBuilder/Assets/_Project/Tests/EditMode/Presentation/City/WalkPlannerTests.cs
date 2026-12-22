#nullable enable

using CityBuilder.Client.Presentation.City;
using CityBuilder.Client.Net;
using CityBuilder.Client.Tests.EditMode.Core;
using CityBuilder.Client.Tests.EditMode.Net;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Presentation.City
{
    /// <summary>
    /// <see cref="WalkPlanner"/> (CR-0008-T2 part D): the walk between two buildings as the shared engine's path rule makes it, with the engine's
    /// seconds, and a crossing step that weighs more than a ground step.
    /// </summary>
    public sealed class WalkPlannerTests
    {
        /// <summary>The fixture content.</summary>
        private GameContent _content = null!;

        /// <summary>Before each test: the content.</summary>
        [SetUp]
        public void LoadContent()
        {
            _content = CityTestData.OpenGrassContent();
        }

        /// <summary>Three ground steps take 15 s (5 s a tile) and make a straight path of four tiles.</summary>
        [Test]
        public void Path_OnOpenGround_IsStraightAndTakesTheEnginesSeconds()
        {
            Building from = House(1, 0, 0);
            Building to = House(2, 3, 0);
            WalkPlanner planner = Planner(from, to);

            WalkPath path = planner.Path(from, to);

            Assert.That(path.TileCount, Is.EqualTo(4));
            Assert.That(planner.Seconds(from, to), Is.EqualTo(15));
        }

        /// <summary>A building in the way is walked around when a way around exists (the path rule): two more steps, 25 s.</summary>
        [Test]
        public void Path_WithABuildingInTheWay_GoesAround()
        {
            Building from = House(1, 0, 0);
            Building between = House(3, 1, 0);
            Building to = House(2, 3, 0);
            WalkPlanner planner = Planner(from, between, to);

            WalkPath path = planner.Path(from, to);

            Assert.That(path.StepCount, Is.EqualTo(5));
            Assert.That(planner.Seconds(from, to), Is.EqualTo(25));
        }

        /// <summary>A completed building and its isolated dirt road share the same visual speed as the engine.</summary>
        [Test]
        public void Path_WithFastBuildingsAndOneRoad_UsesEngineStepTimes()
        {
            string json = CityTestData.OnOpenGrass(Fixtures.Read("content.json"))
                .Replace("\"groundTileMillis\":", "\"buildingTilesUseRoadSpeed\":true,\"groundTileMillis\":");
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(json)!;
            GameContent content = GameContentFactory.Create(ContentMapper.ToData(dto)).Content!;
            Building from = House(1, 0, 0);
            Building to = House(2, 3, 0);
            var planner = new WalkPlanner(content);
            planner.Load(new CityState(0, 1, 100, 0, new[] { from, to }, new ResearchId[0], null,
                roads: new[] { new RoadTile(1, 0, 1) }));

            WalkPath path = planner.Path(from, to);
            path.Sample(0.25f, out float x, out _, out _, out _);

            Assert.That(planner.Seconds(from, to), Is.EqualTo(10));
            Assert.That(x, Is.EqualTo(1.5f).Within(0.001f));
        }

        /// <summary>A snapshot after a bridge removal can still contain a walk with its original departure and arrival.</summary>
        [Test]
        public void Path_WhenTheBridgeIsGone_StandsAtTheRecordedOrigin()
        {
            string json = CityTestData.OnOpenGrass(Fixtures.Read("content.json"));
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(json)!;
            var data = ContentMapper.ToData(dto);
            var rows = data.Map!.Tiles!;
            for (int row = 0; row < rows.Count; row++)
            {
                rows[row] = rows[row]!.Remove(1, 1).Insert(1, "W");
            }

            var planner = new WalkPlanner(GameContentFactory.Create(data).Content!);
            Building from = House(1, 3, 0);
            Building to = House(2, 0, 0);
            planner.Load(new CityState(0, 1, 100, 0, new[] { from, to }, new ResearchId[0], null));

            WalkPath path = planner.Path(from, to);
            path.Sample(0.5f, out float x, out _, out _, out _);

            Assert.That(path.StepCount, Is.Zero);
            Assert.That(x, Is.EqualTo(3.5f));
        }

        /// <summary>Planning before the map was read is a mistake and says so.</summary>
        [Test]
        public void Path_BeforeLoad_Throws()
        {
            var planner = new WalkPlanner(_content);

            Assert.Throws<System.InvalidOperationException>(() => planner.Path(House(1, 0, 0), House(2, 3, 0)));
        }

        /// <summary>A planner loaded with a city of the given buildings.</summary>
        private WalkPlanner Planner(params Building[] buildings)
        {
            var planner = new WalkPlanner(_content);
            planner.Load(new CityState(0, 1, 100, 0, buildings, new ResearchId[0], null));
            return planner;
        }

        /// <summary>A finished cottage.</summary>
        private static Building House(int id, int x, int y)
        {
            return new Building(id, new BuildingTypeId("house"), x, y, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        }
    }
}
