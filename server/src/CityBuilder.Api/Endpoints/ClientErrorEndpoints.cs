using CityBuilder.Api.Contracts;
using CityBuilder.Api.Errors;
using CityBuilder.Api.Http;
using CityBuilder.Application.Operations;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CityBuilder.Api.Endpoints;

/// <summary>
/// The client diagnostics endpoint under <c>/api/v1/client-errors</c> (M1-13 part C, <c>core-instructions/05-api-contract.md</c>):
/// accepts bounded, personal-data-free error reports from authenticated clients under a dedicated per-player rate limit.
/// </summary>
public static class ClientErrorEndpoints
{
    /// <summary>Maps <c>POST /client-errors</c> on the authenticated <c>/api/v1</c> route group.</summary>
    /// <param name="api">The <c>/api/v1</c> route group.</param>
    /// <returns>The endpoint's route handler builder.</returns>
    public static RouteHandlerBuilder MapClientErrors(this RouteGroupBuilder api) =>
        api.MapPost("/client-errors", RecordAsync).RequireRateLimit(RateLimitClass.ClientErrors);

    /// <summary>Validates and stores one bounded client error report without personal data.</summary>
    /// <param name="request">The JSON request body.</param>
    /// <param name="recordClientError">The validation and persistence use case.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns><c>202 Accepted</c> when stored, or <c>400 Bad Request</c> ProblemDetails with <c>INVALID_ARGUMENT</c>.</returns>
    private static async Task<Results<Accepted, ProblemHttpResult>> RecordAsync(
        ClientErrorRequest? request,
        RecordClientError recordClientError,
        CancellationToken cancellationToken)
    {
        if (request is null)
        {
            return ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail("A JSON error report body is required."));
        }

        string? error = await recordClientError.ExecuteAsync(
            new ClientErrorInput(
                request.ClientVersion,
                request.Platform,
                request.ErrorType,
                request.Message,
                request.StackTrace,
                request.Context),
            cancellationToken);

        return error is null
            ? TypedResults.Accepted((string?)null)
            : ApiProblem.Of(ErrorCatalogue.InvalidArgument.WithDetail(error));
    }
}
