using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.TownManagement;

/// <summary>
/// Places one of the decorations the acting player's city owns (<c>05</c>, <c>POST /api/v1/commands/place-decoration</c>, M1-06; the rule
/// is <see cref="DecorationRules.PlaceDecoration"/>): never more than the city owns and has not placed. Free; a decoration gives nothing.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="DecorationId">The decoration's content id.</param>
/// <param name="X">The tile's column.</param>
/// <param name="Y">The tile's row.</param>
public sealed record PlaceDecorationCommand(Guid RequestId, string DecorationId, int X, int Y) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "place-decoration";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <summary>Refuses a decoration id that can't be a content id and a negative tile (OD-13).</summary>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateShape()
    {
        if (!ContentIds.IsValid(DecorationId))
        {
            return "decorationId must be a content id: " + ContentIds.FormatDescription + ".";
        }

        return X >= 0 && Y >= 0 ? null : "x and y must not be negative: the grid starts at 0.";
    }

    /// <summary>Refuses a tile past the map. An unknown decoration, terrain and land are the rule's.</summary>
    /// <param name="content">The content the server runs.</param>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateOnContent(GameContent content) => TownManagementChecks.OffMap(content, X, Y);

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) =>
        DecorationRules.PlaceDecoration(city, content, new DecorationId(DecorationId), X, Y);

    /// <summary>The decoration, when the content has it.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.Decoration(content, DecorationId);
}
