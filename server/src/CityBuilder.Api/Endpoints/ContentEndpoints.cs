using CityBuilder.Api.Contracts;
using CityBuilder.Api.Http;
using CityBuilder.Api.Time;
using CityBuilder.Application.Content;
using CityBuilder.Application.Players;
using CityBuilder.Simulation.Content;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CityBuilder.Api.Endpoints;

/// <summary>The content endpoint under <c>/api/v1</c> (core-instructions/05-api-contract.md).</summary>
public static class ContentEndpoints
{
    /// <summary>Maps <c>GET /content</c> on the <c>/api/v1</c> group, which requires an access token.</summary>
    /// <param name="api">The <c>/api/v1</c> route group.</param>
    /// <returns>The endpoint's builder.</returns>
    public static RouteHandlerBuilder MapContent(this RouteGroupBuilder api) => api.MapGet("/content", GetContentAsync).RequireRateLimit(RateLimitClass.Content);

    /// <summary>
    /// Answers with the catalog selected by the authenticated city's version when the server supports more than one version.
    /// Only the version is read and the city is never locked or settled. The response's
    /// <c>rules.timeScale</c> is the server clock's (<see cref="ServerClock.TimeScaleOf"/>): above 1 only on a Development server with a fast clock.
    /// </summary>
    /// <param name="player">The acting player, from the token.</param>
    /// <param name="cities">The read-only query for the stored content version.</param>
    /// <param name="content">The server's content.</param>
    /// <param name="clock">The server clock, for its time scale.</param>
    /// <param name="cancellationToken">Cancels the version read.</param>
    /// <returns>200 with the content.</returns>
    private static async Task<Ok<ContentResponse>> GetContentAsync(
        ICurrentPlayer player, ICityContentVersionReader cities, IContentProvider content, TimeProvider clock, CancellationToken cancellationToken)
    {
        GameContent catalog = content.Catalogs.Count == 1 && content.Content.Founding is null
            ? content.Content
            : content.ForCity(await cities.ReadAsync(player.PlayerId, cancellationToken));
        return TypedResults.Ok(ContentResponseMapper.ToResponse(catalog, ServerClock.TimeScaleOf(clock)));
    }
}
