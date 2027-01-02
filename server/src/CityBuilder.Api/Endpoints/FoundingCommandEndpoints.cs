using CityBuilder.Api.Contracts;
using CityBuilder.Api.Errors;
using CityBuilder.Application.Commands;
using CityBuilder.Application.Commands.Founding;
using CityBuilder.Application.Commands.TransferWorkers;
using CityBuilder.Application.Content;
using CityBuilder.Application.Players;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using HttpJsonOptions = Microsoft.AspNetCore.Http.Json.JsonOptions;

namespace CityBuilder.Api.Endpoints;

/// <summary>Maps the founding-city commands through the shared command pipeline.</summary>
public static partial class CommandEndpoints
{
    /// <summary>Registers founding commands in the authenticated, rate-limited command group.</summary>
    private static void MapFoundingCommands(RouteGroupBuilder commands)
    {
        commands.MapPost("/transfer-workers", TransferWorkersAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
        commands.MapPost("/cancel-research-plan", CancelResearchPlanAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
        commands.MapPost("/transform-town-hall", TransformTownHallAsync).Produces<CitySnapshot>(StatusCodes.Status200OK, "application/json");
    }

    /// <summary>Applies an explicit cancellation of the named research pair.</summary>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> CancelResearchPlanAsync(
        CancelResearchPlanRequest? request,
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

        return await ExecuteAsync(new CancelResearchPlanCommand(request.RequestId, request.ResearchId ?? string.Empty,
            request.PreparedResearchId ?? string.Empty), player, pipeline, content, json, loggers, cancellationToken);
    }

    /// <summary>Applies the player's choice of the permanent Town Hall.</summary>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> TransformTownHallAsync(
        TransformTownHallRequest? request,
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

        return await ExecuteAsync(new TransformTownHallCommand(request.RequestId), player, pipeline, content, json, loggers, cancellationToken);
    }

    /// <summary>Applies an atomic staffing plan validated against its source snapshot version.</summary>
    private static async Task<Results<ContentHttpResult, ProblemHttpResult>> TransferWorkersAsync(
        TransferWorkersRequest? request,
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

        var command = new TransferWorkersCommand(
            request.RequestId, request.ExpectedStateVersion, MapAssignments(request.Assignments), MapAssignments(request.Crews));
        return await ExecuteAsync(command, player, pipeline, content, json, loggers, cancellationToken);
    }

    /// <summary>Preserves null lists and rows so the pre-lock command validator can refuse them.</summary>
    private static WorkerAssignment?[]? MapAssignments(IReadOnlyList<WorkerAssignmentRequest?>? assignments) =>
        assignments?.Select(row => row is null ? null : new WorkerAssignment(row.BuildingId, row.Workers)).ToArray();
}
