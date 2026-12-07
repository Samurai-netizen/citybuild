#nullable enable
using System;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Simulation.State
{
    /// <summary>Makes new cities from the content.</summary>
    public static class CityFactory
    {
        /// <summary>
        /// Creates a new player's city as the content's starting city describes it: its era and the coins in its purse, clock 0, no buildings
        /// (so no goods: they live in buildings, CR-0008 D2), no research, the first building id 1, and a closed order board with the given
        /// seed and clock origin (M1-05).
        /// </summary>
        /// <param name="content">The game content.</param>
        /// <param name="orderSeed">The seed of the city's orders (the server derives it from the city id).</param>
        /// <param name="clockOriginUnixSec">The server's Unix second at which the city clock is 0 (its creation second).</param>
        /// <returns>The new city.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
        public static CityState CreateStarterCity(GameContent content, long orderSeed = 0, long clockOriginUnixSec = 0)
        {
            if (content is null)
            {
                throw new ArgumentNullException(nameof(content));
            }

            return new CityState(
                clock: 0,
                era: content.StartingCity.Era,
                nextBuildingId: 1,
                purse: content.StartingCity.Purse,
                buildings: Array.Empty<Building>(),
                completedResearch: Array.Empty<ResearchId>(),
                activeResearch: null,
                orders: new OrderBoard(orderSeed, clockOriginUnixSec));
        }
    }
}
