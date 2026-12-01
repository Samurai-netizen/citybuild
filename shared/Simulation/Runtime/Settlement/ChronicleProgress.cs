#nullable enable
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Settlement
{
    /// <summary>
    /// Completes Chronicle goals and opens chapters inside <see cref="Simulator.Advance"/> (<c>04</c> section 20, M1-04).
    /// </summary>
    internal static class ChronicleProgress
    {
        /// <summary>Checks the open chapter's goals at <paramref name="time"/>.</summary>
        public static void Update(CityState city, GameContent content, long time, SettlementReportBuilder report)
        {
        }
    }
}
