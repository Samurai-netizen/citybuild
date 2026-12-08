using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.TownManagement;

/// <summary>
/// Puts a placed decoration of the acting player's city away (<c>05</c>, <c>POST /api/v1/commands/put-away-decoration</c>, M1-06; the rule is
/// <see cref="DecorationRules.PutAwayDecoration"/>): it goes back to the owned ones, free (<c>22</c>). Moving one is put away, then place.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="X">The decoration's tile column.</param>
/// <param name="Y">The decoration's tile row.</param>
public sealed record PutAwayDecorationCommand(Guid RequestId, int X, int Y) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "put-away-decoration";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <summary>Refuses a negative tile (OD-13).</summary>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateShape() => X >= 0 && Y >= 0 ? null : "x and y must not be negative: the grid starts at 0.";

    /// <summary>Refuses a tile past the map.</summary>
    /// <param name="content">The content the server runs.</param>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateOnContent(GameContent content) => TownManagementChecks.OffMap(content, X, Y);

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => DecorationRules.PutAwayDecoration(city, content, X, Y);

    /// <summary>None: the command names a tile, not a content id.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => null;
}
