using CityBuilder.Domain.Commands;
using CityBuilder.Domain.Ledger;
using CityBuilder.Infrastructure.Persistence.Rows;

namespace CityBuilder.Infrastructure.Persistence.Mapping;

/// <summary>
/// Maps the records a city change leaves, ledger entries and command receipts, to their rows (<c>core-instructions/06-data-model.md</c>),
/// explicitly. They are only ever inserted; a receipt is read back (<see cref="ToReceipt"/>) when a command is retried, and ledger reasons
/// (<see cref="ReasonOf"/>) by the ledger audit.
/// </summary>
public static class LedgerMapping
{
    /// <summary>The <c>ledger_entries</c> row of an entry.</summary>
    /// <param name="cityId">The city the entry belongs to.</param>
    /// <param name="entry">The entry.</param>
    /// <param name="createdAt">When it is recorded (UTC).</param>
    /// <returns>The row; its id is numbered by the database.</returns>
    public static LedgerEntryRow ToRow(Guid cityId, LedgerEntry entry, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return new LedgerEntryRow
        {
            CityId = cityId,
            ItemId = entry.Item.Value,
            Delta = entry.Delta,
            BalanceAfter = entry.BalanceAfter,
            Reason = ReasonText(entry.Reason),
            RefType = entry.RefType,
            RefId = entry.RefId,
            CreatedAt = createdAt,
        };
    }

    /// <summary>The <c>command_receipts</c> row of a receipt.</summary>
    /// <param name="playerId">The player the receipt belongs to.</param>
    /// <param name="receipt">The receipt.</param>
    /// <param name="createdAt">When the command succeeded (UTC).</param>
    /// <returns>The row.</returns>
    public static CommandReceiptRow ToRow(Guid playerId, CommandReceipt receipt, DateTimeOffset createdAt)
    {
        ArgumentNullException.ThrowIfNull(receipt);

        return new CommandReceiptRow
        {
            PlayerId = playerId,
            RequestId = receipt.RequestId,
            CommandType = receipt.CommandType,
            PayloadHash = receipt.PayloadHash.ToArray(),
            ResponseJson = receipt.ResponseJson,
            CreatedAt = createdAt,
        };
    }

    /// <summary>The receipt of a <c>command_receipts</c> row: the way back of <see cref="ToRow(Guid, CommandReceipt, DateTimeOffset)"/>.</summary>
    /// <param name="row">The row.</param>
    /// <returns>The receipt; the player and the wall time stay with the row.</returns>
    /// <exception cref="ArgumentException">The row breaks a rule of <see cref="CommandReceipt"/> (a hash that isn't 32 bytes).</exception>
    public static CommandReceipt ToReceipt(CommandReceiptRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return new CommandReceipt(row.RequestId, row.CommandType, row.PayloadHash, row.ResponseJson);
    }

    /// <summary>The <c>reason</c> text of a ledger reason, as <c>06</c> lists it.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>Its text, for example <c>STARTING_GRANT</c>.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The reason is not defined.</exception>
    public static string ReasonText(LedgerReason reason) => reason switch
    {
        LedgerReason.StartingGrant => "STARTING_GRANT",
        LedgerReason.RestartDiscarded => "RESTART_DISCARDED",
        LedgerReason.RestartGrant => "RESTART_GRANT",
        LedgerReason.SettlementProduced => "SETTLEMENT_PRODUCED",
        LedgerReason.SettlementConsumed => "SETTLEMENT_CONSUMED",
        LedgerReason.SettlementUpkeepConsumed => "SETTLEMENT_UPKEEP_CONSUMED",
        LedgerReason.CostPlace => "COST_PLACE",
        LedgerReason.CostUpgrade => "COST_UPGRADE",
        LedgerReason.RefundUpgrade => "REFUND_UPGRADE",
        LedgerReason.CostResearch => "COST_RESEARCH",
        LedgerReason.CostRoad => "COST_ROAD",
        LedgerReason.SettlementDelivered => "SETTLEMENT_DELIVERED",
        LedgerReason.SettlementRefunded => "SETTLEMENT_REFUNDED",
        LedgerReason.RewardGoal => "REWARD_GOAL",
        LedgerReason.OrderGoods => "ORDER_GOODS",
        LedgerReason.OrderPayment => "ORDER_PAYMENT",
        LedgerReason.RefundDemolish => "REFUND_DEMOLISH",
        LedgerReason.DemolishGoodsLost => "DEMOLISH_GOODS_LOST",
        LedgerReason.RefundResearch => "REFUND_RESEARCH",
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a defined ledger reason."),
    };

    /// <summary>
    /// The ledger reason of a stored <c>reason</c> text: the way back of <see cref="ReasonText"/>, for the ledger audit (M0-64), which reads rows
    /// back.
    /// </summary>
    /// <param name="text">The stored text.</param>
    /// <returns>The reason, or <see langword="null"/> for a text the server never writes (<c>DEV_ADJUST</c> of the server panel, CR-0006).</returns>
    public static LedgerReason? ReasonOf(string text)
    {
        foreach (LedgerReason reason in Enum.GetValues<LedgerReason>())
        {
            if (string.Equals(ReasonText(reason), text, StringComparison.Ordinal))
            {
                return reason;
            }
        }

        return null;
    }
}
