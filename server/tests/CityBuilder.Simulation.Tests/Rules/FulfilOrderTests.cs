using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// <c>MerchantRules.FulfilOrder</c>, <c>FulfilCaravan</c> and <c>DismissOrder</c> (<c>04</c> sections 8 and 21, M1-05) on
/// <see cref="OrderContent"/> (the depot is the order building; refill 1 200 s in chapter 1, 2 400 s from chapter 3). The board at clock
/// 1 000: slot 0 holds order 1 (forester, wood 20, 52 gold), slot 1 is empty until 2 200, slot 2 holds order 3 (steward, boards 5 and wood
/// 10, 60 gold); caravan 2 is in town (trader, boards 30 and wood 60, 540 gold, the flag) and the next is due at 3 600. A fulfil takes the
/// goods from that Trading Post's store, pays the price once (named as refunded, the ledger's gain) and counts the fulfilment; a dismiss
/// only empties the slot. A refused command changes nothing.
/// </summary>
public sealed class FulfilOrderTests
{
    /// <summary>The depot's id in every city here.</summary>
    private const int _depot = 1;

    /// <summary>Order 1: the forester's 20 wood for 52 gold.</summary>
    private static MerchantOrder First() => new(1, new MerchantId("forester"), [KeyValuePair.Create(new ItemId("wood"), 20L)], 52, 900);

    /// <summary>Order 3: the steward's 5 boards and 10 wood for 60 gold.</summary>
    private static MerchantOrder Third() =>
        new(3, new MerchantId("steward"), [KeyValuePair.Create(new ItemId("wood"), 10L), KeyValuePair.Create(new ItemId("boards"), 5L)], 60, 950);

    /// <summary>Caravan 2: the trader's 30 boards and 60 wood for 540 gold, with the flag.</summary>
    private static MerchantOrder Caravan() =>
        new(2, new MerchantId("trader"), [KeyValuePair.Create(new ItemId("wood"), 60L), KeyValuePair.Create(new ItemId("boards"), 30L)], 540, 800, new DecorationId("flag"));

    /// <summary>The open board of this class's summary.</summary>
    private static OrderBoard Board() =>
        new(7, 0, true, [new OrderSlot(First()), new OrderSlot(2200), new OrderSlot(Third())], 4, Caravan(), 3600, 2);

    /// <summary>
    /// A city at clock 1 000 with 5 gold, the board of this class's summary and the depot (id 1) holding <paramref name="store"/> (default
    /// 100 wood and 50 boards), paused when <paramref name="paused"/>; <paramref name="chapter"/> is the open chapter.
    /// </summary>
    private static CityState OrderCity((string Item, long Quantity)[]? store = null, bool paused = false, int chapter = 1, Building[]? others = null)
    {
        Building depot = new(
            _depot, new BuildingTypeId("depot"), 0, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, Pairs(store ?? [("wood", 100), ("boards", 50)]), paused: paused);
        return City(
            purse: 5,
            buildings: [depot, .. others ?? []],
            chronicle: new ChronicleState(chapter, null, null, null, 0, 0, false),
            orders: Board());
    }

    /// <summary>A readable picture of the board: each slot's order number or refill second, then the caravan and its next second.</summary>
    private static string Describe(OrderBoard board) =>
        string.Join(" | ", board.Slots.Select(slot => slot.Order is null ? "empty@" + slot.RefillAt : "#" + slot.Order.Number))
        + " | caravan " + (board.Caravan is null ? "none" : "#" + board.Caravan.Number) + " next@" + board.NextCaravanAt + " next order " + board.NextOrderNumber;

    /// <summary>The depot's stock of a good.</summary>
    private static long Stock(CityState city, string item) => city.Buildings.Single(building => building.Id == _depot).GetStock(new ItemId(item));

    /// <summary>
    /// A held order's goods leave that store, its price goes into the purse once, the slot is empty for the tier's refill wait and the
    /// fulfilled orders count one more; the next order number doesn't move.
    /// </summary>
    [Fact]
    public void FulfilOrder_GoodsInTheStore_TakesThemAndPaysThePriceOnce()
    {
        CityState city = OrderCity();

        RulesAssert.Moved(MerchantRules.FulfilOrder(city, OrderContent, _depot, 2, 3), spent: "boards=5 wood=10", refunded: "gold=60");

        Assert.Equal((90L, 45L, 65L), (Stock(city, "wood"), Stock(city, "boards"), city.Purse));
        Assert.Equal("#1 | empty@2200 | empty@2200 | caravan #2 next@3600 next order 4", Describe(city.Orders));
        Assert.Equal((1L, 0L), (city.Chronicle.OrdersFulfilled, city.Chronicle.CaravansFulfilled));
    }

    /// <summary>The refill wait is the tier of the open chapter's: from chapter 3, 2 400 s.</summary>
    [Fact]
    public void FulfilOrder_ChapterThreeOpen_RefillsAfterItsTiersWait()
    {
        CityState city = OrderCity(chapter: 3);

        RulesAssert.Ok(MerchantRules.FulfilOrder(city, OrderContent, _depot, 0, 1));

        Assert.Equal(3400, city.Orders.Slots[0].RefillAt);
    }

