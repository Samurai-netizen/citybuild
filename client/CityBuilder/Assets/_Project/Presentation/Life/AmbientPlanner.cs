#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.Life
{
    /// <summary>
    /// Deterministically plans ambient townsfolk, animals, and birds from a city snapshot and content map (M1-08 part C).
    /// Read-only over <see cref="CityState"/>; strictly capped by both the frame budget governor and <see cref="LifeConfig.MaxAmbientFigures"/>.
    /// </summary>
    public sealed class AmbientPlanner
    {
        /// <summary>Configuration controlling figure caps.</summary>
        private readonly LifeConfig _config;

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
            return Array.Empty<AmbientPlacement>();
        }
    }
}
