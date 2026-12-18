using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.TownManagement;

/// <summary>
/// Moves a building of the acting player's city to another tile (<c>05</c>, <c>POST /api/v1/commands/move-building</c>, M1-06; the rule is
/// <see cref="CityRules.MoveBuilding"/>). Free (<c>22</c>); the building keeps its level, store and progress.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="BuildingId">The building's id in the city.</param>
/// <param name="X">The new tile's column.</param>
/// <param name="Y">The new tile's row.</param>
public sealed record MoveBuildingCommand(Guid RequestId, int BuildingId, int X, int Y) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "move-building";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <summary>Refuses an id below 1 and a negative tile, which no city has (OD-13).</summary>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateShape()
    {
        if (BuildingId < 1)
        {
            return "buildingId must be a building id: an integer of at least 1.";
        }

        return X >= 0 && Y >= 0 ? null : "x and y must not be negative: the grid starts at 0.";
    }

    /// <summary>Refuses a tile past the map, which no city has. Terrain and land are the rule's (they depend on the building and the city).</summary>
    /// <param name="content">The content the server runs.</param>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateOnContent(GameContent content) => TownManagementChecks.OffMap(content, X, Y);

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => CityRules.MoveBuilding(city, content, BuildingId, X, Y);

    /// <summary>The type of the building to move, when the city has it.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.BuildingTypeOf(city, BuildingId);
}
