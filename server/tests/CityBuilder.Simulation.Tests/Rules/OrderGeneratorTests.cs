using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// The order generator (M1-05, <c>04</c> section 21): the same seed and number always give the same order; an order asks only for goods
/// the city can make, inside its tier's amounts and markup band, from the merchant of its kind or the mixer; the tier comes from the open
/// chapter; no card repeats within the tier's order space; the caravan asks the factor times the amounts at its markup, capped at the
/// largest finished order building's store, and every second one brings the next decoration; the caravan's day starts at the content's
/// second of the real day. Fixture numbers: <see cref="ContentFixture.Orders"/>.
/// </summary>
public sealed class OrderGeneratorTests
{
    /// <summary>The fixture's goods.</summary>
    private static readonly ItemId _wood = new("wood");

    /// <summary>The fixture's goods.</summary>
    private static readonly ItemId _boards = new("boards");

    /// <summary>The fixture's orders.</summary>
    private static OrdersDefinition Orders => OrderContent.Orders!;

    /// <summary>A city with a finished depot (the order building), the order seed <paramref name="seed"/> and the research given.</summary>
    private static CityState DepotCity(long seed = 42, string[]? research = null, int chapter = 0, Building? depot = null) =>
        City(
            buildings: [depot ?? Idle(1, "depot", 0, 0)],
            completedResearch: research,
            chronicle: new ChronicleState(chapter, null, null, null, 0, 0, false),
            orders: new OrderBoard(seed, 0));

    /// <summary>The research that unlocks the workshop, which makes boards.</summary>
    private static readonly string[] _carpentry = ["carpentry"];

    /// <summary>Board orders 1..<paramref name="count"/> of a city at its clock.</summary>
    private static List<MerchantOrder> BoardOrders(CityState city, int count, GameContent? content = null) =>
        Enumerable.Range(1, count).Select(number => OrderGenerator.BoardOrder(city, content ?? OrderContent, number, city.Clock)!).ToList();

    /// <summary>The goods' reference value of an order: Σ amount × reference price.</summary>
    private static long ValueOf(MerchantOrder order) => order.Goods.Sum(good => good.Quantity * Orders.PriceOf(good.Item));

    /// <summary>A readable key of an order's card, for messages and sets.</summary>
    private static string Card(MerchantOrder order) =>
        order.Merchant.Value + ":" + string.Join(",", order.Goods.Select(good => good.Item.Value + "=" + good.Quantity)) + ":" + order.Price;

    /// <summary>Two cities with the same seed make the same orders; another seed makes others.</summary>
    [Fact]
    public void BoardOrder_SameSeedAndNumber_SameOrder()
    {
        List<MerchantOrder> first = BoardOrders(DepotCity(research: _carpentry), 50);
        List<MerchantOrder> second = BoardOrders(DepotCity(research: _carpentry), 50);
        List<MerchantOrder> other = BoardOrders(DepotCity(seed: 43, research: _carpentry), 50);

        Assert.Equal(first.Select(Card), second.Select(Card));
        Assert.NotEqual(first.Select(Card), other.Select(Card));
        Assert.All(first, order => Assert.Equal(1000, order.CreatedAt));
    }

    /// <summary>
    /// Fixed vectors of <c>04</c> section 21 (seed 42, both goods unlocked, chapter 1, clock 1000): the function itself is pinned, so a change
    /// to it can't pass unnoticed (it would change every city's orders).
    /// </summary>
    [Theory]
    [InlineData(1L, "steward:boards=14,wood=24:163")]
    [InlineData(2L, "joiner:boards=12:82")]
    [InlineData(3L, "steward:boards=14,wood=25:174")]
    [InlineData(1000L, "steward:boards=15,wood=10:131")]
    public void BoardOrder_FixedVectors_MatchTheSpec(long number, string expected)
    {
        MerchantOrder order = OrderGenerator.BoardOrder(DepotCity(research: _carpentry), OrderContent, number, 1000)!;

        Assert.Equal(expected, Card(order));
    }

    /// <summary>Before carpentry nothing makes boards: no order asks for them, so every order is the forester's wood alone.</summary>
    [Fact]
    public void BoardOrder_GoodNotUnlocked_NeverAsked()
    {
        List<MerchantOrder> orders = BoardOrders(DepotCity(), 300);

        Assert.All(orders, order => Assert.Equal("forester:wood", order.Merchant.Value + ":" + string.Join(",", order.Goods.Select(good => good.Item.Value))));
    }

    /// <summary>Every amount is inside its tier range, and the price is the goods' value times a markup inside the band, rounded down.</summary>
    [Fact]
    public void BoardOrder_ManyNumbers_AmountsAndPriceInsideTheTier()
    {
        List<MerchantOrder> orders = BoardOrders(DepotCity(research: _carpentry), 500);

        Assert.All(orders, order =>
        {
            Assert.All(order.Goods, good => Assert.True(
                good.Item == _wood ? good.Quantity is >= 10 and <= 30 : good.Quantity is >= 5 and <= 15, Card(order)));
            Assert.InRange(order.Price, ValueOf(order) * 1300 / 1000, ValueOf(order) * 1500 / 1000);
        });
    }

    /// <summary>An order of one kind names its merchant; one of two kinds is the mixer's; both shapes occur.</summary>
    [Fact]
    public void BoardOrder_KindsMixed_MixerAsksOtherwiseTheKindsMerchant()
    {
        List<MerchantOrder> orders = BoardOrders(DepotCity(research: _carpentry), 300);

        Assert.All(orders, order => Assert.Equal(
            order.Goods.Count == 2 ? "steward" : order.Goods[0].Item == _wood ? "forester" : "joiner", order.Merchant.Value));
        Assert.Contains(orders, order => order.Goods.Count == 2);
        Assert.Contains(orders, order => order.Merchant.Value == "forester");
        Assert.Contains(orders, order => order.Merchant.Value == "joiner");
    }

