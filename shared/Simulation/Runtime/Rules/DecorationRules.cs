#nullable enable
using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// The player's decoration mutations (M1-06; <c>core-instructions/04-simulation-model.md</c> section 8, <c>22</c> → Ownership): place an owned
    /// decoration on a free tile, put a placed one away again. Both are free. A placed decoration takes its tile, produces nothing, needs no
    /// workers and never appears in rates (it is not a building). Each runs at the city's clock, after settling, like <see cref="CityRules"/>.
    /// </summary>
    public static class DecorationRules
    {
        /// <summary>Places one of the city's owned decorations on a tile: it leaves the owned ones and stands there.</summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="decoration">The decoration's content id.</param>
        /// <param name="x">The tile column.</param>
        /// <param name="y">The tile row.</param>
        /// <returns>
        /// Ok, or the first failed check: <see cref="MutationErrorCode.UnknownDecoration"/>, <see cref="MutationErrorCode.DecorationNotOwned"/>
        /// (none owned and not placed), <see cref="MutationErrorCode.BuildingLocked"/> (the founding camp is pending),
        /// <see cref="MutationErrorCode.OutOfBounds"/>, <see cref="MutationErrorCode.TerrainBlocked"/> (water,
        /// forest or rock), <see cref="MutationErrorCode.LandClosed"/>, <see cref="MutationErrorCode.TileOccupied"/> (a building, a road or a decoration).
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult PlaceDecoration(CityState city, GameContent content, DecorationId decoration, int x, int y)
        {
            RequireArguments(city, content);
            if (!content.TryGetDecoration(decoration, out _))
            {
                return MutationResult.Rejected(MutationErrorCode.UnknownDecoration);
            }

            if (!city.OwnedDecorations.ContainsKey(decoration))
            {
                return MutationResult.Rejected(MutationErrorCode.DecorationNotOwned);
            }

            if (CityQueries.IsFoundingPending(city, content))
            {
                return MutationResult.Rejected(MutationErrorCode.BuildingLocked);
            }

            if (x < 0 || y < 0 || x >= content.Rules.GridWidth || y >= content.Rules.GridHeight)
            {
                return MutationResult.Rejected(MutationErrorCode.OutOfBounds);
            }

            Terrain terrain = content.TerrainAt(x, y);
            if (terrain != Terrain.Grass && terrain != Terrain.Soil)
            {
                return MutationResult.Rejected(MutationErrorCode.TerrainBlocked);
            }

            if (!CityQueries.IsLandOpen(city, content, x, y))
            {
                return MutationResult.Rejected(MutationErrorCode.LandClosed);
            }

            if (CityQueries.TileAt(city, x, y) != TileContent.Ground)
            {
                return MutationResult.Rejected(MutationErrorCode.TileOccupied);
            }

            city.PlaceDecoration(decoration, x, y);
            return MutationResult.Ok;
        }

        /// <summary>Puts the decoration standing on a tile away: it leaves the map and is owned again, to be placed later.</summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="x">The tile column.</param>
        /// <param name="y">The tile row.</param>
        /// <returns>Ok, or <see cref="MutationErrorCode.DecorationNotFound"/> (no decoration stands there).</returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult PutAwayDecoration(CityState city, GameContent content, int x, int y)
        {
            RequireArguments(city, content);
            if (!city.TryGetDecorationAt(x, y, out _))
            {
                return MutationResult.Rejected(MutationErrorCode.DecorationNotFound);
            }

            city.PutAwayDecoration(x, y);
            return MutationResult.Ok;
        }

        /// <summary>Throws for a null city or content: a programmer error, unlike the business rules, which return a rejection.</summary>
        private static void RequireArguments(CityState city, GameContent content)
        {
            if (city is null)
            {
                throw new ArgumentNullException(nameof(city));
            }

            if (content is null)
            {
                throw new ArgumentNullException(nameof(content));
            }
        }
    }
}
