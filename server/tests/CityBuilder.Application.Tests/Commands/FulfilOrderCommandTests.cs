using CityBuilder.Application.Commands;
using CityBuilder.Application.Commands.MerchantOrders;
using CityBuilder.Application.Tests.Cities;
using CityBuilder.Domain.Commands;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using static CityBuilder.Application.Tests.Cities.SettleFixture;

namespace CityBuilder.Application.Tests.Commands;

/// <summary>
/// <see cref="FulfilOrderCommand"/> (M1-05): its shape check, its pinned canonical payload, its ledger reasons, that it applies the engine's
/// rules (<see cref="MerchantRules.FulfilOrder"/> for a slot, <see cref="MerchantRules.FulfilCaravan"/> without one) and nothing else, and runs
/// through <see cref="CommandPipeline"/> over the in-memory fakes on <see cref="OrderFixture"/>'s city. The rules' checks are the engine's
/// tests; the endpoint and PostgreSQL are the integration tests'.
/// </summary>
public sealed class FulfilOrderCommandTests
{
    /// <summary>The request id of the tests.</summary>
    private static readonly Guid _requestId = new("0199a1b2-c3d4-7e5f-8a9b-00000000000b");

    /// <summary>
    /// A building id or order number below 1 and a negative slot are wrong shapes (OD-13), refused before the lock with the field named; a
    /// null slot is the caravan, and any slot of 0 or more is left to the city.
    /// </summary>
    /// <param name="buildingId">The Trading Post's id.</param>
    /// <param name="slot">The slot, or null for the caravan.</param>
    /// <param name="orderNumber">The order's number.</param>
    /// <param name="field">The field the refusal names, or null when the shape is fine.</param>
    [Theory]
    [InlineData(1, 0, 1L, null)]
    [InlineData(1, null, 1L, null)]
    [InlineData(1, 99, 1L, null)]
    [InlineData(0, 0, 1L, "buildingId")]
    [InlineData(1, -1, 1L, "slot")]
    [InlineData(1, 0, 0L, "orderNumber")]
    [InlineData(1, null, -5L, "orderNumber")]
    public void ValidateShape_Values_RefusesWhatNoCityCouldTake(int buildingId, int? slot, long orderNumber, string? field)
    {
        string? error = new FulfilOrderCommand(_requestId, buildingId, slot, orderNumber).ValidateShape();

        if (field is null)
        {
            Assert.Null(error);
        }
        else
        {
            Assert.StartsWith(field + " ", error, StringComparison.Ordinal);
        }
    }

    /// <summary>
    /// The canonical payload is <c>fulfil-order</c> and the data in ordinal name order, the caravan's slot written as null, and its hashes are
    /// pinned (computed outside the code: <c>printf 'fulfil-order\n{…}' | shasum -a 256</c>), so a renamed property or command type fails here.
    /// </summary>
    [Fact]
    public void Payload_IsTheCommandTypeAndTheDataWithAPinnedHash()
    {
        var board = new FulfilOrderCommand(_requestId, 1, 0, 1);
        var caravan = new FulfilOrderCommand(_requestId, 1, null, 2);

        Assert.Equal(
            "fulfil-order\n{\"BuildingId\":1,\"OrderNumber\":1,\"RequestId\":\"0199a1b2-c3d4-7e5f-8a9b-00000000000b\",\"Slot\":0}",
            CommandPayload.Canonical(board));
        Assert.Equal(
            "fulfil-order\n{\"BuildingId\":1,\"OrderNumber\":2,\"RequestId\":\"0199a1b2-c3d4-7e5f-8a9b-00000000000b\",\"Slot\":null}",
            CommandPayload.Canonical(caravan));
        Assert.Equal("99f8ef759f8ee76bee49d7941649e88ed818b1af64dff7c849b922b206cf0e4c", Convert.ToHexStringLower(CommandPayload.Hash(board)));
        Assert.Equal("0eaa58f08cc32565b5a1896a389f7e0d3595d55e439086b52a03be66c6543a25", Convert.ToHexStringLower(CommandPayload.Hash(caravan)));
    }

