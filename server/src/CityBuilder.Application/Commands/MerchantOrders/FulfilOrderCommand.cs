using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.MerchantOrders;

/// <summary>Fulfils a merchant order or the caravan (red stub, M1-05).</summary>
/// <param name="RequestId">The request id.</param>
/// <param name="BuildingId">The Trading Post.</param>
/// <param name="Slot">The slot, or null for the caravan.</param>
/// <param name="OrderNumber">The order number.</param>
public sealed record FulfilOrderCommand(Guid RequestId, int BuildingId, int? Slot, long OrderNumber) : ICityCommand
{
    /// <summary>The command type stored in the receipt.</summary>
    public const string Type = "fulfil-order";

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
