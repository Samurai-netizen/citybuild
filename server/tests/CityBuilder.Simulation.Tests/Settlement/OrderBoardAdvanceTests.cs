using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Settlement;

/// <summary>
/// The order board inside <see cref="Simulator.Advance"/> (M1-05, <c>04</c> section 21): it opens at the second the first order building is
/// finished, filling every slot and bringing the first caravan; an emptied slot refills at its exact second, also in an absence and
/// however the time is split; a caravan arrives at every start of a caravan day and replaces the one in town without any penalty.
/// Fixture numbers: <see cref="Content.ContentFixture.Orders"/> (3 slots, day start 3 600, refill 1 200 s in chapter 1).
/// </summary>
public sealed class OrderBoardAdvanceTests
{
    /// <summary>The seed every city here uses.</summary>
    private const long _seed = 7;

    /// <summary>A city whose depot (the order building) finishes at 5 000, with a closed board.</summary>
    private static CityState BuildingDepotCity() =>
        City(buildings: [Constructing(1, "depot", 0, 0, 900, 5000)], orders: new OrderBoard(_seed, 0));

    /// <summary>An open board at clock 1 000: slot 0 holds order 1, slot 1 is empty until <paramref name="refillAt"/>, slot 2 holds order 2; the caravan is due at 3 600.</summary>
    private static CityState OpenBoardCity(long refillAt)
    {
        CityState template = City(buildings: [Idle(1, "depot", 0, 0)], orders: new OrderBoard(_seed, 0));
        MerchantOrder first = OrderGenerator.BoardOrder(template, OrderContent, 1, 1000)!;
        MerchantOrder second = OrderGenerator.BoardOrder(template, OrderContent, 2, 1000)!;
        var board = new OrderBoard(_seed, 0, true, [new OrderSlot(first), new OrderSlot(refillAt), new OrderSlot(second)], 3, null, 3600, 0);
        return City(buildings: [Idle(1, "depot", 0, 0)], orders: board);
    }

    /// <summary>A readable picture of a board: each slot's order number and second or its refill second, then the caravan.</summary>
    private static string Describe(OrderBoard board) =>
        string.Join(" | ", board.Slots.Select(slot => slot.Order is null ? "empty@" + slot.RefillAt : "#" + slot.Order.Number + "@" + slot.Order.CreatedAt))
        + " | caravan " + (board.Caravan is null ? "none" : "#" + board.Caravan.Number + "@" + board.Caravan.CreatedAt) + " next@" + board.NextCaravanAt
        + " next order " + board.NextOrderNumber;

    /// <summary>Content without orders never opens a board, even with a finished depot.</summary>
    [Fact]
    public void Advance_ContentWithoutOrders_BoardStaysClosed()
    {
        CityState city = City(buildings: [Idle(1, "depot", 0, 0)]);

        Simulator.Advance(city, ChronicleContent, 10_000);

        Assert.False(city.Orders.IsOpen);
        Assert.Empty(city.Orders.Slots);
    }

    /// <summary>A depot still under construction doesn't open the board.</summary>
    [Fact]
    public void Advance_OrderBuildingStillConstructing_BoardStaysClosed()
    {
        CityState city = BuildingDepotCity();

        Simulator.Advance(city, OrderContent, 3000);

        Assert.False(city.Orders.IsOpen);
        Assert.Null(city.Orders.NextDueAt());
    }

    /// <summary>
    /// The depot finishes at 5 000 during an absence: the board opens at that second with orders 1–3 and caravan 1, and the next caravan is
    /// due at the next day start (3 600 + 86 400).
    /// </summary>
    [Fact]
    public void Advance_OrderBuildingFinishesDuringAnAbsence_OpensAtThatSecond()
    {
        CityState city = BuildingDepotCity();

        Simulator.Advance(city, OrderContent, 20_000, absentFrom: 1000);

        Assert.Equal("#1@5000 | #2@5000 | #3@5000 | caravan #1@5000 next@90000 next order 4", Describe(city.Orders));
        Assert.Equal(1, city.Orders.CaravansArrived);
    }

