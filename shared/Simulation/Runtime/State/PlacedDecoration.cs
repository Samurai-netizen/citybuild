#nullable enable
using System;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// A decoration standing on the map (M1-06, <c>core-instructions/04-simulation-model.md</c> section 8): it takes its tile like a building,
    /// produces nothing, needs no workers and is crossed by walkers like a building (section 17). Kept by tile: one per tile. Immutable; a
    /// moved one is put away and placed again.
    /// </summary>
    public sealed class PlacedDecoration
    {
        /// <summary>Creates a placed decoration on a tile.</summary>
        /// <param name="id">The decoration's content id.</param>
        /// <param name="x">The tile column, at least 0.</param>
        /// <param name="y">The tile row, at least 0.</param>
        /// <exception cref="ArgumentException">A tile coordinate is negative.</exception>
        public PlacedDecoration(DecorationId id, int x, int y)
        {
            if (x < 0 || y < 0)
            {
                throw new ArgumentException(FormattableString.Invariant($"A decoration's tile ({x}, {y}) has no negative coordinate."));
            }

            Id = id;
            X = x;
            Y = y;
        }

        /// <summary>The decoration's content id.</summary>
        public DecorationId Id { get; }

        /// <summary>The tile column.</summary>
        public int X { get; }

        /// <summary>The tile row.</summary>
        public int Y { get; }

        /// <summary>Orders decorations by tile: column, then row (as roads, <see cref="RoadTile.CompareTiles"/>).</summary>
        internal static int CompareTiles(PlacedDecoration left, PlacedDecoration right) =>
            left.X != right.X ? left.X.CompareTo(right.X) : left.Y.CompareTo(right.Y);
    }
}
