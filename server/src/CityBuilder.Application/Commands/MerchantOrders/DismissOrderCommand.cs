using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.MerchantOrders;

/// <summary>
/// Dismisses a merchant order on the board (<c>core-instructions/05-api-contract.md</c>, <c>POST /api/v1/commands/dismiss-order</c>; the rule
/// is <see cref="MerchantRules.DismissOrder"/>, <c>04</c> sections 8 and 21, M1-05): the slot stays empty for the refill wait. Nothing is paid
/// or moved, so it writes no ledger rows. The caravan can't be dismissed: it leaves at the next day start. <see cref="CommandPipeline"/> runs it.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="Slot">The board slot, from 0.</param>
/// <param name="OrderNumber">The order's number, as the snapshot shows it.</param>
public sealed record DismissOrderCommand(Guid RequestId, int Slot, long OrderNumber) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "dismiss-order";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <summary>Refuses what no city could take (owner directive OD-13): a negative slot, an order number below 1.</summary>
    /// <returns><see langword="null"/>, or what is wrong, starting with the field's name.</returns>
    public string? ValidateShape()
    {
        if (Slot < 0)
        {
            return "slot must be 0 or more.";
        }

        return OrderNumber < 1 ? "orderNumber must be 1 or more: order numbers start at 1." : null;
    }

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => MerchantRules.DismissOrder(city, content, Slot, OrderNumber);

    /// <summary>The merchant of the named order, when the city has it.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.Merchant(city, Slot, OrderNumber);
}
