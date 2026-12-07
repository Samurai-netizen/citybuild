#nullable enable

namespace CityBuilder.Simulation.Content.Data
{
    /// <summary>A range of whole numbers as the content file writes it (M1-05): from <see cref="Min"/> to <see cref="Max"/>, both included.</summary>
    public sealed class RangeData
    {
        /// <summary>The smallest value.</summary>
        public long? Min { get; set; }

        /// <summary>The largest value, at least <see cref="Min"/>.</summary>
        public long? Max { get; set; }
    }
}
