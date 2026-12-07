using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Strategies;

/// <summary>
/// Merchant orders, the same for every strategy (M1-05, docs/modules/BalanceSim.md → Strategies): at the end of each decision step every board
/// card, in slot order, then the caravan, is fulfilled from the first finished, unpaused Trading Post (by id) whose store holds all its goods.
/// A card no store can pay waits; nothing is dismissed and no goods are carried for an order (the tuning of M1-15 may add that).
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

        for (int slot = 0; slot < turn.City.Orders.Slots.Count; slot++)
        {
            if (turn.City.Orders.Slots[slot].Order is { } order && PayingPost(turn, orders, order) is { } post)
            {
                turn.Actions.FulfilOrder(post.Id, slot, order);
            }
        }

        if (turn.City.Orders.Caravan is { } caravan && PayingPost(turn, orders, caravan) is { } caravanPost)
        {
            turn.Actions.FulfilCaravan(caravanPost.Id, caravan);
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