    /// <summary>The goods leave under <c>ORDER_GOODS</c> and the price comes in under <c>ORDER_PAYMENT</c>.</summary>
    [Fact]
    public void LedgerReasons_AreOrderGoodsAndOrderPayment()
    {
        var command = new FulfilOrderCommand(_requestId, 1, 0, 1);

        Assert.Equal(((LedgerReason?)LedgerReason.OrderGoods, (LedgerReason?)LedgerReason.OrderPayment), (command.CostReason, command.RefundReason));
    }

    /// <summary>The event detail is the merchant of the order the command names (CR-0009), or none when no such order is there.</summary>
    [Fact]
    public void EventDetail_IsTheMerchantOfTheNamedOrder()
    {
        CityState city = OrderFixture.City();

        Assert.Equal("forester", new FulfilOrderCommand(_requestId, 1, 0, 1).EventDetail(city, OrderFixture.Content));
        Assert.Equal("trader", new FulfilOrderCommand(_requestId, 1, null, 2).EventDetail(city, OrderFixture.Content));
        Assert.Null(new FulfilOrderCommand(_requestId, 1, 0, 3).EventDetail(city, OrderFixture.Content));
        Assert.Null(new FulfilOrderCommand(_requestId, 1, 1, 2).EventDetail(city, OrderFixture.Content));
        Assert.Null(new FulfilOrderCommand(_requestId, 1, 7, 1).EventDetail(city, OrderFixture.Content));
        Assert.Null(new FulfilOrderCommand(_requestId, 1, null, 1).EventDetail(city, OrderFixture.Content));
    }

    /// <summary>
    /// Apply does exactly what the engine's rule does on a copy of the same city: a held order, the caravan, an empty slot and another number.
    /// </summary>
    /// <param name="slot">The slot, or null for the caravan.</param>
    /// <param name="orderNumber">The order's number.</param>
    [Theory]
    [InlineData(0, 1L)]
    [InlineData(2, 3L)]
    [InlineData(null, 2L)]
    [InlineData(1, 2L)]
    [InlineData(null, 1L)]
    public void Apply_DoesWhatTheEngineRuleDoes(int? slot, long orderNumber)
    {
        CityState byCommand = OrderFixture.City();
        CityState byRule = OrderFixture.City();

        MutationResult commandResult = new FulfilOrderCommand(_requestId, OrderFixture.MarketId, slot, orderNumber).Apply(byCommand, OrderFixture.Content);
        MutationResult ruleResult = slot is int boardSlot
            ? MerchantRules.FulfilOrder(byRule, OrderFixture.Content, OrderFixture.MarketId, boardSlot, orderNumber)
            : MerchantRules.FulfilCaravan(byRule, OrderFixture.Content, OrderFixture.MarketId, orderNumber);

        Assert.Equal(ruleResult.ToString(), commandResult.ToString());
        Assert.Equal(Describe(byRule), Describe(byCommand));
        Assert.Equal(
            (byRule.Purse, string.Join(",", byRule.Orders.Slots.Select(item => item.RefillAt)), byRule.Orders.Caravan?.Number),
            (byCommand.Purse, string.Join(",", byCommand.Orders.Slots.Select(item => item.RefillAt)), byCommand.Orders.Caravan?.Number));
    }

