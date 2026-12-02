#nullable enable
using System;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.Simulation.Rules
{
    /// <summary>
    /// The order board's player rules (<c>04</c> sections 8 and 21, M1-05): fulfilling a board order or the caravan from one Trading Post's
    /// store, and dismissing a board order. An order is named by its slot (or as the caravan) and its number, so a command sent for an order
    /// that has since been fulfilled, dismissed or replaced finds nothing and changes nothing.
    /// </summary>
    public static class MerchantRules
    {
        /// <summary>
        /// Fulfils the board order in <paramref name="slot"/>: its goods leave the store of the Trading Post <paramref name="buildingId"/>, its
        /// price goes into the purse once, the slot stays empty for the refill wait of the open chapter's tier, and the Chronicle counts one
        /// more order fulfilled. The price is named as refunded currency, so the ledger writes it as a gain; the goods are named as spent.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The Trading Post whose store gives the goods.</param>
        /// <param name="slot">The board slot, from 0.</param>
        /// <param name="orderNumber">The order's number, as the board shows it.</param>
        /// <returns>
        /// Ok with the goods as spent and the price as refunded, or the first failed check: <see cref="MutationErrorCode.OrderNotFound"/>,
        /// <see cref="MutationErrorCode.OrderBuildingMissing"/>, <see cref="MutationErrorCode.OrderBuildingPaused"/>,
        /// <see cref="MutationErrorCode.OrderGoodsShort"/>.
        /// </returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult FulfilOrder(CityState city, GameContent content, int buildingId, int slot, long orderNumber)
        {
            Require(city, content);
            MerchantOrder? order = BoardOrder(city, content, slot, orderNumber);
            if (order is null)
            {
                return MutationResult.Rejected(MutationErrorCode.OrderNotFound);
            }

            MutationErrorCode? refusal = CheckTradingPost(city, content.Orders!, buildingId, order, out Building? tradingPost);
            if (refusal.HasValue)
            {
                return MutationResult.Rejected(refusal.Value);
            }

            tradingPost!.TakeFromStore(order.Goods);
            city.AddToPurse(order.Price);
            city.Orders.Empty(slot, checked(city.Clock + content.Orders!.TierFor(city.Chronicle.OpenChapter).RefillSeconds));
            city.Chronicle.CountOrderFulfilled();
            return MutationResult.Applied(order.Goods, Costs.AsSpent(content, order.Price));
        }

        /// <summary>
        /// Fulfils the caravan in town: its goods leave the store of the Trading Post <paramref name="buildingId"/>, its price goes into the
        /// purse once, its decoration (if it brings one) into the owned decorations, the caravan leaves, and the Chronicle counts one more
        /// caravan fulfilled. The next caravan still arrives at its day start.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="buildingId">The Trading Post whose store gives the goods.</param>
        /// <param name="caravanNumber">The caravan's number, as the board shows it.</param>
        /// <returns>As <see cref="FulfilOrder"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult FulfilCaravan(CityState city, GameContent content, int buildingId, long caravanNumber)
        {
            Require(city, content);
            MerchantOrder? caravan = city.Orders.Caravan;
            if (content.Orders is null || caravan is null || caravan.Number != caravanNumber)
            {
                return MutationResult.Rejected(MutationErrorCode.OrderNotFound);
            }

            MutationErrorCode? refusal = CheckTradingPost(city, content.Orders, buildingId, caravan, out Building? tradingPost);
            if (refusal.HasValue)
            {
                return MutationResult.Rejected(refusal.Value);
            }

            tradingPost!.TakeFromStore(caravan.Goods);
            city.AddToPurse(caravan.Price);
            if (caravan.Decoration.HasValue)
            {
                city.AddDecoration(caravan.Decoration.Value);
            }

            city.Orders.ClearCaravan();
            city.Chronicle.CountCaravanFulfilled();
            return MutationResult.Applied(caravan.Goods, Costs.AsSpent(content, caravan.Price));
        }

        /// <summary>
        /// Dismisses the board order in <paramref name="slot"/>: the slot stays empty for the refill wait of the open chapter's tier. Nothing is
        /// paid, counted or moved, and no building is needed. The caravan can't be dismissed: it leaves by itself at the next day start.
        /// </summary>
        /// <param name="city">The city, settled to now.</param>
        /// <param name="content">The game content.</param>
        /// <param name="slot">The board slot, from 0.</param>
        /// <param name="orderNumber">The order's number, as the board shows it.</param>
        /// <returns>Ok, or <see cref="MutationErrorCode.OrderNotFound"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="city"/> or <paramref name="content"/> is null.</exception>
        public static MutationResult DismissOrder(CityState city, GameContent content, int slot, long orderNumber)
        {
            Require(city, content);
            if (BoardOrder(city, content, slot, orderNumber) is null)
            {
                return MutationResult.Rejected(MutationErrorCode.OrderNotFound);
            }

            city.Orders.Empty(slot, checked(city.Clock + content.Orders!.TierFor(city.Chronicle.OpenChapter).RefillSeconds));
            return MutationResult.Ok;
        }

        /// <summary>Throws for a null city or content (a programming error, not a business rule).</summary>
        private static void Require(CityState city, GameContent content)
        {
            if (city is null || content is null)
            {
                throw new ArgumentNullException(city is null ? nameof(city) : nameof(content));
            }
        }

        /// <summary>The order in the slot when it has that number and the content has orders; otherwise null.</summary>
        private static MerchantOrder? BoardOrder(CityState city, GameContent content, int slot, long orderNumber)
        {
            if (content.Orders is null || slot < 0 || slot >= city.Orders.Slots.Count)
            {
                return null;
            }

            MerchantOrder? order = city.Orders.Slots[slot].Order;
            return order is not null && order.Number == orderNumber ? order : null;
        }

        /// <summary>
        /// The building is a finished order building of the city, not paused, whose store holds every good of the order; the first failed
        /// check's code, or null with the building.
        /// </summary>
        private static MutationErrorCode? CheckTradingPost(CityState city, OrdersDefinition orders, int buildingId, MerchantOrder order, out Building? tradingPost)
        {
            tradingPost = null;
            if (!city.TryGetBuilding(buildingId, out Building? building) || building.TypeId != orders.Building || !building.IsBuilt)
            {
                return MutationErrorCode.OrderBuildingMissing;
            }

            if (building.Paused)
            {
                return MutationErrorCode.OrderBuildingPaused;
            }

            for (int index = 0; index < order.Goods.Count; index++)
            {
                if (building.GetStock(order.Goods[index].Item) < order.Goods[index].Quantity)
                {
                    return MutationErrorCode.OrderGoodsShort;
                }
            }

            tradingPost = building;
            return null;
        }
    }
}
