using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.Founding;

/// <summary>Chooses the existing founding Hall's permanent form after the city earns its Charter.</summary>
/// <param name="RequestId">The retry key.</param>
public sealed record TransformTownHallCommand(Guid RequestId) : ICityCommand
{
    /// <summary>The command name for the route, receipt and metrics.</summary>
    public const string Type = "transform-town-hall";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <inheritdoc />
    public string? ValidateShape() => null;

    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => null;

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => CityRules.TransformTownHall(city, content);
}
