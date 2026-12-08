using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.TownManagement;

/// <summary>
/// Names the acting player's town (<c>core-instructions/05-api-contract.md</c>, <c>POST /api/v1/commands/rename-city</c>, M1-06; the rule is
/// <see cref="CityRules.NameTown"/>). Free; renaming again replaces the name. A name the content's rules refuse can never become valid, so
/// it is refused before the lock (OD-13) with the rule in the detail; the client checks the same rules as the player types.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="Name">The new name, as typed (nothing is trimmed).</param>
public sealed record RenameCityCommand(Guid RequestId, string Name) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "rename-city";

    /// <summary>The longest name any content may allow (the <c>town_name</c> column; <c>04</c> §14).</summary>
    private const int _mostLength = 40;

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <summary>Refuses a missing name and one longer than any content allows (40 characters), before anything else reads it.</summary>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateShape()
    {
        if (Name is null)
        {
            return "name is required.";
        }

        return Name.Length <= _mostLength ? null : $"name must have at most {_mostLength} characters.";
    }

    /// <summary>The server's content's town-name rules (<see cref="TownNameRules"/>): the first rule the name breaks, as a sentence.</summary>
    /// <param name="content">The content the server runs.</param>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateOnContent(GameContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        TownNameDefinition? rules = content.TownName;
        return TownNameRules.Check(content, Name) switch
        {
            null => null,
            TownNameError.Unavailable => "name can't be set: this content names no town.",
            TownNameError.TooShort => $"name is too short: at least {rules!.MinLength} characters.",
            TownNameError.TooLong => $"name is too long: at most {rules!.MaxLength} characters.",
            TownNameError.InvalidCharacter => "name may hold only letters, digits and single spaces, hyphens or apostrophes between them.",
            _ => "name holds a word that is not allowed.",
        };
    }

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => CityRules.NameTown(city, content, Name);

    /// <summary>None: the name is text the player typed, which never goes into <c>player_events</c> (<c>07</c>).</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => null;
}
