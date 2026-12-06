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
/// <see cref="DismissOrderCommand"/> (M1-05): its shape check, its pinned canonical payload, no ledger reasons, that it applies
/// <see cref="MerchantRules.DismissOrder"/> and nothing else, and one run through <see cref="CommandPipeline"/> on <see cref="OrderFixture"/>'s
/// city. The caravan can't be dismissed, so the slot is always a board slot.
/// </summary>
public sealed class DismissOrderCommandTests
{
    /// <summary>The request id of the tests.</summary>
    private static readonly Guid _requestId = new("0199a1b2-c3d4-7e5f-8a9b-00000000000c");

    /// <summary>A negative slot and an order number below 1 are wrong shapes (OD-13), refused before the lock with the field named.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="orderNumber">The order's number.</param>
    /// <param name="field">The field the refusal names, or null when the shape is fine.</param>
    [Theory]
    [InlineData(0, 1L, null)]
    [InlineData(99, 1L, null)]
    [InlineData(-1, 1L, "slot")]
    [InlineData(0, 0L, "orderNumber")]
    public void ValidateShape_Values_RefusesWhatNoCityCouldTake(int slot, long orderNumber, string? field)
    {
        string? error = new DismissOrderCommand(_requestId, slot, orderNumber).ValidateShape();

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
    /// The canonical payload is <c>dismiss-order</c> and the data in ordinal name order, and its hash is pinned (computed outside the code:
    /// <c>printf 'dismiss-order\n{…}' | shasum -a 256</c>).
    /// </summary>
    [Fact]
    public void Payload_IsTheCommandTypeAndTheDataWithAPinnedHash()
    {
        var command = new DismissOrderCommand(_requestId, 2, 3);

        Assert.Equal(
            "dismiss-order\n{\"OrderNumber\":3,\"RequestId\":\"0199a1b2-c3d4-7e5f-8a9b-00000000000c\",\"Slot\":2}",
            CommandPayload.Canonical(command));
        Assert.Equal("783971401dfbbe76259a99897710b7e9a618bcf6ffc0eb90fe3fc6fbceb63b12", Convert.ToHexStringLower(CommandPayload.Hash(command)));
    }

    /// <summary>A dismiss pays and gains nothing.</summary>
    [Fact]
    public void LedgerReasons_AreNone()
    {
        var command = new DismissOrderCommand(_requestId, 0, 1);

        Assert.Equal(((LedgerReason?)null, (LedgerReason?)null), (command.CostReason, command.RefundReason));
    }

    /// <summary>The event detail is the merchant of the order the command names (CR-0009), or none when no such order is there.</summary>
    [Fact]
    public void EventDetail_IsTheMerchantOfTheNamedOrder()
    {
        CityState city = OrderFixture.City();

        Assert.Equal("steward", new DismissOrderCommand(_requestId, 2, 3).EventDetail(city, OrderFixture.Content));
        Assert.Null(new DismissOrderCommand(_requestId, 1, 2).EventDetail(city, OrderFixture.Content));
    }

    /// <summary>Apply does exactly what the engine's rule does on a copy of the same city: a held order, an empty slot, another number.</summary>
    /// <param name="slot">The slot.</param>
    /// <param name="orderNumber">The order's number.</param>
    [Theory]
    [InlineData(0, 1L)]
    [InlineData(1, 2L)]
    [InlineData(2, 1L)]
    public void Apply_DoesWhatTheEngineRuleDoes(int slot, long orderNumber)
    {
        CityState byCommand = OrderFixture.City();
        CityState byRule = OrderFixture.City();

        MutationResult commandResult = new DismissOrderCommand(_requestId, slot, orderNumber).Apply(byCommand, OrderFixture.Content);
        MutationResult ruleResult = MerchantRules.DismissOrder(byRule, OrderFixture.Content, slot, orderNumber);

        Assert.Equal(ruleResult.ToString(), commandResult.ToString());
        Assert.Equal(byRule.Orders.Slots.Select(item => item.RefillAt), byCommand.Orders.Slots.Select(item => item.RefillAt));
    }

    /// <summary>
    /// Through the pipeline, dismissing order 3 empties slot 2 until the clock plus the refill wait, pays and counts nothing, writes no
    /// ledger row and stores a receipt of type <c>dismiss-order</c>.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_HeldOrder_EmptiesTheSlotWithNoLedgerRow()
    {
        InMemoryCityRepository repository = OrderFixture.Repository();

        CommandResult result = await PipelineFixture.Pipeline(repository, ClockAtLastSettled(), OrderFixture.Content)
            .ExecuteAsync(PlayerId, new DismissOrderCommand(_requestId, 2, 3), PipelineFixture.Writer(repository), TestContext.Current.CancellationToken);

        Assert.Equal(CommandOutcome.Succeeded, result.Outcome);
        CityState stored = repository.Stored(PlayerId).State;
        Assert.Equal(
            (5L, (long?)(OrderFixture.Clock + OrderFixture.RefillSeconds), 0L),
            (stored.Purse, stored.Orders.Slots[2].RefillAt, stored.Chronicle.OrdersFulfilled));
        Assert.True(repository.LastLedger is null || repository.LastLedger.Count == 0);
        Assert.Equal(DismissOrderCommand.Type, repository.StoredReceipt(PlayerId, _requestId)!.CommandType);
    }

    /// <summary>Dismissing an empty slot is refused with <c>ORDER_NOT_FOUND</c>.</summary>
    [Fact]
    public async Task ExecuteAsync_EmptySlot_IsRefusedAsNotFound()
    {
        InMemoryCityRepository repository = OrderFixture.Repository();

        CommandResult result = await PipelineFixture.Pipeline(repository, ClockAtLastSettled(), OrderFixture.Content)
            .ExecuteAsync(PlayerId, new DismissOrderCommand(_requestId, 1, 2), PipelineFixture.Writer(repository), TestContext.Current.CancellationToken);

        Assert.Equal((CommandOutcome.Rejected, (MutationErrorCode?)MutationErrorCode.OrderNotFound), (result.Outcome, result.ErrorCode));
    }
}
