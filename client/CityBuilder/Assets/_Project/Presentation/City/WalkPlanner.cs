#nullable enable

using System;
using System.Collections.Generic;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Map;
using CityBuilder.Simulation.State;

namespace CityBuilder.Client.Presentation.City
{
    /// <summary>
    /// Plans the walks the map shows (CR-0008-T2 part D): the path between two buildings by the shared engine's path rule
    /// (<see cref="PathFinder"/>, <c>04</c> section 17), the seconds it takes with the city's walk bonus, and each step's share of the time
    /// (half of the tile left plus half of the tile entered, as the engine counts it). Display only. <see cref="Load"/> reads the map once per
    /// city; a path is planned only when a walker starts a new walk, so the cost is not paid every second.
    /// </summary>
    public sealed class WalkPlanner
    {
        /// <summary>The game content: grid size, ground and crossing times and road levels.</summary>
        private readonly GameContent _content;

        /// <summary>The engine's path finder.</summary>
        private readonly PathFinder _finder;

        /// <summary>The walk bonus of the loaded city, in permille.</summary>
        private int _bonusPermille;

        /// <summary>Whether <see cref="Load"/> ran.</summary>
        private bool _loaded;

        /// <summary>Creates a planner for the content's grid.</summary>
        /// <param name="content">The game content.</param>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
        public WalkPlanner(GameContent content)
        {
            _content = content ?? throw new ArgumentNullException(nameof(content));
            _finder = new PathFinder(content);
        }

        /// <summary>Reads the city's map (buildings and roads) and its walk bonus; call it before planning when the map may have changed.</summary>
        /// <param name="city">The city; it is only read.</param>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> is null.</exception>
        public void Load(CityState city)
        {
            if (city == null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            _finder.Load(city);
            _bonusPermille = CityQueries.WalkBonusPermille(city, _content);
            _loaded = true;
        }

        /// <summary>The seconds the best walk between two buildings takes, as the engine counts it (at least 1).</summary>
        /// <param name="from">Where the walk starts.</param>
        /// <param name="to">Where it ends.</param>
        /// <returns>The seconds.</returns>
        /// <exception cref="InvalidOperationException"><see cref="Load"/> was not called.</exception>
        public long Seconds(Building from, Building to)
        {
            EnsureLoaded();
            return _finder.Measure(from.X, from.Y, to.X, to.Y).Seconds(_bonusPermille);
        }

        /// <summary>The best path with each step's share of the time. Hold at the departure if the current map has lost the path.</summary>
        /// <param name="from">Where the walk starts.</param>
        /// <param name="to">Where it ends.</param>
        /// <returns>The path.</returns>
        /// <exception cref="InvalidOperationException"><see cref="Load"/> was not called.</exception>
        public WalkPath Path(Building from, Building to)
        {
            EnsureLoaded();
            IReadOnlyList<(int X, int Y)>? tiles = _finder.RouteWithStepTimes(from.X, from.Y, to.X, to.Y, out long[] weights);
            return tiles == null ? WalkPath.Standing(from.X, from.Y) : new WalkPath(tiles, weights);
        }

        /// <summary>Throws when no map was loaded.</summary>
        private void EnsureLoaded()
        {
            if (!_loaded)
            {
                throw new InvalidOperationException("Load a city before planning walks.");
            }
        }
    }
}