    /// <summary>
    /// Through the pipeline, fulfilling order 1 takes its 20 logs from the market, puts its 52 coins into the purse, empties slot 0 until the
    /// clock plus the refill wait, counts one order fulfilled, writes two ledger rows (<c>ORDER_GOODS</c> −20 logs, <c>ORDER_PAYMENT</c> +52
    /// coins, the request id as reference) and stores a receipt of type <c>fulfil-order</c> with the response.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_HeldOrder_SavesThePaymentTheLedgerRowsAndTheReceipt()
    {
        InMemoryCityRepository repository = OrderFixture.Repository();

        CommandResult result = await PipelineFixture.Pipeline(repository, ClockAtLastSettled(), OrderFixture.Content)
            .ExecuteAsync(PlayerId, new FulfilOrderCommand(_requestId, OrderFixture.MarketId, 0, 1), PipelineFixture.Writer(repository), TestContext.Current.CancellationToken);

        Assert.Equal(CommandOutcome.Succeeded, result.Outcome);
        CityState stored = repository.Stored(PlayerId).State;
        Assert.Equal(
            (57L, 80L, (long?)(OrderFixture.Clock + OrderFixture.RefillSeconds), 1L),
            (stored.Purse, stored.Buildings.Single().GetStock(Logs), stored.Orders.Slots[0].RefillAt, stored.Chronicle.OrdersFulfilled));
        Assert.Equal(
            [(LedgerReason.OrderGoods, "logs", -20L), (LedgerReason.OrderPayment, "coins", 52L)],
            repository.LastLedger!.Select(entry => (entry.Reason, entry.Item.Value, entry.Delta)).OrderBy(row => row.Reason));
        Assert.All(repository.LastLedger!, entry => Assert.Equal(_requestId.ToString(), entry.RefId));
        CommandReceipt receipt = repository.StoredReceipt(PlayerId, _requestId)!;
        Assert.Equal((FulfilOrderCommand.Type, result.ResponseJson), (receipt.CommandType, receipt.ResponseJson));
    }

    /// <summary>
    /// Through the pipeline, fulfilling caravan 2 takes its 60 logs and 30 planks, pays 540 coins, gives the lamp, sends the caravan away and
    /// counts one caravan fulfilled; the ledger has the goods under <c>ORDER_GOODS</c> and the coins under <c>ORDER_PAYMENT</c>.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_Caravan_PaysGivesTheDecorationAndSendsItAway()
    {
        InMemoryCityRepository repository = OrderFixture.Repository();

        CommandResult result = await PipelineFixture.Pipeline(repository, ClockAtLastSettled(), OrderFixture.Content)
            .ExecuteAsync(PlayerId, new FulfilOrderCommand(_requestId, OrderFixture.MarketId, null, 2), PipelineFixture.Writer(repository), TestContext.Current.CancellationToken);

        Assert.Equal(CommandOutcome.Succeeded, result.Outcome);
        CityState stored = repository.Stored(PlayerId).State;
        Assert.Equal((545L, (MerchantOrder?)null, 1L), (stored.Purse, stored.Orders.Caravan, stored.Chronicle.CaravansFulfilled));
        Assert.Equal([("lamp", 1L)], stored.OwnedDecorations.Select(pair => (pair.Key.Value, pair.Value)));
        Assert.Equal(
            [(LedgerReason.OrderGoods, "logs", -60L), (LedgerReason.OrderGoods, "planks", -30L), (LedgerReason.OrderPayment, "coins", 540L)],
            repository.LastLedger!.Select(entry => (entry.Reason, entry.Item.Value, entry.Delta)).OrderBy(row => row.Reason).ThenBy(row => row.Value, StringComparer.Ordinal));
    }

    /// <summary>A fulfil the market's store can't cover is refused with <c>ORDER_GOODS_SHORT</c>, writes no ledger row and leaves the order.</summary>
    [Fact]
    public async Task ExecuteAsync_GoodsShort_IsRefusedWithNoLedgerRow()
    {
        InMemoryCityRepository repository = OrderFixture.Repository(OrderFixture.City(store: [("logs", 19)]));

        CommandResult result = await PipelineFixture.Pipeline(repository, ClockAtLastSettled(), OrderFixture.Content)
            .ExecuteAsync(PlayerId, new FulfilOrderCommand(_requestId, OrderFixture.MarketId, 0, 1), PipelineFixture.Writer(repository), TestContext.Current.CancellationToken);

        Assert.Equal((CommandOutcome.Rejected, (MutationErrorCode?)MutationErrorCode.OrderGoodsShort), (result.Outcome, result.ErrorCode));
        Assert.True(repository.LastLedger is null || repository.LastLedger.Count == 0);
        Assert.Equal(1L, repository.Stored(PlayerId).State.Orders.Slots[0].Order!.Number);
    }
}
