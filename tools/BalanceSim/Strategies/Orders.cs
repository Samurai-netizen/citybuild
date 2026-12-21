using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Strategies;

/// <summary>
/// Fills the highest paying feasible card first. Equal prices keep slot order with the caravan last.
/// </summary>
public static class Orders
{
    /// <summary>Fulfils every card a Trading Post can pay now; does nothing for content without orders or a closed board.</summary>
    /// <param name="turn">The turn.</param>
    public static void Fulfil(Turn turn)
    {
        ArgumentNullException.ThrowIfNull(turn);
        if (turn.Content.Orders is not { } orders || !turn.City.Orders.IsOpen)
        {
            return;
        }

        OrderBoard board = turn.City.Orders;
        var offers = board.Slots.Select((slot, index) => (Card: slot.Order, Slot: index))
            .Append((Card: board.Caravan, Slot: -1)).OrderByDescending(offer => offer.Card?.Price);
        foreach ((MerchantOrder? card, int slot) in offers)
        {
            if (card is null || PayingPost(turn, orders, card) is not { } post)
            {
                continue;
            }

            if (slot < 0)
            {
                turn.Actions.FulfilCaravan(post.Id, card);
            }
            else
            {
                turn.Actions.FulfilOrder(post.Id, slot, card);
            }
        }
    }

    /// <summary>The first finished, unpaused Trading Post by id whose store holds every good of <paramref name="order"/>, or null.</summary>
    /// <param name="turn">The turn.</param>
    /// <param name="orders">The content's orders.</param>
    /// <param name="order">The card.</param>
    /// <returns>The Trading Post, or null.</returns>
    private static Building? PayingPost(Turn turn, OrdersDefinition orders, MerchantOrder order) =>
        turn.City.Buildings
            .Where(building => building.TypeId == orders.Building && building.IsBuilt && !building.Paused)
            .OrderBy(building => building.Id)
            .FirstOrDefault(building => order.Goods.All(good => building.GetStock(good.Item) >= good.Quantity));
}