    /// <summary>With chapter 3 open the tier from chapter 3 applies: always two kinds, its amounts and its band.</summary>
    [Fact]
    public void BoardOrder_ChapterThreeOpen_UsesItsTier()
    {
        List<MerchantOrder> orders = BoardOrders(DepotCity(research: _carpentry, chapter: 3), 200);

        Assert.All(orders, order =>
        {
            Assert.Equal(("steward", 2), (order.Merchant.Value, order.Goods.Count));
            Assert.InRange(order.Goods.Single(good => good.Item == _wood).Quantity, 20, 40);
            Assert.InRange(order.Goods.Single(good => good.Item == _boards).Quantity, 10, 20);
            Assert.InRange(order.Price, ValueOf(order) * 1400 / 1000, ValueOf(order) * 1600 / 1000);
        });
    }

    /// <summary>
    /// No card comes back within the smallest order space of the tier (boards alone: 11 amounts × 201 markups = 2 211 numbers), so no
    /// order repeats within a day (owner, M1-05 decision 6).
    /// </summary>
    [Fact]
    public void BoardOrder_ConsecutiveNumbers_NoCardRepeatsWithinTheSmallestSpace()
    {
        List<MerchantOrder> orders = BoardOrders(DepotCity(research: _carpentry), 2211);

        List<string> repeated = orders.GroupBy(Card).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        Assert.True(repeated.Count == 0, "Repeated cards: " + string.Join("; ", repeated.Take(5)));
    }

    /// <summary>Without a finished order building there is no store to fill an order from: no order.</summary>
    [Fact]
    public void BoardOrder_OrderBuildingStillConstructing_ReturnsNull()
    {
        CityState city = DepotCity(depot: Constructing(1, "depot", 0, 0, 900, 5000));

        Assert.Null(OrderGenerator.BoardOrder(city, OrderContent, 1, 1000));
    }

    /// <summary>The caravan is the trader's, asks three times the tier's amounts and pays the value at 2 000 ‰.</summary>
    [Fact]
    public void Caravan_ManyNumbers_FactorTimesTheAmountsAtItsMarkup()
    {
        CityState city = DepotCity(research: _carpentry);

        for (long number = 1; number <= 100; number++)
        {
            MerchantOrder caravan = OrderGenerator.Caravan(city, OrderContent, number, 1000)!;
            Assert.Equal(("trader", 2), (caravan.Merchant.Value, caravan.Goods.Count));
            Assert.InRange(caravan.Goods.Single(good => good.Item == _wood).Quantity, 30, 90);
            Assert.InRange(caravan.Goods.Single(good => good.Item == _boards).Quantity, 15, 45);
            Assert.All(caravan.Goods, good => Assert.Equal(0, good.Quantity % 3));
            Assert.Equal(ValueOf(caravan) * 2, caravan.Price);
        }
    }

    /// <summary>An amount above the store limit is capped at the largest limit of a finished order building (decision 5); the price follows.</summary>
    [Fact]
    public void Caravan_AmountAboveTheStoreLimit_CappedAtTheLargestFinishedStore()
    {
        GameContent content = ContentAssert.Valid(ContentFixture.ValidWithOrders(data => ContentFixture.Level(data, "depot", 1).Storage!["wood"] = 35));
        CityState city = City(
            buildings: [Idle(1, "depot", 0, 0), Constructing(2, "depot", 2, 0, 900, 5000)],
            completedResearch: _carpentry,
            orders: new OrderBoard(42, 0));

        List<MerchantOrder> caravans = Enumerable.Range(1, 100).Select(number => OrderGenerator.Caravan(city, content, number, 1000)!).ToList();

        Assert.All(caravans, caravan => Assert.InRange(caravan.Goods.Single(good => good.Item == _wood).Quantity, 30, 35));
        Assert.Contains(caravans, caravan => caravan.Goods.Single(good => good.Item == _wood).Quantity == 35);
        Assert.All(caravans, caravan => Assert.Equal(ValueOf(caravan) * 2, caravan.Price));
    }

    /// <summary>Every second caravan brings a decoration, the flag and the lamp in turn; a board order never does.</summary>
    [Fact]
    public void Caravan_EverySecond_BringsTheDecorationsInTurn()
    {
        CityState city = DepotCity();

        string?[] decorations = Enumerable.Range(1, 6).Select(number => OrderGenerator.Caravan(city, OrderContent, number, 1000)!.Decoration?.Value).ToArray();

        Assert.Equal([null, "flag", null, "lamp", null, "flag"], decorations);
        Assert.Null(OrderGenerator.BoardOrder(city, OrderContent, 2, 1000)!.Decoration);
    }

    /// <summary>
    /// The caravan's day starts at second 3 600 of the real day: with the clock's origin at Unix second <c>origin</c>, the next start after
    /// city second <c>time</c> is the first city second past it at which <c>origin + t − 3 600</c> is a whole number of days.
    /// </summary>
    [Theory]
    [InlineData(0L, 0L, 3_600L)]
    [InlineData(0L, 3_599L, 3_600L)]
    [InlineData(0L, 3_600L, 90_000L)]
    [InlineData(100L, 0L, 3_500L)]
    [InlineData(86_400L * 20_000 + 7_200L, 0L, 82_800L)]
    [InlineData(86_400L * 20_000 + 7_200L, 82_800L, 169_200L)]
    public void NextDayStart_OriginAndTime_FirstDayStartAfterIt(long origin, long time, long expected)
    {
        Assert.Equal(expected, OrderGenerator.NextDayStart(new OrderBoard(1, origin), Orders, time));
    }
}
