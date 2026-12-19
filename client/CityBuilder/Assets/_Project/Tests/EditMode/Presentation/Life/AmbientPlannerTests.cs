#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Life;
using CityBuilder.Client.Tests.EditMode.Net;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using Terrain = CityBuilder.Simulation.Content.Terrain;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Life
{
    /// <summary>EditMode tests for <see cref="AmbientPlanner"/> (M1-08 part C).</summary>
    public sealed class AmbientPlannerTests
    {
        /// <summary>Loads the real Era I content fixture (<c>Tests/Fixtures/content.json</c>).</summary>
        private static GameContent LoadContent()
        {
            var dto = new ApiJson().Deserialize<ContentResponseDto>(Fixtures.Read("content.json"))!;
            GameContentResult result = GameContentFactory.Create(ContentMapper.ToData(dto));
            Assert.That(result.IsValid, Is.True);
            return result.Content!;
        }

        /// <summary>Plans townsfolk near cottages, animals near farms/open grass, and birds overhead.</summary>
        [Test]
        public void PlansVillagersAnimalsAndBirds_InsideBounds()
        {
            var buildings = new[]
            {
                MakeBuilding(1, "house", 2, 2),
                MakeBuilding(2, "house", 4, 2),
                MakeBuilding(3, "farm", 3, 5),
            };
            var city = MakeCity(buildings);
            var planner = new AmbientPlanner(new LifeConfig(maxAmbientFigures: 16, maxBirds: 4));

            IReadOnlyList<AmbientPlacement> planned = planner.Plan(city, content: null, gridWidth: 10, gridHeight: 10, effectiveCap: 16);

            Assert.That(planned.Count, Is.InRange(1, 16));
            bool hasVillager = false;
            bool hasAnimal = false;
            bool hasBird = false;
            for (int i = 0; i < planned.Count; i++)
            {
                AmbientFigureKind k = planned[i].Kind;
                if (k == AmbientFigureKind.Villager || k == AmbientFigureKind.VillagerB)
                {
                    hasVillager = true;
                }
                else if (k == AmbientFigureKind.Hen || k == AmbientFigureKind.Goat || k == AmbientFigureKind.Dog)
                {
                    hasAnimal = true;
                }
                else if (k == AmbientFigureKind.Bird)
                {
                    hasBird = true;
                }
            }

            Assert.That(hasVillager, Is.True, "Expected townsfolk near cottages.");
            Assert.That(hasAnimal, Is.True, "Expected animals near farms/cottages.");
            Assert.That(hasBird, Is.True, "Expected overhead birds.");
        }

        /// <summary>Total planned figures never exceed effectiveCap or MaxAmbientFigures even in a large city.</summary>
        [Test]
        public void LargeCity_StrictlyRespectsEffectiveCapAndConfigMax()
        {
            var buildings = new List<Building>();
            int id = 1;
            for (int y = 0; y < 6; y++)
            {
                for (int x = 0; x < 6; x++)
                {
                    buildings.Add(MakeBuilding(id++, x % 2 == 0 ? "house" : "farm", x, y));
                }
            }

            var city = MakeCity(buildings);
            var planner = new AmbientPlanner(new LifeConfig(maxAmbientFigures: 14, maxBirds: 3));

            Assert.That(planner.Plan(city, null, 12, 12, effectiveCap: 20).Count, Is.LessThanOrEqualTo(14));
            Assert.That(planner.Plan(city, null, 12, 12, effectiveCap: 5).Count, Is.LessThanOrEqualTo(5));
            Assert.That(planner.Plan(city, null, 12, 12, effectiveCap: 0).Count, Is.EqualTo(0));
        }

        /// <summary>No ground figure (villager or animal) is ever placed on water tiles or closed land.</summary>
        [Test]
        public void GroundFigures_AvoidWaterAndClosedTiles()
        {
            GameContent content = LoadContent();
            MapDefinition map = content.Map!;
            var city = MakeCity(new[] { MakeBuilding(1, "house", 2, 2), MakeBuilding(2, "farm", 4, 2) });
            var planner = new AmbientPlanner(new LifeConfig(maxAmbientFigures: 16, maxBirds: 2));

            IReadOnlyList<AmbientPlacement> planned = planner.Plan(city, content, map.Width, map.Height, effectiveCap: 16);

            Assert.That(planned.Count, Is.GreaterThan(0));
            for (int i = 0; i < planned.Count; i++)
            {
                AmbientPlacement p = planned[i];
                if (p.Kind == AmbientFigureKind.Bird)
                {
                    continue;
                }

                int tx = (int)p.AnchorX;
                int ty = (int)p.AnchorZ;
                Assert.That(CityQueries.IsLandOpen(city, content, tx, ty), Is.True, $"Ground figure {p.Kind} placed on closed tile ({tx}, {ty}).");
                Assert.That(map.TerrainAt(tx, ty), Is.Not.EqualTo(Terrain.Water), $"Ground figure {p.Kind} placed on water at ({tx}, {ty}).");
            }
        }

        /// <summary>Creates a minimal city with explicit buildings.</summary>
        private static CityState MakeCity(IReadOnlyList<Building> buildings)
        {
            return new CityState(
                clock: 100,
                era: 1,
                nextBuildingId: buildings.Count + 1,
                purse: 500,
                buildings: buildings,
                completedResearch: new List<ResearchId>(),
                activeResearch: null);
        }

        /// <summary>Creates a minimal idle building at the given tile.</summary>
        private static Building MakeBuilding(int id, string typeId, int x, int y)
        {
            return new Building(
                id,
                new BuildingTypeId(typeId),
                x,
                y,
                1,
                0,
                BuildingPhase.Idle,
                0,
                null,
                0,
                0,
                0,
                0,
                new List<KeyValuePair<ItemId, long>>(),
                new List<KeyValuePair<ItemId, long>>());
        }
    }
}
