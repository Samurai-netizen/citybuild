#nullable enable
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>
    /// What a Chronicle goal's condition reads from a city (<c>04</c> section 20, M1-04): how far the city is and how far it must get. The
    /// engine completes a goal when <see cref="Current"/> reaches <see cref="Target"/>; the snapshot shows both as the goal's progress.
    /// </summary>
    public static class ChronicleQueries
    {
        /// <summary>How far the city is towards the goal now.</summary>
        public static long Current(CityState city, GameContent content, GoalDefinition goal) => 0;

        /// <summary>How far the city must get for the goal: the condition's count.</summary>
        public static long Target(CityState city, GameContent content, GoalDefinition goal) => goal.Condition.Count;
    }
}
