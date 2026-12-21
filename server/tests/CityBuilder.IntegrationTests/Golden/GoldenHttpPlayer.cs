using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using CityBuilder.Api.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CityBuilder.IntegrationTests.Golden;

/// <summary>
/// A player who plays only over HTTP, as the client will: logged in through dev or guest auth, every later request with that
/// token as <c>Authorization: Bearer</c>, every command with a new request id. Each call fails the test unless the server answers 200, and
/// returns the snapshot as JSON, so a test reads what the client would read.
/// </summary>
internal sealed class GoldenHttpPlayer : IDisposable
{
    /// <summary>The client of the server under test, carrying the player's token.</summary>
    private readonly HttpClient _client;

    /// <summary>Wraps a client that already carries the token.</summary>
    /// <param name="client">The client.</param>
    /// <param name="playerId">The player the token is for.</param>
    private GoldenHttpPlayer(HttpClient client, Guid playerId)
    {
        _client = client;
        PlayerId = playerId;
    }

    /// <summary>The player's id: the <c>sub</c> of the token the login returned.</summary>
    public Guid PlayerId { get; }

    /// <summary>Signs in the test installation through the guest endpoint.</summary>
    /// <param name="server">The current host.</param>
    /// <returns>The authenticated guest.</returns>
    public static async Task<GoldenHttpPlayer> GuestAsync(WebApplicationFactory<Program> server)
    {
        HttpClient client = server.CreateClient();
        using HttpResponseMessage response = await client.PostAsJsonAsync(
            new Uri("/api/v1/auth/guest", UriKind.Relative), new { installSecret = "journey_test_install_0123456789_abcdef" }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        GuestAuthResponse login = (await response.Content.ReadFromJsonAsync<GuestAuthResponse>(TestContext.Current.CancellationToken))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return new GoldenHttpPlayer(client, Guid.Parse(new JsonWebToken(login.AccessToken).Subject));
    }

    /// <summary>Logs the name in; the first login of a name creates the player and the starter city at the server's now.</summary>
    /// <param name="server">The server under test.</param>
    /// <param name="displayName">The dev name.</param>
    /// <returns>The logged-in player.</returns>
    public static async Task<GoldenHttpPlayer> LoginAsync(WebApplicationFactory<Program> server, string displayName)
    {
        HttpClient client = server.CreateClient();
        using HttpResponseMessage response = await client.PostAsJsonAsync(
            new Uri("/api/v1/auth/dev-login", UriKind.Relative), new { displayName }, TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DevLoginResponse login = (await response.Content.ReadFromJsonAsync<DevLoginResponse>(TestContext.Current.CancellationToken))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        return new GoldenHttpPlayer(client, Guid.Parse(new JsonWebToken(login.AccessToken).Subject));
    }

    /// <summary><c>GET /api/v1/city</c>: settles the city to the server's now and returns the snapshot.</summary>
    /// <returns>The snapshot.</returns>
    public async Task<JsonNode> GetCityAsync()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/api/v1/city", UriKind.Relative), TestContext.Current.CancellationToken);
        return await SnapshotOfAsync(response);
    }

    /// <summary><c>POST /api/v1/commands/start-research</c> with a new request id.</summary>
    /// <param name="researchId">The research node.</param>
    /// <returns>The snapshot.</returns>
    public Task<JsonNode> StartResearchAsync(string researchId) =>
        PostAsync("start-research", new { requestId = Guid.NewGuid(), researchId });

    /// <summary><c>POST /api/v1/commands/place-building</c> with a new request id.</summary>
    /// <param name="buildingTypeId">The building type.</param>
    /// <param name="x">The tile's column.</param>
    /// <param name="y">The tile's row.</param>
    /// <returns>The snapshot.</returns>
    public Task<JsonNode> PlaceAsync(string buildingTypeId, int x, int y) =>
        PostAsync("place-building", new { requestId = Guid.NewGuid(), buildingTypeId, x, y });

    /// <summary><c>POST /api/v1/commands/assign-workers</c> with a new request id.</summary>
    /// <param name="buildingId">The building, by its id in the player's city.</param>
    /// <param name="workers">The absolute worker count.</param>
    /// <returns>The snapshot.</returns>
    public Task<JsonNode> AssignWorkersAsync(int buildingId, int workers) =>
        PostAsync("assign-workers", new { requestId = Guid.NewGuid(), buildingId, workers });

    /// <summary><c>POST /api/v1/commands/start-trip</c> with a new request id (CR-0008).</summary>
    /// <param name="sourceId">The building the goods come from.</param>
    /// <param name="targetId">The building they go to.</param>
    /// <param name="itemId">The good.</param>
    /// <param name="amount">The amount in its text form: a preset id, a percentage or a number.</param>
    /// <returns>The snapshot.</returns>
    public Task<JsonNode> StartTripAsync(int sourceId, int targetId, string itemId, string amount) =>
        PostAsync("start-trip", new { requestId = Guid.NewGuid(), sourceId, targetId, itemId, amount });

    /// <summary><c>POST /api/v1/commands/place-roads</c> with a new request id (CR-0008).</summary>
    /// <param name="tiles">The tiles, as (x, y).</param>
    /// <returns>The snapshot.</returns>
    public Task<JsonNode> PlaceRoadsAsync(params (int X, int Y)[] tiles) =>
        PostAsync("place-roads", new { requestId = Guid.NewGuid(), tiles = tiles.Select(tile => new { x = tile.X, y = tile.Y }).ToArray() });

    /// <summary>
    /// <c>POST /api/v1/commands/set-route</c> with a new request id (CR-0008): one slot's route of stops that each take or put one good with a
    /// preset or other amount.
    /// </summary>
    /// <param name="stationId">The courier station.</param>
    /// <param name="slot">The slot, from 1.</param>
    /// <param name="stops">The stops: the building, the action kind (<c>take</c> or <c>put</c>), the good and the amount's text.</param>
    /// <returns>The snapshot.</returns>
    public Task<JsonNode> SetRouteAsync(int stationId, int slot, params (int BuildingId, string Kind, string ItemId, string Amount)[] stops) =>
        PostAsync("set-route", new
        {
            requestId = Guid.NewGuid(),
            stationId,
            slot,
            stops = stops.Select(stop => new { buildingId = stop.BuildingId, actions = new[] { new { kind = stop.Kind, itemId = stop.ItemId, amount = stop.Amount } } }).ToArray(),
        });

    /// <summary><c>POST /api/v1/commands/reenergize-couriers</c> with a new request id (CR-0008).</summary>
    /// <returns>The snapshot.</returns>
    public Task<JsonNode> ReenergizeCouriersAsync() => PostAsync("reenergize-couriers", new { requestId = Guid.NewGuid() });

    /// <summary>Disposes the client.</summary>
    public void Dispose() => _client.Dispose();

    /// <summary>
    /// Sends a command body as JSON to <c>/api/v1/commands/</c><paramref name="command"/> and returns the answer whatever its status, for a
    /// request that may be refused (M0-73).
    /// </summary>
    /// <param name="command">The command's path segment, such as <c>place-building</c>.</param>
    /// <param name="body">The body, serialized as JSON.</param>
    /// <returns>The status and the body (a snapshot, or a problem with its <c>code</c>; null when empty).</returns>
    public async Task<(HttpStatusCode Status, JsonNode? Body)> SendAsync(string command, object body)
    {
        using HttpResponseMessage response = await _client.PostAsJsonAsync(
            new Uri("/api/v1/commands/" + command, UriKind.Relative), body, TestContext.Current.CancellationToken);
        string text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return (response.StatusCode, text.Length == 0 ? null : JsonNode.Parse(text));
    }

    /// <summary>
    /// Sends a JSON text as it is to <c>/api/v1/commands/</c><paramref name="command"/> and returns the answer whatever its status, for a body
    /// no contract type can hold, such as one with a field the server owns (M0-74).
    /// </summary>
    /// <param name="command">The command's path segment.</param>
    /// <param name="json">The body's JSON text.</param>
    /// <returns>The status and the body (null when empty).</returns>
    public async Task<(HttpStatusCode Status, JsonNode? Body)> SendRawAsync(string command, string json)
    {
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using HttpResponseMessage response = await _client.PostAsync(
            new Uri("/api/v1/commands/" + command, UriKind.Relative), content, TestContext.Current.CancellationToken);
        string text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        return (response.StatusCode, text.Length == 0 ? null : JsonNode.Parse(text));
    }

    /// <summary>The status of <c>GET /api/v1/city</c> with this player's token, for a token that may have expired (M0-73).</summary>
    /// <returns>The status.</returns>
    public async Task<HttpStatusCode> GetCityStatusAsync()
    {
        using HttpResponseMessage response = await _client.GetAsync(new Uri("/api/v1/city", UriKind.Relative), TestContext.Current.CancellationToken);
        return response.StatusCode;
    }

    /// <summary>Sends a command body as JSON to <c>/api/v1/commands/</c><paramref name="command"/>.</summary>
    /// <param name="command">The command's path segment.</param>
    /// <param name="body">The body, serialized in camelCase like every request.</param>
    /// <returns>The snapshot.</returns>
    private async Task<JsonNode> PostAsync(string command, object body)
    {
        using HttpResponseMessage response = await _client.PostAsJsonAsync(
            new Uri("/api/v1/commands/" + command, UriKind.Relative), body, TestContext.Current.CancellationToken);
        return await SnapshotOfAsync(response);
    }

    /// <summary>The snapshot in a 200 response; fails the test with the body (a Problem Details names its code) for any other status.</summary>
    /// <param name="response">The response.</param>
    /// <returns>The body as JSON.</returns>
    private static async Task<JsonNode> SnapshotOfAsync(HttpResponseMessage response)
    {
        string body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode} {body}");
        return JsonNode.Parse(body) ?? throw new InvalidOperationException("The body is JSON null.");
    }
}
