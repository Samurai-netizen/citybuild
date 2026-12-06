using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>
/// <c>POST /api/v1/commands/dismiss-order</c> (M1-05) against the contract (<c>core-instructions/05-api-contract.md</c>) on the raw JSON, over
/// <see cref="OrderCity"/> in a <see cref="FakeCityStore"/> on the server's content. A dismiss empties the slot for the refill wait and pays,
/// moves and counts nothing; the caravan can't be dismissed, so <c>slot</c> is always a number. In memory, no Docker.
/// </summary>
/// <param name="factory">The in-memory server; each test derives a copy with its city and clock.</param>
public sealed class DismissOrderContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The endpoint under test.</summary>
    private const string _path = "/api/v1/commands/dismiss-order";

    /// <summary>The request id the tests send.</summary>
    private const string _requestId = "0199a1b2-c3d4-7e5f-8a9b-00000000005b";

    /// <summary>A valid body: order 6 in slot 2.</summary>
    private const string _dismissThird = $$"""{"requestId":"{{_requestId}}","slot":2,"orderNumber":6}""";

    /// <summary>The server second the city was last settled at.</summary>
    private static readonly DateTimeOffset _settledAt = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The player of the city.</summary>
    private static readonly Guid _playerId = Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4b52");

    /// <summary>
    /// Dismissing order 6 answers 200: slot 2 is empty until the clock plus the refill wait, the purse and the Trading Post are as they were,
    /// and no ledger row is written; the city is saved once.
    /// </summary>
    [Fact]
    public async Task Post_HeldOrder_EmptiesTheSlotAndPaysNothing()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, _dismissThird);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        JsonNode city = response.Json()["city"]!;
        Assert.Equal($$"""{"slot":2,"order":null,"refillAt":{{OrderCity.Clock + OrderCity.RefillSeconds}}}""", city["orders"]!["slots"]![2]!.ToJsonString());
        Assert.Equal((OrderCity.Purse, """{"logs":30,"planks":20}"""), ((long)city["purse"]!, city["buildings"]![0]!["store"]!.ToJsonString()));
        Assert.Equal(1, store.SaveCount);
        Assert.Empty(store.Ledger);
    }

    /// <summary>An empty slot and another number are <c>ORDER_NOT_FOUND</c> (404) with the request id; nothing is saved.</summary>
    /// <param name="slot">The slot sent.</param>
    /// <param name="orderNumber">The order number sent.</param>
    [Theory]
    [InlineData(1, 5L)]
    [InlineData(2, 4L)]
    [InlineData(3, 6L)]
    public async Task Post_NoSuchOrder_Is404NotFound(int slot, long orderNumber)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, $$"""{"requestId":"{{_requestId}}","slot":{{slot}},"orderNumber":{{orderNumber}}}""");

        AssertProblem(response, HttpStatusCode.NotFound, "ORDER_NOT_FOUND", _requestId);
        Assert.Equal(0, store.SaveCount);
    }

    /// <summary>A negative slot and an order number below 1 are <c>INVALID_ARGUMENT</c> (400) before the city is locked (OD-13).</summary>
    /// <param name="slot">The slot sent.</param>
    /// <param name="orderNumber">The order number sent.</param>
    [Theory]
    [InlineData(-1, 6L)]
    [InlineData(2, 0L)]
    public async Task Security_IdsBelowTheirRange_Are400BeforeTheCityIsLocked(int slot, long orderNumber)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, $$"""{"requestId":"{{_requestId}}","slot":{{slot}},"orderNumber":{{orderNumber}}}""");

        AssertProblem(response, HttpStatusCode.BadRequest, "INVALID_ARGUMENT", _requestId);
        Assert.Equal((0, 0), (store.LockCount, store.SaveCount));
    }

    /// <summary>
    /// A body that isn't the contract exactly is refused (400) before anything runs: a field it doesn't have (a building, a refill second), a
    /// <c>null</c> slot (the caravan can't be dismissed), a missing field, a number as a string.
    /// </summary>
    /// <param name="body">The body.</param>
    [Theory]
    [InlineData($$"""{"requestId":"{{_requestId}}","slot":2,"orderNumber":6,"buildingId":1}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","slot":2,"orderNumber":6,"refillAt":0}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","slot":null,"orderNumber":2}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","orderNumber":6}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","slot":2}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","slot":"2","orderNumber":6}""")]
    public async Task Security_BodyThatIsNotTheContract_Is400AndRunsNothing(string body)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal(0, store.SaveCount);
    }

    /// <summary>The OpenAPI document describes the endpoint: the body is <c>DismissOrderRequest</c> and the 200 body the snapshot.</summary>
    [Fact]
    public async Task OpenApi_DismissOrder_DescribesTheBodyAndTheSnapshot()
    {
        ApiResponse response = await ApiClient.GetAsync(factory, "/openapi/v1.json", playerId: null);

        JsonNode post = response.Json()["paths"]![_path]!["post"]!;
        Assert.Contains("\"#/components/schemas/DismissOrderRequest\"", post["requestBody"]!["content"]!["application/json"]!["schema"]!.ToJsonString(), StringComparison.Ordinal);
        Assert.EndsWith("/CitySnapshot", (string)post["responses"]!["200"]!["content"]!["application/json"]!["schema"]!["$ref"]!, StringComparison.Ordinal);
    }

    /// <summary>A server copy with a store holding <see cref="OrderCity"/> at the settled second.</summary>
    /// <returns>The store and the server; the caller disposes the server.</returns>
    private (FakeCityStore Store, WebApplicationFactory<Program> Server) Serve()
    {
        var store = new FakeCityStore();
        store.Add(OrderCity.Create(Guid.NewGuid(), _playerId, _settledAt, ContentOf(factory).ContentVersion));
        return (store, store.Serve(factory, new FakeTimeProvider(_settledAt)));
    }
}
