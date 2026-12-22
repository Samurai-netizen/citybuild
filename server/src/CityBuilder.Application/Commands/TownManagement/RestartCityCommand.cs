using CityBuilder.Application.Cities;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands.TownManagement;

/// <summary>Replaces the acting player's town progression with a fresh start through the audited command pipeline.</summary>
/// <param name="RequestId">The retry id of this restart.</param>
/// <param name="Confirm">An explicit confirmation of permanent loss of the current town's progression.</param>
public sealed record RestartCityCommand(Guid RequestId, bool Confirm) : ICityCommand
{
    /// <summary>The endpoint's final segment and receipt type.</summary>
    public const string Type = "restart-city";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => LedgerReason.RestartDiscarded;

    /// <inheritdoc />
    public LedgerReason? RefundReason => LedgerReason.RestartGrant;

    /// <inheritdoc />
    public string? ValidateShape() => Confirm ? null : "confirm must be true to restart the town.";

    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => null;

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) => Confirm
        ? CityFactory.Restart(city, content, checked(city.Orders.ClockOriginUnixSec + city.Clock))
        : MutationResult.Rejected(MutationErrorCode.InvalidArgument);

    /// <inheritdoc />
    public MutationResult ApplyTo(CityAggregate city, GameContent content, DateTimeOffset now)
    {
        if (!Confirm)
        {
            return MutationResult.Rejected(MutationErrorCode.InvalidArgument);
        }

        MutationResult result = CityFactory.Restart(city.State, content, now.ToUnixTimeSeconds());
        city.ForgetRestartedResearch();
        return result;
    }
}
