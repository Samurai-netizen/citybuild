using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.SetStockpile;

/// <summary>Sets the ordinary sale mode of a finished Trading Post through the city command pipeline (CR-0028).</summary>
/// <param name="RequestId">The client's command id, reused on retries.</param>
/// <param name="BuildingId">The Trading Post's id in this city.</param>
/// <param name="Stockpile">Whether to wait for full input stock before each ordinary sale.</param>
public sealed record SetStockpileCommand(Guid RequestId, int BuildingId, bool Stockpile) : ICityCommand
{
    /// <summary>The command path segment and receipt type.</summary>
    public const string Type = "set-stockpile";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <inheritdoc />
    public string? ValidateShape() => BuildingId < 1 ? "buildingId must be a building id: an integer of at least 1." : null;

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => CityRules.SetStockpile(city, content, BuildingId, Stockpile);

    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.BuildingTypeOf(city, BuildingId);
}
