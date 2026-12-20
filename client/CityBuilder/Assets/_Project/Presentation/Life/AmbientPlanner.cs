#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using Terrain = CityBuilder.Simulation.Content.Terrain;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Deterministically plans ambient townsfolk, animals, and birds from a city snapshot and content map (M1-08 part C).
    /// Read-only over <see cref="CityState"/>; strictly capped by both the frame budget governor and <see cref="LifeConfig.MaxAmbientFigures"/>.
    /// </summary>
    public sealed class AmbientPlanner
    {
        /// <summary>Building type id for cottages where townsfolk and dogs wander.</summary>
        private const string HouseTypeId = "house";

        /// <summary>Building type id for farms where hens and goats wander.</summary>
        private const string FarmTypeId = "farm";

        /// <summary>Configuration controlling figure caps.</summary>
        private readonly LifeConfig _config;

        /// <summary>Reusable output buffer to avoid allocations on repeated snapshot updates.</summary>
        private readonly List<AmbientPlacement> _result = new List<AmbientPlacement>();

        /// <summary>Creates a planner using <paramref name="config"/>.</summary>
        /// <param name="config">Life configuration; null uses <see cref="LifeConfig.Default"/>.</param>
        public AmbientPlanner(LifeConfig? config = null)
        {
            _config = config ?? LifeConfig.Default;
        }

        /// <summary>Plans ambient figures for <paramref name="city"/> capped at <paramref name="effectiveCap"/>.</summary>
        /// <param name="city">Displayed city state (never mutated).</param>
        /// <param name="content">Game content carrying the optional map and open-land rules.</param>
        /// <param name="gridWidth">Fallback grid width when <paramref name="content"/> is null.</param>
        /// <param name="gridHeight">Fallback grid height when <paramref name="content"/> is null.</param>
        /// <param name="effectiveCap">Current cap reported by <see cref="FrameBudgetGovernor"/>.</param>
        public IReadOnlyList<AmbientPlacement> Plan(CityState city, GameContent? content, int gridWidth, int gridHeight, int effectiveCap)
        {
            _result.Clear();
            int cap = Math.Min(Math.Max(0, effectiveCap), _config.MaxAmbientFigures);
            if (city == null || cap == 0)
            {
                return _result;
            }

            int width = content?.Map?.Width ?? content?.Rules.GridWidth ?? gridWidth;
            int height = content?.Map?.Height ?? content?.Rules.GridHeight ?? gridHeight;
            if (width <= 0 || height <= 0)
            {
                return _result;
            }

            int birdTarget = Math.Min(_config.MaxBirds, Math.Max(0, cap / 4 + (cap >= 2 ? 1 : 0)));
            int groundCap = cap - birdTarget;

            // 1. Townsfolk and a dog near cottages.
            for (int i = 0; i < city.Buildings.Count && _result.Count < groundCap; i++)
            {
                Building b = city.Buildings[i];
                if (!string.Equals(b.TypeId.Value, HouseTypeId, StringComparison.Ordinal))
                {
                    continue;
                }

                AmbientFigureKind villagerKind = (b.Id % 2 == 0) ? AmbientFigureKind.VillagerB : AmbientFigureKind.Villager;
                TryAddNearTile(city, content, width, height, b.X, b.Y, villagerKind, Hash(b.Id, 11));
                if (_result.Count < groundCap && b.Id % 3 == 1)
                {
                    TryAddNearTile(city, content, width, height, b.X, b.Y, AmbientFigureKind.Dog, Hash(b.Id, 23));
                }
            }

            // 2. Hens and goats near farms.
            for (int i = 0; i < city.Buildings.Count && _result.Count < groundCap; i++)
            {
                Building b = city.Buildings[i];
                if (!string.Equals(b.TypeId.Value, FarmTypeId, StringComparison.Ordinal))
                {
                    continue;
                }

                AmbientFigureKind animalKind = (b.Id % 2 == 0) ? AmbientFigureKind.Goat : AmbientFigureKind.Hen;
                TryAddNearTile(city, content, width, height, b.X, b.Y, animalKind, Hash(b.Id, 37));
                if (_result.Count < groundCap)
                {
                    AmbientFigureKind second = animalKind == AmbientFigureKind.Hen ? AmbientFigureKind.Goat : AmbientFigureKind.Hen;
                    TryAddNearTile(city, content, width, height, b.X, b.Y, second, Hash(b.Id, 53));
                }
            }

            // 3. Fallback: if city has few cottages/farms, scatter a couple of villagers/animals on open land.
            if (_result.Count == 0 && groundCap > 0)
            {
                TryAddOnOpenLand(city, content, width, height, AmbientFigureKind.Villager, 101);
                if (_result.Count < groundCap)
                {
                    TryAddOnOpenLand(city, content, width, height, AmbientFigureKind.Goat, 202);
                }
            }

            // Fill opposite quarters first. Adding another bird must never move an existing flight.
            for (int i = 0; i < birdTarget && _result.Count < cap; i++)
            {
                float centerX = width * ((i & 1) == 0 ? 0.31f : 0.65f);
                float centerZ = height * ((i & 3) is 0 or 3 ? 0.35f : 0.70f);
                _result.Add(new AmbientPlacement(AmbientFigureKind.Bird, centerX, centerZ, Hash(i + 1, 79)));
            }

            return _result;
        }

        /// <summary>Finds an open non-water tile adjacent to (<paramref name="originX"/>, <paramref name="originY"/>) and appends a placement.</summary>
        private void TryAddNearTile(
            CityState city,
            GameContent? content,
            int width,
            int height,
            int originX,
            int originY,
            AmbientFigureKind kind,
            int seed)
        {
            ReadOnlySpan<int> dx = stackalloc int[] { 0, 1, -1, 0, 0, 1, -1, 1, -1 };
            ReadOnlySpan<int> dy = stackalloc int[] { 1, 0, 0, -1, 0, 1, 1, -1, -1 };
            int start = Math.Abs(seed) % dx.Length;

            for (int attempt = 0; attempt < dx.Length; attempt++)
            {
                int idx = (start + attempt) % dx.Length;
                int tx = originX + dx[idx];
                int ty = originY + dy[idx];
                if (IsWalkableOpenTile(city, content, width, height, tx, ty))
                {
                    float jitterX = ((seed & 0xF) / 15f - 0.5f) * 0.35f;
                    float jitterZ = (((seed >> 4) & 0xF) / 15f - 0.5f) * 0.35f;
                    _result.Add(new AmbientPlacement(kind, tx + 0.5f + jitterX, ty + 0.5f + jitterZ, seed));
                    return;
                }
            }
        }

        /// <summary>Finds the first open non-water tile across the grid and appends a placement.</summary>
        private void TryAddOnOpenLand(
            CityState city,
            GameContent? content,
            int width,
            int height,
            AmbientFigureKind kind,
            int seed)
        {
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (IsWalkableOpenTile(city, content, width, height, x, y))
                    {
                        _result.Add(new AmbientPlacement(kind, x + 0.5f, y + 0.5f, seed));
                        return;
                    }
                }
            }
        }

        /// <summary>Returns true when (<paramref name="x"/>, <paramref name="y"/>) is inside the grid, open, and not water.</summary>
        private static bool IsWalkableOpenTile(CityState city, GameContent? content, int width, int height, int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height)
            {
                return false;
            }

            if (content != null)
            {
                if (!CityQueries.IsLandOpen(city, content, x, y))
                {
                    return false;
                }

                if (content.Map != null && content.Map.TerrainAt(x, y) == Terrain.Water)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Simple deterministic integer hash (never uses System.Random).</summary>
        private static int Hash(int a, int b)
        {
            unchecked
            {
                int h = a * 374761393 + b * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return h ^ (h >> 16);
            }
        }
    }
}
