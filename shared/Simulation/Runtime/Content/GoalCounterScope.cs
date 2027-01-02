#nullable enable

namespace CityBuilder.Simulation.Content
{
    /// <summary>The start of the counting window for a cumulative Chronicle condition.</summary>
    public enum GoalCounterScope
    {
        /// <summary>Since the regular chapter opened, the default for production.</summary>
        Chapter,

        /// <summary>Since the city was founded.</summary>
        City,

        /// <summary>Since the Charter, for eligible epilogue counters.</summary>
        Charter,
    }
}
