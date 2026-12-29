using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.UpgradeBuilding;

/// <summary>
/// Supplies a waiting upgrade from its own building's store. The server calculates the contribution
/// after settlement and records it as part of the upgrade cost.
/// <see cref="CommandPipeline"/> runs the command.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="BuildingId">The waiting upgrade's building ID in the city.</param>
public sealed record SupplyUpgradeFromLocalStockCommand(Guid RequestId, int BuildingId) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "supply-upgrade-from-local-stock";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => LedgerReason.CostUpgrade;

    /// <inheritdoc />
    public LedgerReason? RefundReason => LedgerReason.RefundUpgrade;

    /// <summary>
    /// Refuses an id below 1, which no city has (ids count from 1 in each city), so such a request never locks or settles the city (owner
    /// directive OD-13). An id of 1 or more is looked up in the acting player's city only: one it doesn't have (one only another city has)
    /// is the rule's <c>BUILDING_NOT_FOUND</c>.
    /// </summary>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateShape() => BuildingId >= 1 ? null : "buildingId must be a building id: an integer of at least 1.";

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => CityRules.SupplyUpgradeFromLocalStock(city, content, BuildingId);

    /// <summary>The type of the building to upgrade, when the city has it.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.BuildingTypeOf(city, BuildingId);
}
