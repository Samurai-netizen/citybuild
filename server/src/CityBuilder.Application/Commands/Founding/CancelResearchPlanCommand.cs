using CityBuilder.Application.Metrics;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.Founding;

/// <summary>Cancels an active research project and its named dependent preparation together.</summary>
/// <param name="RequestId">The retry key.</param>
/// <param name="ResearchId">The active research the player chose to cancel.</param>
/// <param name="PreparedResearchId">The dependent research the player also confirmed cancelling.</param>
public sealed record CancelResearchPlanCommand(Guid RequestId, string ResearchId, string PreparedResearchId) : ICityCommand
{
    /// <summary>The command name for the route, receipt and metrics.</summary>
    public const string Type = "cancel-research-plan";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => LedgerReason.RefundResearch;

    /// <inheritdoc />
    public string? ValidateShape() =>
        ContentIds.IsValid(ResearchId) && ContentIds.IsValid(PreparedResearchId) && ResearchId != PreparedResearchId
            ? null : "researchId and preparedResearchId must be two distinct content ids.";

    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => CommandEvents.Research(content, ResearchId);

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) =>
        CityRules.CancelResearch(city, content, new ResearchId(ResearchId), new ResearchId(PreparedResearchId));
}
