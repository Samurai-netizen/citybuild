#nullable enable
using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// The order board's player rules (<c>04</c> sections 8 and 21, M1-05): fulfilling a board order or the caravan from a Trading Post's
    /// store, and dismissing a board order.
    /// </summary>
    public static class MerchantRules
    {
        /// <summary>Fulfils the board order in a slot (red stub).</summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The Trading Post whose store gives the goods.</param>
        /// <param name="slot">The board slot, from 0.</param>
        /// <param name="orderNumber">The order's number.</param>
        /// <returns>Not yet.</returns>
        public static MutationResult FulfilOrder(CityState city, GameContent content, int buildingId, int slot, long orderNumber) =>
            throw new NotImplementedException();

        /// <summary>Fulfils the caravan in town (red stub).</summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The Trading Post whose store gives the goods.</param>
        /// <param name="caravanNumber">The caravan's number.</param>
        /// <returns>Not yet.</returns>
        public static MutationResult FulfilCaravan(CityState city, GameContent content, int buildingId, long caravanNumber) =>
            throw new NotImplementedException();

        /// <summary>Dismisses the board order in a slot (red stub).</summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="slot">The board slot, from 0.</param>
        /// <param name="orderNumber">The order's number.</param>
        /// <returns>Not yet.</returns>
        public static MutationResult DismissOrder(CityState city, GameContent content, int slot, long orderNumber) =>
            throw new NotImplementedException();
    }
}
