using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Content;

/// <summary>
/// A scripted Era I week of merchant orders (M1-05) through the engine as the server runs it: <see cref="Simulator.Advance"/> fills the
/// board and brings the caravans, <see cref="MerchantRules"/> fulfils every card the second it appears (the fastest possible player), for
/// seven days on <c>server/content/era1-content.json</c>. The Trading Post starts with far more of every good than the week asks for (the
/// engine has no other way to restock it here), so "always fulfillable" is checked as the owner defined it: every amount at most the store
/// limit of a level-1 Trading Post (build log M1-05, decision 5). Generator-level checks of the same rules: <see cref="Era1OrdersTests"/>.
/// </summary>
public sealed class Era1OrderWeekTests
{
    /// <summary>The content under test.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>The Era I goods.</summary>
    private static readonly string[] _goods = ["logs", "planks", "stone", "cut_stone", "grain", "flour", "bread"];

    /// <summary>The Unix second of city clock 0: 2026-12-02 10:00 UTC, five hours after the day start (05:00 UTC).</summary>
    private const long _origin = 1_796_378_400;

    /// <summary>The Trading Post's id.</summary>
    private const int _post = 1;

    /// <summary>A week in seconds.</summary>
    private const long _week = 7 * 86_400;

    /// <summary>The orders of the content.</summary>
    private static OrdersDefinition Orders => _content.Orders!;

    /// <summary>
    /// A week at the fastest pace in a chapter: every board order is fulfilled (the rule accepts it), each card asks at most the level-1
    /// store limit of each good and pays inside the tier's band, no card repeats within a day, every slot refills after exactly the tier's
    /// wait, a caravan arrives at the board's opening and then at every day start (05:00 UTC) and is fulfilled at double its value with a
    /// decoration every third, and the purse holds exactly the prices paid.
    /// </summary>
    /// <param name="chapter">The open chapter (1: the woodmonger alone; 5: every merchant of Era I).</param>
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public void Week_FastestPlayer_EveryOrderFulfillableInTheBandAndNoRepeatInADay(int chapter)
    {
        CityState city = City(
            clock: 0,
            buildings: [Idle(_post, "trading_post", 2, 2, store: [.. _goods.Select(good => (good, 1_000_000L))])],
            completedResearch: [.. _content.Research.Select(node => node.Id.Value)],
            chronicle: new ChronicleState(chapter, null, null, null, 0, 0, false),
            orders: new OrderBoard(-4_242_424_242, _origin));
        OrderTierDefinition tier = Orders.TierFor(chapter);
        var board = new List<MerchantOrder>();
        var caravans = new List<MerchantOrder>();
        var refills = new List<string>();
        long paid = 0;

        Simulator.Advance(city, _content, 0);
        while (city.Clock < _week)
        {
            for (int slot = 0; slot < city.Orders.Slots.Count; slot++)
            {
                if (city.Orders.Slots[slot].Order is MerchantOrder order)
                {
                    Assert.True(MerchantRules.FulfilOrder(city, _content, _post, slot, order.Number).IsOk, Card(order));
                    board.Add(order);
                    paid += order.Price;
                    if (city.Orders.Slots[slot].RefillAt != city.Clock + tier.RefillSeconds)
                    {
                        refills.Add($"slot {slot} at {city.Clock}: {city.Orders.Slots[slot].RefillAt}");
                    }
                }
            }

            if (city.Orders.Caravan is MerchantOrder caravan)
            {
                Assert.True(MerchantRules.FulfilCaravan(city, _content, _post, caravan.Number).IsOk, Card(caravan));
                caravans.Add(caravan);
                paid += caravan.Price;
            }

            long next = city.Orders.Slots.Select(slot => slot.RefillAt ?? long.MaxValue).Append(city.Orders.NextCaravanAt ?? long.MaxValue).Min();
            Simulator.Advance(city, _content, next - city.Clock);
        }

        Assert.Equal(chapter, city.Chronicle.OpenChapter);
        Assert.Empty(refills);
        Assert.Equal(Orders.Slots * (_week / tier.RefillSeconds), board.Count);
        Assert.All(board, order =>
        {
            long value = order.Goods.Sum(good => good.Quantity * Orders.PriceOf(good.Item));
            Assert.InRange(order.Price, value * tier.MarkupPermille.Min / 1000, value * tier.MarkupPermille.Max / 1000);
            Assert.All(order.Goods, good => Assert.True(tier.TryGetAmount(good.Item, out ValueRange range) && range.Contains(good.Quantity) && good.Quantity <= 40, Card(order)));
        });
        string[] repeats =
        [
            .. board.GroupBy(Card).SelectMany(group => group.Zip(group.Skip(1), (first, second) => (first, second)))
                .Where(pair => pair.second.CreatedAt - pair.first.CreatedAt < 86_400)
                .Select(pair => $"{Card(pair.first)} at {pair.first.CreatedAt} and {pair.second.CreatedAt}"),
        ];
        Assert.True(repeats.Length == 0, "Repeated within a day: " + string.Join("; ", repeats.Take(5)));
        Assert.Equal(
            [0L, .. Enumerable.Range(0, 7).Select(day => 68_400L + (day * 86_400L))],
            caravans.Select(caravan => caravan.CreatedAt));
        Assert.All(caravans, caravan => Assert.Equal(caravan.Goods.Sum(good => good.Quantity * Orders.PriceOf(good.Item)) * 2, caravan.Price));
        Assert.Equal(
            caravans.Select((caravan, index) => (index + 1) % 3 == 0),
            caravans.Select(caravan => caravan.Decoration is not null));
        Assert.Equal(paid, city.Purse);
    }

    /// <summary>A readable key of an order's card: merchant, goods and price (a repeat is the same key, decision 6).</summary>
    /// <param name="order">The order.</param>
    /// <returns>The key.</returns>
    private static string Card(MerchantOrder order) =>
        order.Merchant.Value + ":" + string.Join(",", order.Goods.Select(good => good.Item.Value + "=" + good.Quantity)) + ":" + order.Price;
}
