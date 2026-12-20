#nullable enable

using System.Collections.Generic;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.City;
using UnityEngine;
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

        /// <summary>Track actual flights through repeated city updates on both normal and tiny maps.</summary>
        [TestCase(18, 14)]
        [TestCase(3, 2)]
        public void BirdsVisitOuterQuartersWithoutLeavingMapOrJumping(int width, int height)
        {
            var host = new GameObject("FlightTest");
            var view = new AmbientLifeView(new CityGrid(width, height), host.transform);
            try
            {
                var city = MakeCity(new Building[0]);
                view.Show(city, null);
                var birds = new List<Transform>();
                foreach (Transform child in host.transform.Find("AmbientLife"))
                {
                    if (child.name.StartsWith("Ambient_Bird_"))
                    {
                        birds.Add(child);
                    }
                }

                Assert.That(birds.Count, Is.EqualTo(4));
                Vector3[] previous = birds.ConvertAll(b => b.localPosition).ToArray();
                int corners = 0;
                float longestStep = 0f;
                float margin = 1f;
                for (int frame = 0; frame < 90 * 30; frame++)
                {
                    if (frame % 30 == 0)
                    {
                        view.Show(city, null);
                    }

                    view.Tick(1f / 30f);
                    for (int i = 0; i < birds.Count; i++)
                    {
                        Vector3 point = birds[i].localPosition;
                        longestStep = Mathf.Max(longestStep, Vector3.Distance(previous[i], point));
                        previous[i] = point;
                        float x = point.x / (width * CityGrid.TileSize);
                        float z = point.z / (height * CityGrid.TileSize);
                        margin = Mathf.Min(margin, Mathf.Min(x, 1f - x), Mathf.Min(z, 1f - z));
                        if (Mathf.Abs(x - 0.5f) > 0.25f && Mathf.Abs(z - 0.5f) > 0.25f)
                        {
                            corners |= 1 << ((x > 0.5f ? 1 : 0) + (z > 0.5f ? 2 : 0));
                        }
                    }
                }

                Assert.That(margin, Is.GreaterThanOrEqualTo(0f));
                Assert.That(longestStep, Is.LessThan(0.08f));
                Assert.That(corners, Is.EqualTo(15), "Each corner should see a flyover.");
            }
            finally
            {
                view.Destroy();
                Object.DestroyImmediate(host);
            }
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

        /// <summary>One-second prediction updates must leave existing villagers, animals and birds in motion.</summary>
        [Test]
        public void AmbientRefresh_KeepsActiveFiguresAndTheirTravel()
        {
            var host = new GameObject("Ambient refresh test");
            var view = new AmbientLifeView(new CityGrid(16, 16), host.transform);
            try
            {
                var home = MakeBuilding(1, "house", 6, 6);
                var farm = MakeBuilding(2, "farm", 10, 10);
                view.Show(MakeCity(new[] { home, farm }), null);
                Transform root = host.transform.Find("AmbientLife");
                var first = new List<Transform>();
                foreach (Transform child in root)
                {
                    first.Add(child);
                }

                Assert.That(first.Count, Is.GreaterThanOrEqualTo(5));
                Vector3 start = first[0].localPosition;
                for (int second = 0; second < 8; second++)
                {
                    for (int step = 0; step < 60; step++)
                    {
                        view.Tick(1f / 60f);
                    }

                    Vector3 last = first[0].localPosition;
                    view.Show(MakeCity(new[] { home, farm }), null);
                    for (int i = 0; i < first.Count; i++)
                    {
                        Assert.That(root.GetChild(i), Is.SameAs(first[i]));
                    }

                    Assert.That(first[0].localPosition, Is.EqualTo(last));
                }

                Assert.That(Vector3.Distance(start, first[0].localPosition), Is.GreaterThan(0.25f));
                view.Show(MakeCity(new[] { farm }), null);
                Assert.That(first[0] == null, Is.True);
                Assert.That(root.GetChild(0), Is.SameAs(first[2]), "a surviving animal keeps its pose when its index changes");
            }
            finally
            {
                view.Destroy();
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>Sample many arrivals and departures so no turn or stop can snap in a single frame.</summary>
        [Test]
        public void AmbientGroundMotion_TurnsAndBrakesGradually()
        {
            var host = new GameObject("Ambient stride test");
            var view = new AmbientLifeView(new CityGrid(16, 16), host.transform, new LifeConfig(maxBirds: 0));
            try
            {
                view.Show(MakeCity(new[] { MakeBuilding(1, "house", 7, 7) }), null);
                Transform figure = host.transform.Find("AmbientLife").GetChild(0);
                float lastSpeed = 0f;
                float distance = 0f;
                for (int frame = 0; frame < 3600; frame++)
                {
                    Vector3 before = figure.localPosition;
                    Quaternion heading = figure.localRotation;
                    view.Tick(1f / 60f);
                    float step = Vector3.Distance(before, figure.localPosition);
                    Assert.That(Quaternion.Angle(heading, figure.localRotation), Is.LessThan(5f));
                    Assert.That(Mathf.Abs(step * 60f - lastSpeed), Is.LessThan(0.1f));
                    lastSpeed = step * 60f;
                    distance += step;
                }

                Assert.That(distance, Is.GreaterThan(5f));
            }
            finally
            {
                view.Destroy();
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>Smoke should still be rising at the old reset time and shrink smoothly at the new seam.</summary>
        [Test]
        public void Smoke_LingersAndDisappearsBeforeWrapping()
        {
            var anchor = new GameObject("Chimney");
            var model = new GameObject("Puff");
            try
            {
                var smoke = new SmokePuffs(model, anchor.transform);
                Transform puff = anchor.transform.GetChild(0);
                smoke.Tick(2.4f, 1f);
                Assert.That(puff.localScale.x, Is.GreaterThan(0.5f));
                int wraps = 0;
                for (int frame = 0; frame < 1200; frame++)
                {
                    float height = puff.localPosition.y;
                    float size = puff.localScale.x;
                    smoke.Tick(1f / 60f, 1f);
                    if (puff.localPosition.y < height)
                    {
                        Assert.That(Mathf.Max(size, puff.localScale.x), Is.LessThan(0.002f));
                        wraps++;
                    }
                }

                Assert.That(wraps, Is.InRange(3, 5));
            }
            finally
            {
                Object.DestroyImmediate(anchor);
                Object.DestroyImmediate(model);
            }
        }

        /// <summary>A temporary cut to the frame budget should park birds and restore the same ones after recovery.</summary>
        [Test]
        public void AmbientRefresh_KeepsParkedBirdsUntilBudgetRecovers()
        {
            var host = new GameObject("Ambient cap test");
            var config = new LifeConfig(maxAmbientFigures: 6, slowFramesBeforeStepDown: 1, fastFramesBeforeStepUp: 1);
            var view = new AmbientLifeView(new CityGrid(16, 16), host.transform, config);
            try
            {
                var city = MakeCity(new[] { MakeBuilding(1, "house", 6, 6), MakeBuilding(2, "farm", 10, 10) });
                view.Show(city, null);
                Transform bird = host.transform.Find("AmbientLife").GetChild(5);
                view.Tick(0.06f);
                view.Show(city, null);
                Assert.That(bird == null, Is.False);
                Assert.That(bird.gameObject.activeSelf, Is.False);
                for (int i = 0; i < 180; i++)
                {
                    view.Tick(0.01f);
                }

                Assert.That(bird.gameObject.activeSelf, Is.True);
            }
            finally
            {
                view.Destroy();
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>River highlights turn around gently rather than snapping at the trough of a short pulse.</summary>
        [Test]
        public void RiverShimmer_HasContinuousVelocity()
        {
            GameContent content = LoadContent();
            var map = content.Map!;
            var host = new GameObject("Shimmer test");
            var view = new WaterAndBreezeLifeView(new CityGrid(map.Width, map.Height), host.transform);
            try
            {
                view.Show(MakeCity(new Building[0]), content);
                Transform glint = host.transform.Find("WaterLife/Glint 0");
                Assert.That(glint.gameObject.activeSelf, Is.True);
                view.Tick(0.02f, null);
                float previous = glint.localScale.x;
                float speed = 0f;
                float peak = 0f;
                for (int i = 0; i < 1500; i++)
                {
                    view.Tick(0.02f, null);
                    float current = glint.localScale.x;
                    float next = (current - previous) / 0.02f;
                    if (i > 0)
                    {
                        Assert.That(Mathf.Abs(next - speed), Is.LessThan(0.01f));
                    }

                    peak = Mathf.Max(peak, Mathf.Abs(next));
                    previous = current;
                    speed = next;
                }

                Assert.That(peak, Is.GreaterThan(0.01f));
            }
            finally
            {
                view.Destroy();
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>Creates a minimal city with explicit buildings.</summary>
        private static CityState MakeCity(IReadOnlyList<Building> buildings)
        {
            // Demolition leaves gaps in the surviving building IDs.
            int nextId = 1;
            foreach (Building building in buildings)
            {
                nextId = System.Math.Max(nextId, building.Id + 1);
            }

            return new CityState(
                clock: 100,
                era: 1,
                nextBuildingId: nextId,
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
