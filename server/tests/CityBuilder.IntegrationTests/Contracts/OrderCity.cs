using CityBuilder.Application.Cities;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>
/// The city of the order command tests (M1-05) on the server's Era I content: a Trading Post with goods and an open order board, so
/// <c>fulfil-order</c> and <c>dismiss-order</c> have something to take and something to refuse.
/// </summary>
internal static class OrderCity
{
    /// <summary>The Trading Post's building id.</summary>
    public const int TradingPostId = 1;

    /// <summary>The city clock.</summary>
    public const long Clock = 1000;

    /// <summary>The coins in the purse.</summary>
    public const long Purse = 100;

    /// <summary>The refill wait of the Era I tier of chapter 1, in seconds (the content's <c>refillSeconds</c>).</summary>
    public const long RefillSeconds = 1200;

    /// <summary>
    /// The city at <see cref="Clock"/> with <see cref="Purse"/> coins: the Trading Post (id <see cref="TradingPostId"/>, finished, holding
    /// <paramref name="store"/>, by default 30 logs and 20 planks; paused when <paramref name="paused"/>) and an open board: slot 0 holds order 4
    /// (woodmonger, 20 logs, 52 coins), slot 1 is empty until 2 200, slot 2 holds order 6 (woodmonger, 10 planks, 70 coins); the next order is
    /// 7; caravan 2 is in town (river trader, 30 logs and 15 planks, 540 coins, the bench), the next arrives at 86 400. Its Chronicle has
    /// chapter 1 open, no goal completed.
    /// </summary>
    /// <param name="cityId">The city's id.</param>
    /// <param name="playerId">The player's id.</param>
    /// <param name="settledAt">The server second it was last settled at.</param>
    /// <param name="contentVersion">The content version it was settled with.</param>
    /// <param name="store">The Trading Post's goods.</param>
    /// <param name="paused">Whether the Trading Post is paused.</param>
    /// <param name="firstOrder">The number of the order in slot 0 (another player's city gets another).</param>
    /// <param name="open">
    /// Whether the board is open as above; when false it is closed and empty (seed and clock origin only), as the migration leaves a stored
    /// city, so its next advance opens it.
    /// </param>
    /// <returns>The city at state version 0.</returns>
    public static CityAggregate Create(
        Guid cityId,
        Guid playerId,
        DateTimeOffset settledAt,
        string contentVersion,
        (string Item, long Quantity)[]? store = null,
        bool paused = false,
        long firstOrder = 4,
        bool open = true)
    {
        var tradingPost = new Building(
            TradingPostId, new BuildingTypeId("trading_post"), 4, 4, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0,
            Goods(store ?? [("logs", 30), ("planks", 20)]), paused: paused);
        OrderBoard board = !open ? new OrderBoard(OrderSeedOf(cityId), settledAt.ToUnixTimeSeconds() - Clock) : new OrderBoard(
            OrderSeedOf(cityId),
            settledAt.ToUnixTimeSeconds() - Clock,
            true,
            [
                new OrderSlot(new MerchantOrder(firstOrder, new MerchantId("woodmonger"), Goods(("logs", 20)), 52, 300)),
                new OrderSlot(Clock + RefillSeconds),
                new OrderSlot(new MerchantOrder(6, new MerchantId("woodmonger"), Goods(("planks", 10)), 70, 400)),
            ],
            Math.Max(firstOrder, 6) + 1,
            new MerchantOrder(2, new MerchantId("river_trader"), Goods(("logs", 30), ("planks", 15)), 540, 350, new DecorationId("bench")),
            86_400,
            2);
        var state = new CityState(
            Clock, 1, 2, Purse, [tradingPost], [], activeResearch: null,
            chronicle: new ChronicleState(1, null, null, null, 0, 0, false), orders: board);
        return new CityAggregate(cityId, playerId, state, [], settledAt.ToUnixTimeSeconds(), 0, contentVersion);
    }

    /// <summary>Goods as the engine's pairs.</summary>
    /// <param name="goods">The goods and their quantities.</param>
    /// <returns>The pairs.</returns>
    public static KeyValuePair<ItemId, long>[] Goods(params (string Item, long Quantity)[] goods) =>
        [.. goods.Select(good => KeyValuePair.Create(new ItemId(good.Item), good.Quantity))];

    /// <summary>The city's order seed, as the server makes it.</summary>
    /// <param name="cityId">The city's id.</param>
    /// <returns>The seed.</returns>
    private static long OrderSeedOf(Guid cityId) => OrderSeed.Of(cityId);
}