    /// <summary>The orders that appear are the generator's for their numbers, at their second.</summary>
    [Fact]
    public void Advance_BoardOpens_OrdersAreTheGeneratorsForTheirNumbers()
    {
        CityState city = BuildingDepotCity();

        Simulator.Advance(city, OrderContent, 4000);

        CityState reference = City(buildings: [Idle(1, "depot", 0, 0)], orders: new OrderBoard(_seed, 0));
        for (int slot = 0; slot < 3; slot++)
        {
            MerchantOrder expected = OrderGenerator.BoardOrder(reference, OrderContent, slot + 1, 5000)!;
            Assert.True(expected.SameCardAs(city.Orders.Slots[slot].Order!), "slot " + slot);
        }
    }

    /// <summary>An empty slot refills at exactly its second, in an absence, with the next order number.</summary>
    [Fact]
    public void Advance_EmptySlot_RefillsAtItsSecond()
    {
        CityState city = OpenBoardCity(refillAt: 2500);

        Simulator.Advance(city, OrderContent, 2000, absentFrom: 1000);

        Assert.Equal("#1@1000 | #3@2500 | #2@1000 | caravan none next@3600 next order 4", Describe(city.Orders));
    }

    /// <summary>Before its second the slot stays empty.</summary>
    [Fact]
    public void Advance_EmptySlotBeforeItsSecond_StaysEmpty()
    {
        CityState city = OpenBoardCity(refillAt: 2500);

        Simulator.Advance(city, OrderContent, 1499);

        Assert.Null(city.Orders.Slots[1].Order);
        Assert.Equal(2500, city.Orders.Slots[1].RefillAt);
    }

    /// <summary>One advance or many give the same board: the same orders at the same seconds (split invariance, <c>04</c> §10 invariant 2).</summary>
    [Theory]
    [InlineData(new long[] { 200_000 })]
    [InlineData(new long[] { 1499, 1, 1, 2099, 196_400 })]
    [InlineData(new long[] { 2600, 86_400, 86_400, 24_600 })]
    public void Advance_TimeSplitAnyWay_SameBoard(long[] pieces)
    {
        CityState whole = OpenBoardCity(refillAt: 2500);
        Simulator.Advance(whole, OrderContent, 200_000, absentFrom: 1000);
        CityState split = OpenBoardCity(refillAt: 2500);

        foreach (long piece in pieces)
        {
            Simulator.Advance(split, OrderContent, piece, absentFrom: 1000);
        }

        Assert.Equal(Describe(whole.Orders), Describe(split.Orders));
        Assert.True(whole.Orders.Caravan!.SameCardAs(split.Orders.Caravan!));
    }

    /// <summary>
    /// A caravan arrives at every day start and replaces the one in town, fulfilled or not, without any penalty: from clock 1 000 over
    /// 200 000 s the caravans of 3 600, 90 000 and 176 400 arrive, the purse is untouched and the next is due at 262 800.
    /// </summary>
    [Fact]
    public void Advance_DayStarts_EachBringsACaravanThatReplacesTheLast()
    {
        CityState city = OpenBoardCity(refillAt: 2500);

        Simulator.Advance(city, OrderContent, 200_000);

        Assert.Equal((3L, 3L, 176_400L, 262_800L, 0L), (city.Orders.CaravansArrived, city.Orders.Caravan!.Number, city.Orders.Caravan.CreatedAt, city.Orders.NextCaravanAt!.Value, city.Purse));
    }

    /// <summary>A board due before the city's clock is not a valid city: the advance refuses it and changes nothing.</summary>
    [Fact]
    public void Advance_SlotDueBeforeTheClock_Throws()
    {
        CityState city = OpenBoardCity(refillAt: 900);

        Assert.Throws<InvalidOperationException>(() => Simulator.Advance(city, OrderContent, 10));
    }
}
