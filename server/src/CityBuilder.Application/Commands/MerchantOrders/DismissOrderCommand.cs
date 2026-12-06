using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.MerchantOrders;

/// <summary>Dismisses a merchant order (red stub, M1-05).</summary>
/// <param name="RequestId">The request id.</param>
/// <param name="Slot">The slot.</param>
/// <param name="OrderNumber">The order number.</param>
public sealed record DismissOrderCommand(Guid RequestId, int Slot, long OrderNumber) : ICityCommand
{
    /// <summary>The command type stored in the receipt.</summary>
    public const string Type = "dismiss-order";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => throw new NotImplementedException();

    /// <inheritdoc />
    public LedgerReason? RefundReason => throw new NotImplementedException();

    /// <inheritdoc />
    public string? ValidateShape() => throw new NotImplementedException();

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => throw new NotImplementedException();

    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => throw new NotImplementedException();
}
