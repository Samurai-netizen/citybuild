using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.TransferWorkers;

/// <summary>Changes building staff and construction crews together from a single founding-city snapshot.</summary>
/// <param name="RequestId">The command id, reused on retries.</param>
/// <param name="ExpectedStateVersion">The version of the snapshot the requested staffing was based on.</param>
/// <param name="Assignments">The desired counts for regular building jobs.</param>
/// <param name="Crews">The desired counts for construction and upgrade crews.</param>
public sealed record TransferWorkersCommand(
    Guid RequestId, long ExpectedStateVersion, IReadOnlyList<WorkerAssignment?>? Assignments, IReadOnlyList<WorkerAssignment?>? Crews)
    : ICityCommand
{
    /// <summary>The receipt and metrics name of the workforce command.</summary>
    public const string Type = "transfer-workers";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => LedgerReason.RefundUpgrade;

    /// <inheritdoc />
    public string? ValidateShape()
    {
        if (ExpectedStateVersion < 0)
        {
            return "expectedStateVersion must be a nonnegative integer.";
        }

        if (Assignments is null || Crews is null || (Assignments.Count == 0 && Crews.Count == 0))
        {
            return "assignments and crews must be arrays with at least one assignment overall.";
        }

        return ValidateTargets(Assignments, "assignments") ?? ValidateTargets(Crews, "crews");
    }

    /// <inheritdoc />
    public string? ValidateOnContent(GameContent content) =>
        content.Founding is null ? "Workforce transfers require a founding city." : null;

    /// <inheritdoc />
    public bool MatchesStateVersion(long stateVersion) => ExpectedStateVersion == stateVersion;

    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => null;

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) =>
        CityRules.TransferWorkers(city, content, Targets(Assignments), Targets(Crews));

    /// <summary>Checks every target once per role before taking the city lock.</summary>
    private static string? ValidateTargets(IReadOnlyList<WorkerAssignment?> targets, string field)
    {
        var seen = new HashSet<int>();
        foreach (WorkerAssignment? target in targets)
        {
            if (target is not { BuildingId: > 0, Workers: >= 0 })
            {
                return $"{field} must contain building ids of at least 1 and nonnegative worker counts.";
            }

            if (!seen.Add(target.BuildingId))
            {
                return $"{field} must name each building id at most once.";
            }
        }

        return null;
    }

    /// <summary>Converts a shape-validated list to the engine's assignment pairs.</summary>
    private static (int BuildingId, int Workers)[] Targets(IReadOnlyList<WorkerAssignment?>? targets)
    {
        // ValidateShape rejects a missing list and null entries before the pipeline applies this command.
        return targets!.Select(target => (target!.BuildingId, target.Workers)).ToArray();
    }
}
