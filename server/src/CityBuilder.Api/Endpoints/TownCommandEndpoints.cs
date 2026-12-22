using CityBuilder.Api.Contracts;
using CityBuilder.Api.Errors;
using CityBuilder.Application.Commands;
using CityBuilder.Application.Commands.TownManagement;
using CityBuilder.Application.Content;
using CityBuilder.Application.Players;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace CityBuilder.Api.Endpoints;

/// <summary>The town-management commands of the <c>/commands</c> group (M1-06): rename, move, demolish, decorations, cancel research.</summary>
public static partial class CommandEndpoints
{
    /// <summary>Maps the town-management commands on the <c>/commands</c> group, each with the snapshot as its 200 body.</summary>
    /// <param name="commands">The <c>/commands</c> group.</param>
    private static void MapTownCommands(RouteGroupBuilder commands)
    {
        commands.MapPost("/restart-city", RestartCityAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
        commands.MapPost("/rename-city", RenameCityAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
        commands.MapPost("/move-building", MoveBuildingAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
        commands.MapPost("/demolish-building", DemolishBuildingAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
        commands.MapPost("/place-decoration", PlaceDecorationAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
        commands.MapPost("/put-away-decoration", PutAwayDecorationAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
        commands.MapPost("/cancel-research", CancelResearchAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
    }

    /// <summary>
    /// Names the acting player's town (<see cref="RenameCityCommand"/>, M1-06). A body with an unknown property, a missing field or a value of the wrong type is refused by the binding (400) before
    /// anything runs.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="player">The acting player, from the access token.</param>
    /// <param name="pipeline">Runs the command.</param>
    /// <param name="content">The server's content, for the snapshot.</param>
    /// <param name="json">The HTTP JSON settings, so the snapshot reads as <c>GET /city</c>'s.</param>
    /// <param name="loggers">Gives the logger of the command lines.</param>
    /// <param name="cancellationToken">The request's cancellation; nothing is committed then.</param>
    /// <returns>200 with the snapshot, or Problem Details.</returns>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> RenameCityAsync(
        RenameCityRequest? request,
        ICurrentPlayer player,
        CommandPipeline pipeline,
        IContentProvider content,
        IOptions<HttpJsonOptions> json,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (request is null || request.Name is null)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("The body must be a JSON object with a name."));
        }

        var command = new RenameCityCommand(request.RequestId, request.Name);
        return await ExecuteAsync(command, player, pipeline, content, json, loggers, cancellationToken);
    }

    /// <summary>
    /// Moves a building of the acting player's city to another tile (<see cref="MoveBuildingCommand"/>, M1-06). A body with an unknown property, a missing field or a value of the wrong type is refused by the binding (400) before
    /// anything runs.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="player">The acting player, from the access token.</param>
    /// <param name="pipeline">Runs the command.</param>
    /// <param name="content">The server's content, for the snapshot.</param>
    /// <param name="json">The HTTP JSON settings, so the snapshot reads as <c>GET /city</c>'s.</param>
    /// <param name="loggers">Gives the logger of the command lines.</param>
    /// <param name="cancellationToken">The request's cancellation; nothing is committed then.</param>
    /// <returns>200 with the snapshot, or Problem Details.</returns>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> MoveBuildingAsync(
        MoveBuildingRequest? request,
        ICurrentPlayer player,
        CommandPipeline pipeline,
        IContentProvider content,
        IOptions<HttpJsonOptions> json,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("The body must be a JSON object."));
        }

        var command = new MoveBuildingCommand(request.RequestId, request.BuildingId, request.X, request.Y);
        return await ExecuteAsync(command, player, pipeline, content, json, loggers, cancellationToken);
    }

    /// <summary>
    /// Demolishes a building of the acting player's city (<see cref="DemolishBuildingCommand"/>, M1-06). A body with an unknown property, a missing field or a value of the wrong type is refused by the binding (400) before
    /// anything runs.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="player">The acting player, from the access token.</param>
    /// <param name="pipeline">Runs the command.</param>
    /// <param name="content">The server's content, for the snapshot.</param>
    /// <param name="json">The HTTP JSON settings, so the snapshot reads as <c>GET /city</c>'s.</param>
    /// <param name="loggers">Gives the logger of the command lines.</param>
    /// <param name="cancellationToken">The request's cancellation; nothing is committed then.</param>
    /// <returns>200 with the snapshot, or Problem Details.</returns>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> DemolishBuildingAsync(
        DemolishBuildingRequest? request,
        ICurrentPlayer player,
        CommandPipeline pipeline,
        IContentProvider content,
        IOptions<HttpJsonOptions> json,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("The body must be a JSON object."));
        }

        var command = new DemolishBuildingCommand(request.RequestId, request.BuildingId, request.ConfirmLoss);
        return await ExecuteAsync(command, player, pipeline, content, json, loggers, cancellationToken);
    }

    /// <summary>
    /// Places an owned decoration on a tile of the acting player's city (<see cref="PlaceDecorationCommand"/>, M1-06). A body with an unknown property, a missing field or a value of the wrong type is refused by the binding (400) before
    /// anything runs.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="player">The acting player, from the access token.</param>
    /// <param name="pipeline">Runs the command.</param>
    /// <param name="content">The server's content, for the snapshot.</param>
    /// <param name="json">The HTTP JSON settings, so the snapshot reads as <c>GET /city</c>'s.</param>
    /// <param name="loggers">Gives the logger of the command lines.</param>
    /// <param name="cancellationToken">The request's cancellation; nothing is committed then.</param>
    /// <returns>200 with the snapshot, or Problem Details.</returns>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> PlaceDecorationAsync(
        PlaceDecorationRequest? request,
        ICurrentPlayer player,
        CommandPipeline pipeline,
        IContentProvider content,
        IOptions<HttpJsonOptions> json,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("The body must be a JSON object."));
        }

        var command = new PlaceDecorationCommand(request.RequestId, request.DecorationId ?? string.Empty, request.X, request.Y);
        return await ExecuteAsync(command, player, pipeline, content, json, loggers, cancellationToken);
    }

    /// <summary>
    /// Puts a placed decoration of the acting player's city away (<see cref="PutAwayDecorationCommand"/>, M1-06). A body with an unknown property, a missing field or a value of the wrong type is refused by the binding (400) before
    /// anything runs.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="player">The acting player, from the access token.</param>
    /// <param name="pipeline">Runs the command.</param>
    /// <param name="content">The server's content, for the snapshot.</param>
    /// <param name="json">The HTTP JSON settings, so the snapshot reads as <c>GET /city</c>'s.</param>
    /// <param name="loggers">Gives the logger of the command lines.</param>
    /// <param name="cancellationToken">The request's cancellation; nothing is committed then.</param>
    /// <returns>200 with the snapshot, or Problem Details.</returns>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> PutAwayDecorationAsync(
        PutAwayDecorationRequest? request,
        ICurrentPlayer player,
        CommandPipeline pipeline,
        IContentProvider content,
        IOptions<HttpJsonOptions> json,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("The body must be a JSON object."));
        }

        var command = new PutAwayDecorationCommand(request.RequestId, request.X, request.Y);
        return await ExecuteAsync(command, player, pipeline, content, json, loggers, cancellationToken);
    }

    /// <summary>
    /// Cancels the running research of the acting player's city (<see cref="CancelResearchCommand"/>, M1-06). A body with an unknown property, a missing field or a value of the wrong type is refused by the binding (400) before
    /// anything runs.
    /// </summary>
    /// <param name="request">The body, or <see langword="null"/> when there is none.</param>
    /// <param name="player">The acting player, from the access token.</param>
    /// <param name="pipeline">Runs the command.</param>
    /// <param name="content">The server's content, for the snapshot.</param>
    /// <param name="json">The HTTP JSON settings, so the snapshot reads as <c>GET /city</c>'s.</param>
    /// <param name="loggers">Gives the logger of the command lines.</param>
    /// <param name="cancellationToken">The request's cancellation; nothing is committed then.</param>
    /// <returns>200 with the snapshot, or Problem Details.</returns>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> CancelResearchAsync(
        CancelResearchRequest? request,
        ICurrentPlayer player,
        CommandPipeline pipeline,
        IContentProvider content,
        IOptions<HttpJsonOptions> json,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("The body must be a JSON object."));
        }

        var command = new CancelResearchCommand(request.RequestId, request.ResearchId ?? string.Empty);
        return await ExecuteAsync(command, player, pipeline, content, json, loggers, cancellationToken);
    }
    /// <summary>Restarts the authenticated town using the same lock, ledger and receipt as other city commands.</summary>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> RestartCityAsync(
        RestartCityRequest? request,
        ICurrentPlayer player,
        CommandPipeline pipeline,
        IContentProvider content,
        IOptions<HttpJsonOptions> json,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("The body must be a JSON object."));
        }

        return await ExecuteAsync(new RestartCityCommand(request.RequestId, request.Confirm), player, pipeline, content, json, loggers, cancellationToken);
    }
}