    /// <summary>The emptied slot refills at its second with the next order number, due slots in slot order (the board in <c>Advance</c>, part A).</summary>
    [Fact]
    public void FulfilOrder_ThenTheWait_SlotRefillsWithTheNextNumber()
    {
        CityState city = OrderCity();
        RulesAssert.Ok(MerchantRules.FulfilOrder(city, OrderContent, _depot, 0, 1));

        Simulator.Advance(city, OrderContent, 1200);

        Assert.Equal("#4 | #5 | #3 | caravan #2 next@3600 next order 6", Describe(city.Orders));
    }

    /// <summary>A replayed fulfil finds the order gone: it pays once (the receipt stops a retry earlier, this is the rule's own guard).</summary>
    [Fact]
    public void FulfilOrder_Twice_SecondIsRefused()
    {
        CityState city = OrderCity();
        RulesAssert.Ok(MerchantRules.FulfilOrder(city, OrderContent, _depot, 0, 1));

        RulesAssert.Rejected(MutationErrorCode.OrderNotFound, city, state => MerchantRules.FulfilOrder(state, OrderContent, _depot, 0, 1));
        Assert.Equal((57L, 1L), (city.Purse, city.Chronicle.OrdersFulfilled));
    }

    /// <summary>An empty slot, a slot outside the board, or a slot that holds another number: the order is not there.</summary>
    [Theory]
    [InlineData(1, 2L)]
    [InlineData(3, 1L)]
    [InlineData(-1, 1L)]
    [InlineData(0, 3L)]
    [InlineData(0, 0L)]
    public void FulfilOrder_NoSuchOrder_RefusedOrderNotFound(int slot, long number) =>
        RulesAssert.Rejected(MutationErrorCode.OrderNotFound, OrderCity(), city => MerchantRules.FulfilOrder(city, OrderContent, _depot, slot, number));

    /// <summary>Content without merchant orders has no board: every order is not found.</summary>
    [Fact]
    public void FulfilOrder_ContentWithoutOrders_RefusedOrderNotFound() =>
        RulesAssert.Rejected(MutationErrorCode.OrderNotFound, OrderCity(), city => MerchantRules.FulfilOrder(city, ChronicleContent, _depot, 0, 1));

    /// <summary>One good short, or missing from the store: refused, and nothing is taken.</summary>
    [Theory]
    [InlineData(9L, 50L)]
    [InlineData(100L, 4L)]
    [InlineData(100L, 0L)]
    public void FulfilOrder_GoodsShort_RefusedOrderGoodsShort(long wood, long boards) =>
        RulesAssert.Rejected(
            MutationErrorCode.OrderGoodsShort,
            OrderCity(store: [("wood", wood), ("boards", boards)]),
            city => MerchantRules.FulfilOrder(city, OrderContent, _depot, 2, 3));

    /// <summary>Pausing ordinary production leaves funded orders available for manual fulfilment.</summary>
    [Fact]
    public void FulfilOrder_TradingPostPaused_TakesStockAndPays()
    {
        CityState city = OrderCity(paused: true);

        RulesAssert.Moved(MerchantRules.FulfilOrder(city, OrderContent, _depot, 2, 3), spent: "boards=5 wood=10", refunded: "gold=60");
        Assert.True(city.Buildings.Single().Paused);
        Assert.Equal(65, city.Purse);
    }

