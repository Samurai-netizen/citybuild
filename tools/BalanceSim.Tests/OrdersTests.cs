using CityBuilder.BalanceSim.Strategies;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Tests;

/// <summary>
/// The merchant orders adapter (M1-05, spec acceptance: "BalanceSim strategies can use orders"): on each decision step a strategy fulfils
/// every board card and the caravan a finished, unpaused Trading Post holds all goods of, through the engine's own rules, and the recorder
/// counts them and their coins. The tuning is M1-15.
/// </summary>
public sealed class OrdersTests
{
    /// <summary>The Trading Post's id.</summary>
    private const int _post = 1;

    /// <summary>One load pays only one card. Skip the unaffordable caravan or prefer it when it pays more.</summary>
    [Theory]
    [InlineData(2, 30, 30)]
    [InlineData(3, 30, 25)]
    [InlineData(2, 25, 25)]
    public void Fulfil_CompetingCards_PaysHighestFeasiblePrice(int caravanNeed, long caravanPrice, long expected)
    {
        var logs = new ItemId("logs");
        var merchant = new MerchantId("woodmonger");
        var first = new MerchantOrder(1, merchant, [new(logs, 2)], 10, 0);
        var second = new MerchantOrder(2, merchant, [new(logs, 2)], 25, 0);
        var caravan = new MerchantOrder(1, new MerchantId("river_trader"), [new(logs, caravanNeed)], caravanPrice, 0);
        var board = new OrderBoard(0, 0, true, [new(first), new(second), new(600)], 4, caravan, 3600, 1);
        (Turn turn, RunRecorder recorder) = Arrange(2, board);

        Orders.Fulfil(turn);

        Assert.Equal(expected, recorder.CoinsFromOrders);
        Assert.Equal(expected > second.Price, board.Caravan is null);
        Assert.Empty(recorder.Rejections);
    }

    /// <summary>
    /// A Trading Post holding far more of every Era I good than the cards ask (as the scripted week, M1-05 decision 19) pays all three board
    /// cards of chapter 1 and the caravan: four fulfils, no rejection, and the purse grows by exactly the coins the recorder counts.
    /// </summary>
    [Fact]
    public void Fulfil_StoreHoldsEverything_EveryCardAndTheCaravanArePaid()
    {
        (Turn turn, RunRecorder recorder) = Arrange(1_000_000);
        long purse = turn.City.Purse;

        Orders.Fulfil(turn);

        Assert.Equal((3, 1), (recorder.OrdersFulfilled, recorder.CaravansFulfilled));
        Assert.Equal(purse + recorder.CoinsFromOrders, turn.City.Purse);
        Assert.True(recorder.CoinsFromOrders > 0);
        Assert.Empty(recorder.Rejections);
        Assert.All(turn.City.Orders.Slots, slot => Assert.Null(slot.Order));
        Assert.Null(turn.City.Orders.Caravan);
    }

    /// <summary>An empty Trading Post pays nothing, and the adapter tries nothing the rules would refuse.</summary>
    [Fact]
    public void Fulfil_EmptyStore_TriesNothing()
    {
        (Turn turn, RunRecorder recorder) = Arrange(0);

        Orders.Fulfil(turn);

        Assert.Equal((0, 0, 0L), (recorder.OrdersFulfilled, recorder.CaravansFulfilled, recorder.CoinsFromOrders));
        Assert.Empty(recorder.Rejections);
    }

    /// <summary>Content without orders (M0) leaves the city alone.</summary>
    [Fact]
    public void Fulfil_ContentWithoutOrders_DoesNothing()
    {
        GameContent content = TestContent.Mvp;
        CityState city = CityFactory.CreateStarterCity(content);
        var recorder = new RunRecorder(content);

        Orders.Fulfil(new Turn(city, content, ContentChain.Of(content), new CityActions(city, content, recorder), false));

        Assert.Equal(0, recorder.OrdersFulfilled);
    }

    /// <summary>
    /// An Era I city with a finished Trading Post holding <paramref name="stock"/> of every good, every research done, after its first advance
    /// (which opens chapter 1 and the board, and brings the first caravan).
    /// </summary>
    /// <param name="stock">How much of each good the Trading Post holds.</param>
    /// <returns>The turn and its recorder.</returns>
    /// <param name="board">Optional competing offers.</param>
    private static (Turn Turn, RunRecorder Recorder) Arrange(long stock, OrderBoard? board = null)
    {
        GameContent content = TestContent.Era1;
        var store = content.Items.Where(item => item.Id != content.Currency).Select(item => new KeyValuePair<ItemId, long>(item.Id, stock)).Where(pair => pair.Value > 0);
        var post = new Building(_post, new BuildingTypeId("trading_post"), 2, 2, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, store);
        var city = new CityState(
            0, 1, 2, 0, [post], content.Research.Select(node => node.Id), null, orders: board ?? new OrderBoard(-4_242_424_242, 1_796_378_400));
        Simulator.Advance(city, content, 0);
        var recorder = new RunRecorder(content);
        return (new Turn(city, content, ContentChain.Of(content), new CityActions(city, content, recorder), false), recorder);
    }
}
