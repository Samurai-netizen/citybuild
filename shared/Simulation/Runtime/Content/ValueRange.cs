#nullable enable

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// A range of whole numbers from <see cref="Min"/> to <see cref="Max"/>, both included (M1-05: an order's amounts, markups and kinds). The
    /// content rules make sure that <c>Min ≤ Max</c>.
    /// </summary>
    public readonly struct ValueRange
    {
        /// <summary>Creates the range; the caller has checked that <paramref name="min"/> ≤ <paramref name="max"/> or reports it.</summary>
        /// <param name="min">The smallest value.</param>
        /// <param name="max">The largest value.</param>
        public ValueRange(long min, long max)
        {
            Min = min;
            Max = max;
        }

        /// <summary>The smallest value.</summary>
        public long Min { get; }

        /// <summary>The largest value.</summary>
        public long Max { get; }

        /// <summary>How many values the range holds: <c>Max − Min + 1</c>.</summary>
        public long Span => checked(Max - Min + 1);

        /// <summary>Whether the value lies in the range.</summary>
        /// <param name="value">The value.</param>
        /// <returns>True when <see cref="Min"/> ≤ <paramref name="value"/> ≤ <see cref="Max"/>.</returns>
        public bool Contains(long value) => value >= Min && value <= Max;
    }
}
