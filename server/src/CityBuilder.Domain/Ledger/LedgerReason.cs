namespace CityBuilder.Domain.Ledger;

/// <summary>
/// Why an item's quantity changed: the M0 ledger reasons of <c>core-instructions/06-data-model.md</c>. Infrastructure stores each one as
/// its text there (for example <c>STARTING_GRANT</c>). Later eras add market, mailbox and charter reasons.
/// </summary>
public enum LedgerReason
{
    /// <summary><c>STARTING_GRANT</c>: the coins of a new city's purse, so the ledger reconciles from the first row (CR-0008: coins only).</summary>
    StartingGrant,

    /// <summary><c>SETTLEMENT_PRODUCED</c>: the outputs of the cycles a settlement completed.</summary>
    SettlementProduced,

    /// <summary><c>SETTLEMENT_CONSUMED</c>: the inputs of the cycles a settlement started.</summary>
    SettlementConsumed,

    /// <summary><c>COST_PLACE</c>: the cost of placing a building.</summary>
    CostPlace,

    /// <summary><c>COST_UPGRADE</c>: the cost of upgrading a building.</summary>
    CostUpgrade,

    /// <summary><c>REFUND_UPGRADE</c>: the inputs given back when an upgrade cancels a running cycle.</summary>
    RefundUpgrade,

    /// <summary><c>COST_RESEARCH</c>: the cost of starting a research.</summary>
    CostResearch,

    /// <summary><c>COST_ROAD</c>: the cost of placing or upgrading roads, for every tile of the command (CR-0008).</summary>
    CostRoad,

    /// <summary><c>SETTLEMENT_DELIVERED</c>: the goods walkers handed to projects during a settlement, used up there (CR-0008, <c>04</c> section 16).</summary>
    SettlementDelivered,

    /// <summary><c>SETTLEMENT_REFUNDED</c>: the inputs given back when an upgrade started inside a settlement, at its last delivery (CR-0008).</summary>
    SettlementRefunded,

    /// <summary><c>REWARD_GOAL</c>: the coins of a Chronicle goal's reward, paid once when the player claims it (M1-04).</summary>
    RewardGoal,

    /// <summary><c>ORDER_GOODS</c>: the goods a fulfilled merchant order or caravan took from the Trading Post's store (M1-05), negative.</summary>
    OrderGoods,

    /// <summary><c>ORDER_PAYMENT</c>: the coins a fulfilled merchant order or caravan paid into the purse, once (M1-05), positive.</summary>
    OrderPayment,

    /// <summary><c>REFUND_DEMOLISH</c>: the content's share of a demolished building's coins, and a running cycle's inputs given back before they are lost (M1-06), positive.</summary>
    RefundDemolish,

    /// <summary><c>DEMOLISH_GOODS_LOST</c>: the goods a demolish lost with the building, confirmed by the player (M1-06), negative.</summary>
    DemolishGoodsLost,

    /// <summary><c>REFUND_RESEARCH</c>: the content's share of a cancelled research's coins (M1-06), positive.</summary>
    RefundResearch,

    /// <summary>The net reduction of a good when a player restarts the town.</summary>
    RestartDiscarded,

    /// <summary>The net grant restoring the starting purse when a player restarts the town.</summary>
    RestartGrant,

    /// <summary><c>SETTLEMENT_UPKEEP_CONSUMED</c>: whole goods opened to pay for city upkeep.</summary>
    SettlementUpkeepConsumed,
}
