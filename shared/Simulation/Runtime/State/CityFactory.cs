#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;

namespace CityBuilder.Simulation.State
{
    /// <summary>Makes new cities from the content.</summary>
    public static class CityFactory
    {
        /// <summary>Restarts an existing city and reports the net inventory changes for its existing ledger.</summary>
        public static MutationResult Restart(CityState city, GameContent content, long clockOriginUnixSec)
        {
            if (city is null || content is null)
            {
                throw new ArgumentNullException(city is null ? nameof(city) : nameof(content));
            }

            var discarded = new List<ItemQuantity>();
            var granted = new List<ItemQuantity>();
            foreach (ItemQuantity before in CityQueries.Totals(city, content))
            {
                long after = before.Item == content.Currency ? content.StartingCity.Purse : 0;
                long change = after - before.Quantity;
                if (change < 0)
                {
                    discarded.Add(new ItemQuantity(before.Item, -change));
                }
                else if (change > 0)
                {
                    granted.Add(new ItemQuantity(before.Item, change));
                }
            }

            city.Restart(content.StartingCity, clockOriginUnixSec);
            return MutationResult.Applied(discarded, granted);
        }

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
