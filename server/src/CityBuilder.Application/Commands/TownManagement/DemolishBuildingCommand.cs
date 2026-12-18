using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.TownManagement;

/// <summary>
/// Demolishes a building of the acting player's city (<c>05</c>, <c>POST /api/v1/commands/demolish-building</c>, M1-06; the rule is
/// <see cref="CityRules.DemolishBuilding"/>). The content's share of its coins comes back (<c>REFUND_DEMOLISH</c>, with a running cycle's
/// inputs); the goods that go with it are lost (<c>DEMOLISH_GOODS_LOST</c>), only when the player confirmed it, else <c>GOODS_INSIDE</c>.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="BuildingId">The building's id in the city.</param>
/// <param name="ConfirmLoss">Whether the player confirmed losing the goods inside.</param>
public sealed record DemolishBuildingCommand(Guid RequestId, int BuildingId, bool ConfirmLoss) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "demolish-building";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => LedgerReason.DemolishGoodsLost;

    /// <inheritdoc />
    public LedgerReason? RefundReason => LedgerReason.RefundDemolish;

    /// <summary>Refuses an id below 1, which no city has (OD-13).</summary>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateShape() => BuildingId >= 1 ? null : "buildingId must be a building id: an integer of at least 1.";

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => CityRules.DemolishBuilding(city, content, BuildingId, ConfirmLoss);

    /// <summary>The type of the building to demolish, when the city has it.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.BuildingTypeOf(city, BuildingId);
}
