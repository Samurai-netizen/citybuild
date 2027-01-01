using CityBuilder.Application.Commands.Roads;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Commands;

/// <summary>Replaces the ordered queue of the acting player's survey office.</summary>
/// <param name="RequestId">The retry key.</param>
/// <param name="BuildingId">The survey office in the acting player's city.</param>
/// <param name="Tiles">The complete ordered queue, or empty to clear it.</param>
public sealed record SetSurveyCommand(Guid RequestId, int BuildingId, IReadOnlyList<CommandTile?>? Tiles) : ICityCommand
{
    /// <summary>The endpoint's final path segment and receipt type.</summary>
    public const string Type = "set-survey";

    /// <inheritdoc />
    public string CommandType => Type;

    /// <inheritdoc />
    public LedgerReason? CostReason => null;

    /// <inheritdoc />
    public LedgerReason? RefundReason => null;

    /// <inheritdoc />
    public string? ValidateShape()
    {
        if (BuildingId < 1 || Tiles is null || Tiles.Count > SurveyDefinition.MaximumQueueLength)
        {
            return "A survey office id and a valid tile list are required.";
        }

        return Tiles.Count == 0 ? null : RoadTileList.ValidateShape(Tiles);
    }

    /// <summary>Refuses coordinates no city can survey before opening a transaction.</summary>
    public string? ValidateOnContent(GameContent content)
    {
        if (content.Map?.Survey is not SurveyDefinition survey)
        {
            return "This map does not support tile discovery.";
        }

        return Tiles!.Any(tile => tile!.X >= content.Rules.GridWidth || tile.Y >= survey.SurveyableRows
                || content.TerrainAt(tile.X, tile.Y) == Terrain.Water)
            ? "Survey tiles must be within the discovery frontier bounds and on land."
            : null;
    }

    /// <inheritdoc />
    public MutationResult Apply(CityState city, GameContent content) =>
        SurveyRules.SetQueue(city, content, BuildingId, Tiles!.Select(tile => new SurveyTile(tile!.X, tile.Y)).ToArray());

    /// <inheritdoc />
    public string? EventDetail(CityState city, GameContent content) => null;
}
