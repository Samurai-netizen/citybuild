using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.TownManagement;

/// <summary>
/// Cancels the running research of the acting player's city (<c>05</c>, <c>POST /api/v1/commands/cancel-research</c>, M1-06; the rule is
/// <see cref="CityRules.CancelResearch"/>, <c>25</c>): the slot is free at once and the content's share of its coins comes back
/// (<c>REFUND_RESEARCH</c>). The client names the research, so a cancel meant for one that already finished is <c>RESEARCH_NOT_RUNNING</c>.
/// </summary>
/// <param name="RequestId">The client's id of the command, reused on every retry.</param>
/// <param name="ResearchId">The research to cancel, a research id of the content.</param>
public sealed record CancelResearchCommand(Guid RequestId, string ResearchId) : ICityCommand
{
    /// <summary>The command type stored in the receipt and hashed into the payload: the last segment of the endpoint's path.</summary>
    public const string Type = "cancel-research";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => LedgerReason.RefundResearch;

    /// <summary>Refuses a research id that can't be a content id (OD-13).</summary>
    /// <returns><see langword="null"/>, or what is wrong.</returns>
    public string? ValidateShape() =>
        ContentIds.IsValid(ResearchId) ? null : "researchId must be a content id: " + ContentIds.FormatDescription + ".";

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => CityRules.CancelResearch(city, content, new ResearchId(ResearchId));

    /// <summary>The research node, when the content has it.</summary>
    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.Research(content, ResearchId);
}
