using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.MerchantOrders;

/// <summary>
/// Fulfils a merchant order on the board, or the caravan in town, from one Trading Post's store (<c>core-instructions/05-api-contract.md</c>,
/// <c>POST /api/v1/commands/fulfil-order</c>; the rules are <see cref="MerchantRules.FulfilOrder"/> and <see cref="MerchantRules.FulfilCaravan"/>,
/// <c>04</c> sections 8 and 21, M1-05). The goods leave under <c>ORDER_GOODS</c> and the price comes in under <c>ORDER_PAYMENT</c>, once. The
/// data names the order (its slot, or none for the caravan, and its number) and the Trading Post; the goods, the price and the decoration
/// come from the city. <see cref="CommandPipeline"/> runs it.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="BuildingId">The Trading Post whose store gives the goods.</param>
/// <param name="Slot">The board slot, from 0; null for the caravan.</param>
/// <param name="OrderNumber">The order's (or caravan's) number, as the snapshot shows it.</param>
public sealed record FulfilOrderCommand(Guid RequestId, int BuildingId, int? Slot, long OrderNumber) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "fulfil-order";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <summary><c>ORDER_GOODS</c>: the rule names the order's goods as spent.</summary>
    public LedgerReason? CostReason => LedgerReason.OrderGoods;

    /// <summary><c>ORDER_PAYMENT</c>: the rule names the price as refunded currency, which the ledger writes as a gain.</summary>
    public LedgerReason? RefundReason => LedgerReason.OrderPayment;

    /// <summary>
    /// Refuses what no city could take (owner directive OD-13): a building id or order number below 1, a negative slot. Whether the slot
    /// holds that order and the building is a working Trading Post with the goods is the rule's.
    /// </summary>
    /// <returns><see langword="null"/>, or what is wrong, starting with the field's name.</returns>
    public string? ValidateShape()
    {
        if (BuildingId < 1)
        {
            return "buildingId must be 1 or more: building ids start at 1.";
        }

        if (Slot < 0)
        {
            return "slot must be 0 or more, or null for the caravan.";
        }

        return OrderNumber < 1 ? "orderNumber must be 1 or more: order numbers start at 1." : null;
    }

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => Slot is int slot
        ? MerchantRules.FulfilOrder(city, content, BuildingId, slot, OrderNumber)
        : MerchantRules.FulfilCaravan(city, content, BuildingId, OrderNumber);

    /// <summary>The merchant of the named order, when the city has it.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.Merchant(city, Slot, OrderNumber);
}
