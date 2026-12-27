using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using static CityBuilder.Simulation.Tests.Content.ContentFixture;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>
/// The merchant orders' content (M1-05, <c>04</c> sections 14 and 21, rule 18): how the <c>orders</c> section is read, and that the factory
/// refuses orders whose references or numbers don't fit together. The fixture's orders: <see cref="ContentFixture.Orders"/>.
/// </summary>
public sealed class ContentOrderTests
{
    // "!" in these tests reaches into the valid fixture, which sets every value it touches (ContentFixture.Valid, ContentFixture.Orders).

    /// <summary>The section keeps its values: building, slots, day, prices, merchants, tiers in file order and the caravan.</summary>
    [Fact]
    public void Create_Orders_KeepTheirValues()
    {
        OrdersDefinition orders = ContentAssert.Valid(ValidWithOrders()).Orders!;

        Assert.Equal(("depot", 3, 86_400L, 3_600L), (orders.Building.Value, orders.Slots, orders.DaySeconds, orders.DayStartSecond));
        Assert.Equal((5L, 2L, 0L), (orders.PriceOf(new ItemId("boards")), orders.PriceOf(new ItemId("wood")), orders.PriceOf(new ItemId("gold"))));
        Assert.Equal(["forester", "joiner", "steward", "trader"], orders.Merchants.Select(merchant => merchant.Id.Value));
        Assert.True(orders.TryGetMerchant(new MerchantId("forester"), out MerchantDefinition? forester));
        Assert.Equal(["wood"], forester.Items.Select(item => item.Value));
        Assert.Equal("steward", orders.Mixer.Value);
        Assert.Equal([1, 3], orders.Tiers.Select(tier => tier.FromChapter));
        OrderTierDefinition first = orders.Tiers[0];
        Assert.Equal((1L, 2L, 1300L, 1500L, 1200L), (first.Kinds.Min, first.Kinds.Max, first.MarkupPermille.Min, first.MarkupPermille.Max, first.RefillSeconds));
        Assert.True(first.TryGetAmount(new ItemId("boards"), out ValueRange boards));
        Assert.Equal((5L, 15L), (boards.Min, boards.Max));
        Assert.Equal(("trader", 2L, 3L, 3L, 2000, 2), (orders.Caravan.Merchant.Value, orders.Caravan.Kinds.Min, orders.Caravan.Kinds.Max, orders.Caravan.AmountFactor, orders.Caravan.MarkupPermille, orders.Caravan.DecorationEvery));
        Assert.Equal(["flag", "lamp"], orders.Caravan.Decorations.Select(decoration => decoration.Value));
    }

    /// <summary>The tier of a chapter is the last one from it or before; chapter 0 (none open yet) counts as 1.</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(3, 3)]
    [InlineData(9, 3)]
    public void TierFor_Chapter_TheLastTierFromItOrBefore(int chapter, int expectedFrom)
    {
        OrdersDefinition orders = ContentAssert.Valid(ValidWithOrders()).Orders!;

        Assert.Equal(expectedFrom, orders.TierFor(chapter).FromChapter);
    }

    /// <summary>Content without an <c>orders</c> section (the plain fixture, M0 content, the golden fixtures) has no orders.</summary>
    [Fact]
    public void Create_WithoutOrders_HasNone()
    {
        Assert.Null(ContentAssert.Valid(ValidWithChronicle()).Orders);
    }

    /// <summary>Shape errors of the orders, by (code, path): missing and malformed values.</summary>
    private static readonly Dictionary<string, (ContentErrorCode Code, Action<GameContentData> Change)> _shapeErrors = new()
    {
        ["orders.building"] = (ContentErrorCode.MissingValue, data => data.Orders!.Building = null),
        ["orders.slots"] = (ContentErrorCode.MissingValue, data => data.Orders!.Slots = null),
        ["orders.mixer"] = (ContentErrorCode.InvalidId, data => data.Orders!.Mixer = "Steward"),
        ["orders.caravan"] = (ContentErrorCode.MissingValue, data => data.Orders!.Caravan = null),
        ["orders.merchants[forester].name"] = (ContentErrorCode.MissingValue, data => Merchant(data, "forester").Name = null),
        ["orders.tiers[1].kinds"] = (ContentErrorCode.MissingValue, data => Tier(data, 1).Kinds = null),
        ["orders.tiers[1].amounts.wood.max"] = (ContentErrorCode.MissingValue, data => Tier(data, 1).Amounts!["wood"]!.Max = null),
        ["orders.tiers[1].refillSeconds"] = (ContentErrorCode.MissingValue, data => Tier(data, 1).RefillSeconds = null),
        ["orders.caravan.amountFactor"] = (ContentErrorCode.MissingValue, data => data.Orders!.Caravan!.AmountFactor = null),
    };

