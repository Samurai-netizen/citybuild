#nullable enable
using System;

namespace CityBuilder.Simulation.State
{
    /// <summary>A tile in the discovery queue or in the city's discovered land.</summary>
    public readonly struct SurveyTile : IEquatable<SurveyTile>
    {
        /// <summary>Creates a tile with the given column and row.</summary>
        public SurveyTile(int x, int y)
        {
            X = x;
            Y = y;
        }

        /// <summary>The tile column.</summary>
        public int X { get; }

        /// <summary>The tile row.</summary>
        public int Y { get; }

        /// <inheritdoc />
        public bool Equals(SurveyTile other) => X == other.X && Y == other.Y;

        /// <inheritdoc />
        public override bool Equals(object? obj) => obj is SurveyTile other && Equals(other);

        /// <inheritdoc />
        public override int GetHashCode() => unchecked((X * 397) ^ Y);

        /// <summary>Whether two coordinates identify the same tile.</summary>
        public static bool operator ==(SurveyTile left, SurveyTile right) => left.Equals(right);

        /// <summary>Whether two coordinates identify different tiles.</summary>
        public static bool operator !=(SurveyTile left, SurveyTile right) => !left.Equals(right);
    }
}
