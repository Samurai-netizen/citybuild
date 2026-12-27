using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>
/// The Era I merchant orders (M1-05, <c>server/content/era1-content.json</c> → <c>orders</c>) against <c>29</c> → Merchant orders and the
/// caravan and the owner's answers (build log M1-05, decisions 2–7): the merchants of <c>32</c>, a tier per row of the table, and for
/// each tier, with every good unlocked and a level-1 Trading Post, a day's worth of orders at the fastest possible pace (every slot
/// fulfilled the second it fills) has no repeated card, every amount inside its range and the store, every price inside the band, and
/// one, two and three kinds where the tier allows them.
/// </summary>
public sealed class Era1OrdersTests
{
    /// <summary>The content under test.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>The Era I goods in the order of <c>28</c>'s reference prices.</summary>
    private static readonly string[] _goods = ["logs", "planks", "stone", "cut_stone", "grain", "flour", "bread"];

    /// <summary>The orders of the content.</summary>
    private static OrdersDefinition Orders => _content.Orders!;

    /// <summary>A city with every research done, a level-1 Trading Post and chapter <paramref name="chapter"/> open.</summary>
    private static CityState City(int chapter) =>
        State.CityFixture.City(
            buildings: [Idle(1, "trading_post", 2, 2)],
            completedResearch: _content.Research.Select(node => node.Id.Value).ToArray(),
            chronicle: new ChronicleState(chapter, null, null, null, 0, 0, false),
            orders: new OrderBoard(20_261_202, 0));

    /// <summary>A readable key of an order's card.</summary>
    private static string Card(MerchantOrder order) =>
        order.Merchant.Value + ":" + string.Join(",", order.Goods.Select(good => good.Item.Value + "=" + good.Quantity)) + ":" + order.Price;

    /// <summary>The section has the merchants of <c>32</c>, the four tiers of the table, the reference prices of <c>28</c> and the caravan of <c>29</c>.</summary>
    [Fact]
    public void Load_Era1Orders_HaveTheValuesOf29()
    {
        Assert.Equal(("trading_post", 3, 86_400L), (Orders.Building.Value, Orders.Slots, Orders.DaySeconds));
        Assert.Equal(
            ["woodmonger", "stone_dealer", "miller_buyer", "baker_buyer", "quartermaster", "river_trader"],
            Orders.Merchants.Select(merchant => merchant.Id.Value));
        Assert.Equal([1, 3, 4, 5], Orders.Tiers.Select(tier => tier.FromChapter));
        Assert.Equal([1200L, 1200L, 1200L, 1200L], Orders.Tiers.Select(tier => tier.RefillSeconds));
        Assert.Equal([2L, 5L, 3L, 9L, 2L, 5L, 8L], _goods.Select(id => Orders.PriceOf(new ItemId(id))));
        Assert.Equal(("river_trader", 3L, 2000, 3), (Orders.Caravan.Merchant.Value, Orders.Caravan.AmountFactor, Orders.Caravan.MarkupPermille, Orders.Caravan.DecorationEvery));
        Assert.Equal(["bench", "flower_bed", "hay_cart"], Orders.Caravan.Decorations.Select(decoration => decoration.Value));
    }

    /// <summary>A new wood order asks for at most 30 logs in every chapter.</summary>
    [Fact]
    public void Load_Era1OrderTiers_CapLogsBelowTheSmallStoreLimit()
    {
        foreach (OrderTierDefinition tier in Orders.Tiers)
        {
            Assert.True(tier.TryGetAmount(new ItemId("logs"), out ValueRange logs));
            Assert.Equal(30, logs.Max);
        }
    }

