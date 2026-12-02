#nullable enable
using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// Makes the city's merchant orders and caravans (M1-05, <c>04</c> section 21): an integer function of the city's order seed, the order's
    /// number and the city at the second it appears (open chapter, unlocked goods, store limits). No clock, no randomness: the server and
    /// every replay make the same order.
    /// </summary>
    public static class OrderGenerator
    {
        /// <summary>Board order number <paramref name="number"/> as it appears at <paramref name="time"/>; null when no good can be asked.</summary>
        /// <param name="city">The city, read only.</param>
        /// <param name="content">The game content; it has orders.</param>
        /// <param name="number">The order's number, at least 1.</param>
        /// <param name="time">The city-clock second it appears.</param>
        /// <returns>The order, or null.</returns>
        public static MerchantOrder? BoardOrder(CityState city, GameContent content, long number, long time) => throw new NotImplementedException();

        /// <summary>Caravan number <paramref name="number"/> as it arrives at <paramref name="time"/>; null when no good can be asked.</summary>
        /// <param name="city">The city, read only.</param>
        /// <param name="content">The game content; it has orders.</param>
        /// <param name="number">The caravan's number, at least 1.</param>
        /// <param name="time">The city-clock second it arrives.</param>
        /// <returns>The caravan, or null.</returns>
        public static MerchantOrder? Caravan(CityState city, GameContent content, long number, long time) => throw new NotImplementedException();

        /// <summary>The first start of a caravan day strictly after <paramref name="time"/> on the city clock (<c>04</c> section 21).</summary>
        /// <param name="board">The city's board, for its clock origin.</param>
        /// <param name="orders">The content's orders, for the day's length and start.</param>
        /// <param name="time">The city-clock second.</param>
        /// <returns>The city-clock second of the next day start.</returns>
        public static long NextDayStart(OrderBoard board, OrdersDefinition orders, long time) => throw new NotImplementedException();
    }
}
