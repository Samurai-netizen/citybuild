using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using CityBuilder.IntegrationTests.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>
/// What a game endpoint answers a request without a working access token (<c>core-instructions/05-api-contract.md</c>, errors): 401 with a
/// Problem Details body whose <c>code</c> is <c>AUTHENTICATION_REQUIRED</c>, read as raw JSON. The token checks themselves are
/// <see cref="AuthenticationTests"/>'; these prove the answer a client gets from the real endpoints. In memory, no Docker.
/// </summary>
/// <param name="factory">The in-memory server.</param>
public sealed class UnauthenticatedContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The game endpoints that read an access token.</summary>
    public static TheoryData<string> Paths => new() { "/api/v1/content", "/api/v1/city" };

    /// <summary>The player the hand-built tokens are for.</summary>
    private static readonly Guid _playerId = Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b");

    /// <summary>A request without a token gets the 401 Problem Details answer, with the exact members of the contract.</summary>
    /// <param name="path">The endpoint.</param>
    [Theory]
    [MemberData(nameof(Paths))]
    public async Task Get_WithoutToken_ReturnsAuthenticationRequiredProblem(string path)
    {
        ApiResponse response = await ApiClient.GetAsync(factory, path, authorization: null);

        AssertAuthenticationRequired(response);
    }

    /// <summary>Every way a token can fail gets the same answer, so it never says why a token was refused.</summary>
    /// <param name="path">The endpoint.</param>
    [Theory]
    [MemberData(nameof(Paths))]
    public async Task Security_EveryRefusal_GetsTheSameAnswer(string path)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        AuthenticationHeaderValue?[] refusals =
        [
            null,
            new("Bearer", "not-a-token"),
            new("Basic", "ZGV2MTpwYXNzd29yZA=="),
            new("Bearer", TestTokens.Build(_playerId, now.AddHours(-2), TestTokens.SigningKey)),
            new("Bearer", TestTokens.Build(_playerId, now, TestTokens.OtherSigningKey)),
            new("Bearer", TestTokens.Build(_playerId, now, signingKey: null)),
            new("Bearer", TestTokens.Build(_playerId, now, TestTokens.SigningKey, issuer: "someone-else")),
        ];

        var bodies = new HashSet<string>();
        foreach (AuthenticationHeaderValue? authorization in refusals)
        {
            ApiResponse response = await ApiClient.GetAsync(factory, path, authorization);

            AssertAuthenticationRequired(response);
            // The trace id is the one member that differs between requests.
            JsonNode body = response.Json();
            body.AsObject().Remove("traceId");
            bodies.Add(body.ToJsonString());
            if (authorization?.Parameter is { } token)
            {
                Assert.DoesNotContain(token, response.Body, StringComparison.Ordinal);
            }
        }

        Assert.Single(bodies);
    }

    /// <summary>
    /// A command without a token gets the same 401 answer before its body is read: a valid body changes nothing (the in-memory server has no
    /// database, so a command that ran would fail with another status).
    /// </summary>
    [Fact]
    public async Task Post_PlaceBuildingWithoutToken_ReturnsAuthenticationRequiredProblem()
    {
        ApiResponse response = await ApiClient.PostAsync(
            factory,
            "/api/v1/commands/place-building",
            playerId: null,
            """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000000a","buildingTypeId":"woodcutter","x":4,"y":3}""");

        AssertAuthenticationRequired(response);
    }

    /// <summary>An upgrade without a token gets the same 401 answer before its body is read, as every command does.</summary>
    [Fact]
    public async Task Post_UpgradeBuildingWithoutToken_ReturnsAuthenticationRequiredProblem()
    {
        ApiResponse response = await ApiClient.PostAsync(
            factory,
            "/api/v1/commands/upgrade-building",
            playerId: null,
            """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000000b","buildingId":1}""");

        AssertAuthenticationRequired(response);
    }

    /// <summary>An assignment without a token gets the same 401 answer before its body is read, as every command does.</summary>
    [Fact]
    public async Task Post_AssignWorkersWithoutToken_ReturnsAuthenticationRequiredProblem()
    {
        ApiResponse response = await ApiClient.PostAsync(
            factory,
            "/api/v1/commands/assign-workers",
            playerId: null,
            """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000000c","buildingId":3,"workers":2}""");

        AssertAuthenticationRequired(response);
    }

    /// <summary>Starting research without a token gets the same 401 answer before its body is read, as every command does.</summary>
    [Fact]
    public async Task Post_StartResearchWithoutToken_ReturnsAuthenticationRequiredProblem()
    {
        ApiResponse response = await ApiClient.PostAsync(
            factory,
            "/api/v1/commands/start-research",
            playerId: null,
            """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000000d","researchId":"sharp_axes"}""");

        AssertAuthenticationRequired(response);
    }

    /// <summary>Each road command without a token gets the same 401 answer before its body is read, as every command does (CR-0008).</summary>
    /// <param name="path">The road command's path.</param>
    [Theory]
    [InlineData("/api/v1/commands/place-roads")]
    [InlineData("/api/v1/commands/upgrade-roads")]
    [InlineData("/api/v1/commands/remove-roads")]
    public async Task Post_RoadCommandWithoutToken_ReturnsAuthenticationRequiredProblem(string path)
    {
        ApiResponse response = await ApiClient.PostAsync(
            factory, path, playerId: null, """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000000e","tiles":[{"x":1,"y":1}]}""");

        AssertAuthenticationRequired(response);
    }

    /// <summary>Each logistics command without a token gets the same 401 answer before its body is read, as every command does (M0-80).</summary>
    /// <param name="path">The command's path.</param>
    /// <param name="body">A body the command would accept with a token.</param>
    [Theory]
    [InlineData("/api/v1/commands/start-trip", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000000f","sourceId":1,"targetId":2,"itemId":"logs","amount":5}""")]
    [InlineData("/api/v1/commands/set-route", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000010","stationId":6,"slot":1,"stops":[]}""")]
    [InlineData("/api/v1/commands/reenergize-couriers", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000011"}""")]
    [InlineData("/api/v1/commands/cancel-delivery", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000012","stationId":6,"slot":1,"lineId":null}""")]
    [InlineData("/api/v1/commands/claim-goal-reward", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000014","goalId":"c1_cottage"}""")]
    [InlineData("/api/v1/commands/fulfil-order", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000015","buildingId":1,"slot":0,"orderNumber":1}""")]
    [InlineData("/api/v1/commands/dismiss-order", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000016","slot":0,"orderNumber":1}""")]
    [InlineData("/api/v1/commands/set-stockpile", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000075","buildingId":1,"stockpile":true}""")]
    [InlineData("/api/v1/commands/set-paused", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000013","buildingId":7,"paused":true}""")]
    [InlineData("/api/v1/commands/rename-city", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000017","name":"Ashby"}""")]
    [InlineData("/api/v1/commands/move-building", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000018","buildingId":1,"x":5,"y":5}""")]
    [InlineData("/api/v1/commands/demolish-building", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000019","buildingId":1,"confirmLoss":true}""")]
    [InlineData("/api/v1/commands/place-decoration", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000001a","decorationId":"well","x":5,"y":5}""")]
    [InlineData("/api/v1/commands/put-away-decoration", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000001b","x":5,"y":5}""")]
    [InlineData("/api/v1/commands/cancel-research", """{"requestId":"0199a1b2-c3d4-7e5f-8a9b-00000000001c","researchId":"trade_charter"}""")]
    public async Task Post_LogisticsCommandWithoutToken_ReturnsAuthenticationRequiredProblem(string path, string body)
    {
        ApiResponse response = await ApiClient.PostAsync(factory, path, playerId: null, body);

        AssertAuthenticationRequired(response);
    }

    /// <summary>
    /// Every routed endpoint of <c>/api/v1</c> requires a token, except the explicit auth entrypoints (dev-login in Development, guest,
    /// refresh; M1-12): a new endpoint that left the group or opted out fails here.
    /// </summary>
    [Fact]
    public void Security_EveryApiEndpoint_RequiresAToken()
    {
        string[] open = [.. factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.RoutePattern.RawText!.StartsWith("/api/v1/", StringComparison.Ordinal))
            .Where(endpoint => !endpoint.Metadata.OfType<IAuthorizeData>().Any() || endpoint.Metadata.OfType<IAllowAnonymous>().Any())
            .Select(endpoint => endpoint.RoutePattern.RawText!)
            .Order(StringComparer.Ordinal)];

        Assert.Equal(["/api/v1/auth/dev-login", "/api/v1/auth/guest", "/api/v1/auth/recover", "/api/v1/auth/refresh"], open);
    }

    /// <summary>A valid token is not refused: the content endpoint answers 200 (the city endpoint needs a city, which the snapshot tests give it).</summary>
    [Fact]
    public async Task Get_WithValidToken_IsNotRefused()
    {
        ApiResponse response = await ApiClient.GetAsync(factory, "/api/v1/content", _playerId);

        Assert.Equal(HttpStatusCode.OK, response.Status);
    }

    /// <summary>Asserts the 401 answer of the contract: status, problem media type, <c>WWW-Authenticate</c> and the members of the body.</summary>
    /// <param name="response">The response.</param>
    private static void AssertAuthenticationRequired(ApiResponse response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.Status);
        Assert.StartsWith("application/problem+json", response.ContentType, StringComparison.Ordinal);
        Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).ToString());

        JsonNode body = response.Json();
        JsonShape.AssertObject(body, "type:string title:string status:int detail:string code:string traceId:string", "$");
        Assert.Equal("AUTHENTICATION_REQUIRED", (string)body["code"]!);
        Assert.Equal(401, (int)body["status"]!);
    }
}