    /// <summary>
    /// A day at the fastest pace: <c>slots × (86 400 / refill + 1)</c> consecutive orders of the chapter's tier have no repeated card,
    /// stay inside each good's range and the Trading Post's store, and pay inside the tier's band.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void BoardOrder_ADayAtTheFastestPace_NoRepeatAndInsideTheTier(int chapter)
    {
        CityState city = City(chapter);
        OrderTierDefinition tier = Orders.TierFor(chapter);
        long perDay = Orders.Slots * ((Orders.DaySeconds / tier.RefillSeconds) + 1);

        List<MerchantOrder> orders = Enumerable.Range(1, (int)perDay).Select(number => OrderGenerator.BoardOrder(city, _content, number, 1000)!).ToList();

        List<string> repeated = orders.GroupBy(Card).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        Assert.True(repeated.Count == 0, "Repeated cards: " + string.Join("; ", repeated.Take(5)));
        Assert.All(orders, order =>
        {
            long value = order.Goods.Sum(good => good.Quantity * Orders.PriceOf(good.Item));
            Assert.InRange(order.Price, value * tier.MarkupPermille.Min / 1000, value * tier.MarkupPermille.Max / 1000);
            Assert.All(order.Goods, good =>
            {
                Assert.True(tier.TryGetAmount(good.Item, out ValueRange range), Card(order));
                Assert.True(range.Contains(good.Quantity) && good.Quantity <= Limit(city, good.Item), Card(order));
            });
        });
    }

    /// <summary>
    /// Every kinds count of the tier occurs in a day's orders, the single kinds from their own merchants and the mixes from the
    /// quartermaster; in chapters 1–2 only the woodmonger asks (one kind).
    /// </summary>
    [Theory]
    [InlineData(1, new[] { "woodmonger" })]
    [InlineData(3, new[] { "quartermaster", "stone_dealer", "woodmonger" })]
    [InlineData(4, new[] { "miller_buyer", "quartermaster", "stone_dealer", "woodmonger" })]
    [InlineData(5, new[] { "baker_buyer", "miller_buyer", "quartermaster", "stone_dealer", "woodmonger" })]
    public void BoardOrder_ADay_EveryMerchantOfTheTierAsks(int chapter, string[] merchants)
    {
        CityState city = City(chapter);

        List<MerchantOrder> orders = Enumerable.Range(1, 108).Select(number => OrderGenerator.BoardOrder(city, _content, number, 1000)!).ToList();

        Assert.Equal(merchants, orders.Select(order => order.Merchant.Value).Distinct().Order());
    }

    /// <summary>Paired fixed-seed comparisons cover each tier, with a large enough store to see the generated quantities.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void BoardOrder_Era1Bias_HasMoreSmallQuantitiesAndLowerMedian(int chapter)
    {
        var baselineData = ContentFile.ReadServer("era1-content.json");
        baselineData.Orders!.SmallOrderSharePermille = null;
        GameContent baseline = ContentAssert.Valid(baselineData);
        OrderTierDefinition tier = Orders.TierFor(chapter);
        List<MerchantOrder> original = [];
        List<MerchantOrder> tuned = [];
        foreach (long seed in new long[] { 42, -81, 20_261_202 })
        {
            CityState city = State.CityFixture.City(
                buildings: [Idle(1, "trading_post", 2, 2, level: 3)],
                completedResearch: _content.Research.Select(node => node.Id.Value).ToArray(),
                chronicle: new ChronicleState(chapter, null, null, null, 0, 0, false),
                orders: new OrderBoard(seed, 0));
            for (int number = 1; number <= 1200; number++)
            {
                original.Add(OrderGenerator.BoardOrder(city, baseline, number, 1000)!);
                tuned.Add(OrderGenerator.BoardOrder(city, _content, number, 1000)!);
            }

            Assert.True(OrderGenerator.Caravan(city, baseline, 7, 1000)!.SameCardAs(OrderGenerator.Caravan(city, _content, 7, 1000)!));
            Assert.True(tuned[^1].SameCardAs(OrderGenerator.BoardOrder(city, _content, 1200, 1000)!));
        }

        Assert.True(SmallShare(tuned, tier) > SmallShare(original, tier));
        Assert.True(MedianUnits(tuned) < MedianUnits(original));
        Assert.Contains(tuned.SelectMany(order => order.Goods), good => tier.TryGetAmount(good.Item, out ValueRange range) && good.Quantity == range.Max);
    }