    /// <summary>
    /// The building must be a finished order building of the city: an unknown id, another type (the workshop, 2), a depot under construction
    /// (3) or one waiting in the builder queue (4) is refused, and its store is never read.
    /// </summary>
    [Theory]
    [InlineData(99)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void FulfilOrder_NotAFinishedTradingPost_RefusedOrderBuildingMissing(int buildingId)
    {
        Building[] others =
        [
            Idle(2, "workshop", 3, 0, store: [("wood", 100), ("boards", 50)]),
            Constructing(3, "depot", 6, 0, 900, 5000),
            Queued(4, "depot", 9, 0, 1),
        ];

        RulesAssert.Rejected(
            MutationErrorCode.OrderBuildingMissing, OrderCity(others: others), city => MerchantRules.FulfilOrder(city, OrderContent, buildingId, 0, 1));
    }

    /// <summary>The order is checked before the building: a missing order is not found even at an unknown building.</summary>
    [Fact]
    public void FulfilOrder_NoOrderAndNoBuilding_RefusedOrderNotFound() =>
        RulesAssert.Rejected(MutationErrorCode.OrderNotFound, OrderCity(), city => MerchantRules.FulfilOrder(city, OrderContent, 99, 1, 2));

    /// <summary>
    /// The caravan's goods leave the store, its price goes into the purse, its decoration into the owned decorations, the caravans fulfilled
    /// count one more, and the next caravan still arrives at its day start.
    /// </summary>
    [Fact]
    public void FulfilCaravan_InTown_PaysCountsAndGivesItsDecoration()
    {
        CityState city = OrderCity();

        RulesAssert.Moved(MerchantRules.FulfilCaravan(city, OrderContent, _depot, 2), spent: "boards=30 wood=60", refunded: "gold=540");

        Assert.Equal((40L, 20L, 545L), (Stock(city, "wood"), Stock(city, "boards"), city.Purse));
        Assert.Equal("#1 | empty@2200 | #3 | caravan none next@3600 next order 4", Describe(city.Orders));
        Assert.Equal((0L, 1L), (city.Chronicle.OrdersFulfilled, city.Chronicle.CaravansFulfilled));
        Assert.Equal([("flag", 1L)], city.OwnedDecorations.Select(pair => (pair.Key.Value, pair.Value)));
    }

    /// <summary>Another caravan's number, or the caravan fulfilled already: not found.</summary>
    [Fact]
    public void FulfilCaravan_OtherNumberOrGone_RefusedOrderNotFound()
    {
        CityState city = OrderCity();
        RulesAssert.Rejected(MutationErrorCode.OrderNotFound, city, state => MerchantRules.FulfilCaravan(state, OrderContent, _depot, 1));
        RulesAssert.Ok(MerchantRules.FulfilCaravan(city, OrderContent, _depot, 2));

        RulesAssert.Rejected(MutationErrorCode.OrderNotFound, city, state => MerchantRules.FulfilCaravan(state, OrderContent, _depot, 2));
    }

    /// <summary>The caravan asks more than the store holds: refused.</summary>
    [Fact]
    public void FulfilCaravan_GoodsShort_RefusedOrderGoodsShort() =>
        RulesAssert.Rejected(
            MutationErrorCode.OrderGoodsShort, OrderCity(store: [("wood", 59), ("boards", 50)]), city => MerchantRules.FulfilCaravan(city, OrderContent, _depot, 2));

    /// <summary>Pausing ordinary production leaves the caravan available for manual fulfilment.</summary>
    [Fact]
    public void FulfilCaravan_TradingPostPaused_TakesStockAndPays()
    {
        CityState city = OrderCity(paused: true);

        RulesAssert.Moved(MerchantRules.FulfilCaravan(city, OrderContent, _depot, 2), spent: "boards=30 wood=60", refunded: "gold=540");
        Assert.True(city.Buildings.Single().Paused);
        Assert.Equal(545, city.Purse);
    }

    /// <summary>A dismissed order frees its slot for the refill wait; nothing is paid or counted, no goods move.</summary>
    [Fact]
    public void DismissOrder_HeldOrder_EmptiesTheSlotForTheWait()
    {
        CityState city = OrderCity();

        RulesAssert.Moved(MerchantRules.DismissOrder(city, OrderContent, 0, 1), spent: "", refunded: "");

        Assert.Equal("empty@2200 | empty@2200 | #3 | caravan #2 next@3600 next order 4", Describe(city.Orders));
        Assert.Equal((5L, 0L, 100L), (city.Purse, city.Chronicle.OrdersFulfilled, Stock(city, "wood")));
    }

    /// <summary>A dismiss works on a paused Trading Post too: it needs no building.</summary>
    [Fact]
    public void DismissOrder_TradingPostPaused_IsApplied()
    {
        CityState city = OrderCity(paused: true);

        RulesAssert.Ok(MerchantRules.DismissOrder(city, OrderContent, 2, 3));

        Assert.Equal(2200, city.Orders.Slots[2].RefillAt);
    }

    /// <summary>An empty slot, a slot outside the board, another number, or content without orders: nothing to dismiss.</summary>
    [Theory]
    [InlineData(1, 2L, true)]
    [InlineData(3, 1L, true)]
    [InlineData(-1, 1L, true)]
    [InlineData(0, 3L, true)]
    [InlineData(0, 1L, false)]
    public void DismissOrder_NoSuchOrder_RefusedOrderNotFound(int slot, long number, bool withOrders) =>
        RulesAssert.Rejected(
            MutationErrorCode.OrderNotFound, OrderCity(), city => MerchantRules.DismissOrder(city, withOrders ? OrderContent : ChronicleContent, slot, number));

    /// <summary>A fulfilled order counts toward the Chronicle: the next settlement completes the order goal (chapter 3's <c>g_order</c>) at its first second.</summary>
    [Fact]
    public void FulfilOrder_OrderGoalOpen_NextSettlementCompletesIt()
    {
        CityState city = OrderCity(chapter: 3);
        RulesAssert.Ok(MerchantRules.FulfilOrder(city, OrderContent, _depot, 0, 1));

        Simulator.Advance(city, OrderContent, 10);

        Assert.True(city.Chronicle.TryGetGoal(new GoalId("g_order"), out GoalRecord? record));
        Assert.Equal(1000, record.CompletedAt);
    }
}