    /// <summary>Rule 18 errors, by (code, path): references, ownership of goods, tiers, numbers.</summary>
    private static readonly Dictionary<string, (ContentErrorCode Code, Action<GameContentData> Change)> _ruleErrors = new()
    {
        ["orders.building"] = (ContentErrorCode.UnknownReference, data => data.Orders!.Building = "market"),
        ["orders.slots"] = (ContentErrorCode.InvalidValue, data => data.Orders!.Slots = 0),
        ["orders.dayStartSecond"] = (ContentErrorCode.InvalidValue, data => data.Orders!.DayStartSecond = 86_400),
        ["orders.prices.wood"] = (ContentErrorCode.NotPositive, data => data.Orders!.Prices!["wood"] = 0),
        ["orders.prices.gold"] = (ContentErrorCode.InvalidCurrencyUse, data => data.Orders!.Prices!["gold"] = 1),
        ["orders.merchants[joiner].items.wood"] = (ContentErrorCode.OrderMismatch, data => Merchant(data, "joiner").Items!.Add("wood")),
        ["orders.merchants[forester].items.iron"] = (ContentErrorCode.UnknownReference, data => Merchant(data, "forester").Items!.Add("iron")),
        ["orders.merchants[joiner].items.boards"] = (ContentErrorCode.OrderMismatch, data => data.Orders!.Prices!.Remove("boards")),
        ["orders.merchants[trader]"] = (ContentErrorCode.DuplicateId, data => data.Orders!.Merchants!.Add(new MerchantData { Id = "trader", Name = "Second" })),
        ["orders.mixer"] = (ContentErrorCode.OrderMismatch, data => data.Orders!.Mixer = "forester"),
        ["orders.caravan.merchant"] = (ContentErrorCode.UnknownReference, data => data.Orders!.Caravan!.Merchant = "pirate"),
        ["orders.tiers[2].fromChapter"] = (ContentErrorCode.InvalidValue, data => Tier(data, 1).FromChapter = 2),
        ["orders.tiers[3].merchants.steward"] = (ContentErrorCode.OrderMismatch, data => Tier(data, 3).Merchants!.Add("steward")),
        ["orders.tiers[1].kinds"] = (ContentErrorCode.InvalidValue, data => Tier(data, 1).Kinds = Range(1, 3)),
        ["orders.tiers[1].amounts.boards"] = (ContentErrorCode.OrderMismatch, data => Tier(data, 1).Amounts!.Remove("boards")),
        ["orders.tiers[3].amounts.wood"] = (ContentErrorCode.InvalidValue, data => Tier(data, 3).Amounts!["wood"] = Range(0, 10)),
        ["orders.storageReserve"] = (ContentErrorCode.InvalidValue, data => data.Orders!.StorageReserve = -1),
        ["orders.tiers[1].markupPermille"] = (ContentErrorCode.InvalidValue, data => Tier(data, 1).MarkupPermille = Range(900, 1200)),
        ["orders.tiers[3].refillSeconds"] = (ContentErrorCode.NotPositive, data => Tier(data, 3).RefillSeconds = 0),
        ["orders.caravan.markupPermille"] = (ContentErrorCode.InvalidValue, data => data.Orders!.Caravan!.MarkupPermille = 999),
        ["orders.caravan.decorations.statue"] = (ContentErrorCode.UnknownReference, data => data.Orders!.Caravan!.Decorations!.Add("statue")),
        ["orders.caravan.decorationEvery"] = (ContentErrorCode.InvalidValue, data => data.Orders!.Caravan!.Decorations!.Clear()),
    };

    /// <summary>The paths of <see cref="_shapeErrors"/>.</summary>
    public static TheoryData<string> ShapeErrorPaths => new(_shapeErrors.Keys);

    /// <summary>The paths of <see cref="_ruleErrors"/>.</summary>
    public static TheoryData<string> RuleErrorPaths => new(_ruleErrors.Keys);

    /// <summary>A missing or malformed value of the orders gives exactly its shape error.</summary>
    [Theory]
    [MemberData(nameof(ShapeErrorPaths))]
    public void Create_OrderShapeError_ReportsItsCode(string path) =>
        ContentAssert.SingleError(ValidWithOrders(_shapeErrors[path].Change), _shapeErrors[path].Code, path);

    /// <summary>Orders that break rule 18 give exactly their error.</summary>
    [Theory]
    [MemberData(nameof(RuleErrorPaths))]
    public void Create_OrderRuleError_ReportsItsCode(string path) =>
        ContentAssert.SingleError(ValidWithOrders(_ruleErrors[path].Change), _ruleErrors[path].Code, path);

    /// <summary>An order building that doesn't store an order good can't fill orders: the good's merchant entry is refused.</summary>
    [Fact]
    public void Create_OrderBuildingWithoutTheGood_ReportsOrderMismatch() =>
        ContentAssert.SingleError(
            ValidWithOrders(data => Building(data, "depot").Levels!.ForEach(level => level!.Storage!.Remove("boards"))),
            ContentErrorCode.OrderMismatch,
            "orders.merchants[joiner].items.boards");
}