    /// <summary>Fraction of the order lines that ask for quantities in the lower third of the item's tier range.</summary>
    private static double SmallShare(List<MerchantOrder> orders, OrderTierDefinition tier) =>
        orders.SelectMany(order => order.Goods).Average(good =>
        {
            tier.TryGetAmount(good.Item, out ValueRange range);
            return good.Quantity < range.Min + ((range.Span + 2) / 3) ? 1d : 0d;
        });

    /// <summary>The median number of units requested on a card, rounded to the upper middle card for even samples.</summary>
    private static long MedianUnits(List<MerchantOrder> orders) =>
        orders.Select(order => order.Goods.Sum(good => good.Quantity)).Order().ElementAt(orders.Count / 2);

    /// <summary>The effective store limit of the city's Trading Post for a good (its level-1 40, plus the storage research done).</summary>
    private static long Limit(CityState city, ItemId item)
    {
        CityQueries.TryGetEffectiveLimit(city, _content, city.Buildings[0], item, out long limit);
        return limit;
    }

    /// <summary>Board orders and caravans retain ten free units per good at every tier, with upgrades and storage research.</summary>
    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(3, 1, false)]
    [InlineData(4, 1, false)]
    [InlineData(5, 1, false)]
    [InlineData(5, 2, false)]
    [InlineData(5, 3, false)]
    [InlineData(5, 1, true)]
    public void Cards_AtEveryTierAndEffectiveLimit_LeaveRoom(int chapter, int level, bool storageResearch)
    {
        CityState city = State.CityFixture.City(
            buildings: [Idle(1, "trading_post", 2, 2, level: level)],
            completedResearch: _content.Research.Where(node => storageResearch || node.Id.Value != "storehouses").Select(node => node.Id.Value).ToArray(),
            chronicle: new ChronicleState(chapter, null, null, null, 0, 0, false),
            orders: new OrderBoard(20_261_202, 0));
        OrderTierDefinition tier = Orders.TierFor(chapter);
        var boardGoods = new HashSet<ItemId>();
        var caravanGoods = new HashSet<ItemId>();
        bool mixedCaravan = false;
        for (long number = 1; number <= 160; number++)
        {
            MerchantOrder order = OrderGenerator.BoardOrder(city, _content, number, 1000)!;
            MerchantOrder caravan = OrderGenerator.Caravan(city, _content, number, 1000)!;
            Assert.True(order.SameCardAs(OrderGenerator.BoardOrder(city, _content, number, 1000)!));
            Assert.True(caravan.SameCardAs(OrderGenerator.Caravan(city, _content, number, 1000)!));
            Assert.All(order.Goods, good => Assert.InRange(good.Quantity, 1, Limit(city, good.Item) - 10));
            Assert.All(caravan.Goods, good => Assert.InRange(good.Quantity, 1, Limit(city, good.Item) - 10));
            long orderValue = order.Goods.Sum(good => good.Quantity * Orders.PriceOf(good.Item));
            Assert.InRange(order.Price, orderValue * tier.MarkupPermille.Min / 1000, orderValue * tier.MarkupPermille.Max / 1000);
            Assert.Equal(caravan.Goods.Sum(good => good.Quantity * Orders.PriceOf(good.Item)) * 2, caravan.Price);
            boardGoods.UnionWith(order.Goods.Select(good => good.Item));
            caravanGoods.UnionWith(caravan.Goods.Select(good => good.Item));
            mixedCaravan |= caravan.Goods.Select(good => Orders.Merchants.Single(merchant => merchant.Items.Contains(good.Item)).Id).Distinct().Count() > 1;
        }

        Assert.Equal(tier.Amounts.Select(amount => amount.Item.Value).Order(), boardGoods.Select(item => item.Value).Order());
        Assert.Equal(boardGoods.Select(item => item.Value).Order(), caravanGoods.Select(item => item.Value).Order());
        Assert.Equal(chapter >= 3, mixedCaravan);
    }

    /// <summary>Fixed caravans reach the reserved boundary, using the higher limit when the post is upgraded or researched.</summary>
    [Theory]
    [InlineData(1, false, 30)]
    [InlineData(2, false, 70)]
    [InlineData(1, true, 70)]
    public void Caravan_UsesTheEffectiveLimitMinusTheReserve(int level, bool researched, long expected)
    {
        CityState city = State.CityFixture.City(
            buildings: [Idle(1, "trading_post", 2, 2, level: level)],
            completedResearch: researched ? ["trade_charter", "storehouses"] : ["trade_charter"],
            orders: new OrderBoard(42, 0));

        long largest = Enumerable.Range(1, 100)
            .SelectMany(number => OrderGenerator.Caravan(city, _content, number, 1000)!.Goods)
            .Max(good => good.Quantity);
        Assert.Equal(expected, largest);
    }

    /// <summary>Mixed caravans get every limit from the highest-level finished post.</summary>
    [Fact]
    public void Caravan_MultiplePosts_UsesTheHighestFinishedLevelForAllGoods()
    {
        CityState city = State.CityFixture.City(
            buildings: [Idle(1, "trading_post", 0, 0), Idle(2, "trading_post", 2, 2, level: 2), Constructing(3, "trading_post", 4, 4, 1000, 2000)],
            orders: new OrderBoard(42, 0));
        ItemQuantity[] goods = Enumerable.Range(1, 100)
            .Select(number => OrderGenerator.Caravan(city, _content, number, 1000)!)
            .Where(order => order.Goods.Count > 1)
            .SelectMany(order => order.Goods).ToArray();

        Assert.Equal(70, goods.Where(good => good.Item.Value == "logs").Max(good => good.Quantity));
        Assert.Equal(70, goods.Where(good => good.Item.Value == "planks").Max(good => good.Quantity));
    }

    /// <summary>A post with exactly the reserve of every unlocked good cannot support a card.</summary>
    [Fact]
    public void Cards_OnlyTheReserveFits_ReturnNull()
    {
        var data = ContentFile.ReadServer("era1-content.json");
        var storage = ContentFixture.Level(data, "trading_post", 1).Storage!;
        storage["logs"] = 10;
        storage["planks"] = 10;
        GameContent content = ContentAssert.Valid(data);
        CityState city = State.CityFixture.City(buildings: [Idle(1, "trading_post", 0, 0)]);

        Assert.Null(OrderGenerator.BoardOrder(city, content, 1, 1000));
        Assert.Null(OrderGenerator.Caravan(city, content, 1, 1000));
    }

    /// <summary>A caravan with a level-1 Trading Post asks 2 or 3 kinds (one in chapters 1–2), each amount leaving the reserve, and some reaching that boundary.</summary>
    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(5, 2, 3)]
    public void Caravan_LevelOneTradingPost_CappedAtItsStore(int chapter, int minMerchants, int maxMerchants)
    {
        CityState city = City(chapter);

        for (long number = 1; number <= 30; number++)
        {
            MerchantOrder caravan = OrderGenerator.Caravan(city, _content, number, 1000)!;
            int kinds = caravan.Goods.Select(good => Orders.Merchants.Single(merchant => merchant.Items.Contains(good.Item)).Id).Distinct().Count();
            Assert.InRange(kinds, minMerchants, maxMerchants);
            Assert.All(caravan.Goods, good => Assert.InRange(good.Quantity, 1, Limit(city, good.Item) - 10));
            Assert.Equal(caravan.Goods.Sum(good => good.Quantity * Orders.PriceOf(good.Item)) * 2, caravan.Price);
        }

        Assert.Contains(
            Enumerable.Range(1, 30).Select(number => OrderGenerator.Caravan(city, _content, number, 1000)!).SelectMany(caravan => caravan.Goods),
            good => good.Quantity == Limit(city, good.Item) - 10);
    }
}
