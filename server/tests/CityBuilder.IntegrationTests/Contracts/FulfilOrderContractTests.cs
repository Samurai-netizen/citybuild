using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Domain.Ledger;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>
/// <c>POST /api/v1/commands/fulfil-order</c> (M1-05) against the contract (<c>core-instructions/05-api-contract.md</c>) on the raw JSON, over
/// <see cref="OrderCity"/> in a <see cref="FakeCityStore"/> on the server's content: the real endpoint, pipeline, engine and serializer, no
/// database. A board order and the caravan are fulfilled, every rule's refusal has its code, and the body is the contract exactly. The stored
/// rows and the races are <c>FulfilOrderDatabaseTests</c>'. In memory, no Docker.
/// </summary>
/// <param name="factory">The in-memory server; each test derives a copy with its city and clock.</param>
public sealed class FulfilOrderContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The endpoint under test.</summary>
    private const string _path = "/api/v1/commands/fulfil-order";

    /// <summary>The request id the tests send.</summary>
    private const string _requestId = "0199a1b2-c3d4-7e5f-8a9b-00000000005a";

    /// <summary>A valid body: order 4 in slot 0 from the Trading Post.</summary>
    private const string _fulfilFirst = $$"""{"requestId":"{{_requestId}}","buildingId":1,"slot":0,"orderNumber":4}""";

    /// <summary>The server second the city was last settled at.</summary>
    private static readonly DateTimeOffset _settledAt = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The player of the city.</summary>
    private static readonly Guid _playerId = Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4b50");

    /// <summary>Another player, with an order board of their own.</summary>
    private static readonly Guid _otherPlayerId = Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4b51");

    /// <summary>
    /// Fulfilling order 4 answers 200 with the snapshot as it is saved: the purse 52 coins up, the Trading Post 20 logs down, slot 0 empty
    /// until the clock plus the refill wait; the ledger has <c>ORDER_GOODS</c> −20 logs and <c>ORDER_PAYMENT</c> +52 coins. It is the city
    /// <c>GET /city</c> shows.
    /// </summary>
    [Fact]
    public async Task Post_HeldOrder_PaysTakesTheGoodsAndEmptiesTheSlot()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, _fulfilFirst);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        JsonNode city = response.Json()["city"]!;
        Assert.Equal(OrderCity.Purse + 52, (long)city["purse"]!);
        Assert.Equal("""{"logs":10,"planks":20}""", city["buildings"]![0]!["store"]!.ToJsonString());
        Assert.Equal($$"""{"slot":0,"order":null,"refillAt":{{OrderCity.Clock + OrderCity.RefillSeconds}}}""", city["orders"]!["slots"]![0]!.ToJsonString());
        Assert.Equal(
            [(LedgerReason.OrderGoods, "logs", -20L), (LedgerReason.OrderPayment, "coins", 52L)],
            store.Ledger.Select(entry => (entry.Reason, entry.Item.Value, entry.Delta)).OrderBy(row => row.Reason));
        JsonNode read = (await ApiClient.GetAsync(server, "/api/v1/city", _playerId)).Json();
        Assert.Equal(city.ToJsonString(), read["city"]!.ToJsonString());
    }

    /// <summary>
    /// A null slot is the caravan: fulfilling caravan 2 pays 540 coins, takes 30 logs and 15 planks, gives the bench and sends the caravan
    /// away; the next one still arrives at 86 400.
    /// </summary>
    [Fact]
    public async Task Post_Caravan_PaysGivesTheDecorationAndSendsItAway()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, 1, "null", 2));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        JsonNode city = response.Json()["city"]!;
        Assert.Equal((OrderCity.Purse + 540, """{"bench":1}"""), ((long)city["purse"]!, city["decorations"]!.ToJsonString()));
        Assert.Equal("""{"planks":5}""", city["buildings"]![0]!["store"]!.ToJsonString());
        Assert.Null(city["orders"]!["caravan"]);
        Assert.Equal(86_400L, (long)city["orders"]!["nextCaravanAt"]!);
        Assert.Equal(3, store.Ledger.Count);
    }

    /// <summary>A retry with the same request id and body a minute later answers the stored bytes and runs nothing: the order is paid once.</summary>
    [Fact]
    public async Task Post_SameRequestAgain_ReturnsTheSameBytesAndPaysOnce()
    {
        var clock = new FakeTimeProvider(_settledAt);
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(clock);
        await using WebApplicationFactory<Program> _ = server;
        ApiResponse first = await ApiClient.PostAsync(server, _path, _playerId, _fulfilFirst);
        clock.Advance(TimeSpan.FromMinutes(1));

        ApiResponse retry = await ApiClient.PostAsync(server, _path, _playerId, _fulfilFirst);

        Assert.Equal((HttpStatusCode.OK, first.Body), (retry.Status, retry.Body));
        Assert.Equal((1, 2), (store.SaveCount, store.Ledger.Count));
        Assert.Equal(OrderCity.Purse + 52, store.Stored(_playerId).State.Purse);
    }

    /// <summary>The same request id for another order is <c>IDEMPOTENCY_CONFLICT</c> (409): the slot and number are the payload.</summary>
    [Fact]
    public async Task Post_SameRequestIdWithAnotherOrder_Is409IdempotencyConflict()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;
        await ApiClient.PostAsync(server, _path, _playerId, _fulfilFirst);

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, 1, "2", 6));

        AssertProblem(response, HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT", _requestId);
        Assert.Equal(1, store.SaveCount);
    }

    /// <summary>
    /// A rule's refusal is Problem Details with the rule's code and status and the request id, and nothing is saved: an empty slot, another
    /// number, a slot past the board, a caravan number that isn't in town (<c>ORDER_NOT_FOUND</c>, 404); a building that isn't a Trading Post
    /// or doesn't exist (<c>ORDER_BUILDING_MISSING</c>, 422).
    /// </summary>
    /// <param name="buildingId">The building id sent.</param>
    /// <param name="slot">The slot sent, as JSON.</param>
    /// <param name="orderNumber">The order number sent.</param>
    /// <param name="status">The expected status.</param>
    /// <param name="code">The expected code.</param>
    [Theory]
    [InlineData(1, "1", 5L, 404, "ORDER_NOT_FOUND")]
    [InlineData(1, "0", 6L, 404, "ORDER_NOT_FOUND")]
    [InlineData(1, "3", 4L, 404, "ORDER_NOT_FOUND")]
    [InlineData(1, "null", 1L, 404, "ORDER_NOT_FOUND")]
    [InlineData(99, "0", 4L, 422, "ORDER_BUILDING_MISSING")]
    public async Task Post_RuleRefuses_IsProblemWithTheRulesCode(int buildingId, string slot, long orderNumber, int status, string code)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, buildingId, slot, orderNumber));

        AssertProblem(response, (HttpStatusCode)status, code, _requestId);
        AssertNothingRan(store);
    }

    /// <summary>A Trading Post needs the goods to trade. Its production pause does not block a funded order.</summary>
    [Fact]
    public async Task Post_GoodsShortIsRefused_AFundedPausedPostTrades()
    {
        (FakeCityStore shortStore, WebApplicationFactory<Program> shortServer) = Serve(new FakeTimeProvider(_settledAt), store: [("logs", 19)]);
        await using WebApplicationFactory<Program> _ = shortServer;
        (FakeCityStore pausedStore, WebApplicationFactory<Program> pausedServer) = Serve(new FakeTimeProvider(_settledAt), paused: true);
        await using WebApplicationFactory<Program> __ = pausedServer;

        AssertProblem(await ApiClient.PostAsync(shortServer, _path, _playerId, _fulfilFirst), (HttpStatusCode)422, "ORDER_GOODS_SHORT", _requestId);
        Assert.Equal(HttpStatusCode.OK, (await ApiClient.PostAsync(pausedServer, _path, _playerId, _fulfilFirst)).Status);
        AssertNothingRan(shortStore);
        Assert.Equal(OrderCity.Purse + 52, pausedStore.Stored(_playerId).State.Purse);
        Assert.True(pausedStore.Stored(_playerId).State.Buildings[0].Paused);
    }

    /// <summary>
    /// Another player's order can't be fulfilled: the slot and number are looked up in the acting player's city only, so order 9, which only
    /// the other city holds, is <c>ORDER_NOT_FOUND</c>, and the other city is never touched.
    /// </summary>
    [Fact]
    public async Task Security_AnotherPlayersOrder_IsNotFoundAndTouchesNothing()
    {
        var store = new FakeCityStore();
        store.Add(OrderCity.Create(Guid.NewGuid(), _playerId, _settledAt, ContentOf(factory).ContentVersion));
        store.Add(OrderCity.Create(Guid.NewGuid(), _otherPlayerId, _settledAt, ContentOf(factory).ContentVersion, firstOrder: 9));
        await using WebApplicationFactory<Program> server = store.Serve(factory, new FakeTimeProvider(_settledAt));

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, 1, "0", 9));

        AssertProblem(response, HttpStatusCode.NotFound, "ORDER_NOT_FOUND", _requestId);
        Assert.Equal((OrderCity.Purse, 9L), (store.Stored(_otherPlayerId).State.Purse, store.Stored(_otherPlayerId).State.Orders.Slots[0].Order!.Number));
        Assert.Empty(store.Ledger);
    }

    /// <summary>
    /// A building id or order number below 1 and a negative slot are <c>INVALID_ARGUMENT</c> (400) with the request id before the city is
    /// locked (OD-13): no city could take them.
    /// </summary>
    /// <param name="buildingId">The building id sent.</param>
    /// <param name="slot">The slot sent, as JSON.</param>
    /// <param name="orderNumber">The order number sent.</param>
    [Theory]
    [InlineData(0, "0", 4L)]
    [InlineData(-1, "0", 4L)]
    [InlineData(1, "-1", 4L)]
    [InlineData(1, "0", 0L)]
    [InlineData(1, "null", -2L)]
    public async Task Security_IdsBelowTheirRange_Are400BeforeTheCityIsLocked(int buildingId, string slot, long orderNumber)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, buildingId, slot, orderNumber));

        AssertProblem(response, HttpStatusCode.BadRequest, "INVALID_ARGUMENT", _requestId);
        Assert.Equal(0, store.LockCount);
        AssertNothingRan(store);
    }

    /// <summary>
    /// A body with a property the contract doesn't have is refused (400) before anything runs: the server never takes a price, goods, a
    /// merchant, a decoration or a player from the client.
    /// </summary>
    /// <param name="extra">The extra property and its value, as JSON.</param>
    [Theory]
    [InlineData("\"price\":5000")]
    [InlineData("\"goods\":{\"logs\":1}")]
    [InlineData("\"merchantId\":\"woodmonger\"")]
    [InlineData("\"decorationId\":\"bench\"")]
    [InlineData("\"quantity\":1")]
    [InlineData("\"playerId\":\"0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4b51\"")]
    public async Task Security_PostWithAFieldTheContractDoesNotHave_Is400AndRunsNothing(string extra)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, _fulfilFirst.Replace("}", "," + extra + "}", StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        AssertNothingRan(store);
    }

    /// <summary>
    /// A body that isn't the contract's shape is refused (400) before anything runs: a missing field (also a missing <c>slot</c>, which must be
    /// sent, as <c>null</c> for the caravan), a number as a string, a fraction, broken JSON.
    /// </summary>
    /// <param name="body">The body.</param>
    [Theory]
    [InlineData($$"""{"requestId":"{{_requestId}}","buildingId":1,"orderNumber":4}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","slot":0,"orderNumber":4}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","buildingId":1,"slot":0}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","buildingId":1,"slot":"0","orderNumber":4}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","buildingId":1,"slot":0,"orderNumber":"4"}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","buildingId":1,"slot":0,"orderNumber":4.5}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","buildingId":1,"slot":0,"orderNumber":4""")]
    public async Task Post_BodyOfTheWrongShape_Is400AndRunsNothing(string body)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        AssertNothingRan(store);
    }

    /// <summary>The OpenAPI document describes the endpoint: the body is <c>FulfilOrderRequest</c> and the 200 body the snapshot.</summary>
    [Fact]
    public async Task OpenApi_FulfilOrder_DescribesTheBodyAndTheSnapshot()
    {
        ApiResponse response = await ApiClient.GetAsync(factory, "/openapi/v1.json", playerId: null);

        JsonNode post = response.Json()["paths"]![_path]!["post"]!;
        Assert.Contains("\"#/components/schemas/FulfilOrderRequest\"", post["requestBody"]!["content"]!["application/json"]!["schema"]!.ToJsonString(), StringComparison.Ordinal);
        Assert.EndsWith("/CitySnapshot", (string)post["responses"]!["200"]!["content"]!["application/json"]!["schema"]!["$ref"]!, StringComparison.Ordinal);
    }

    /// <summary>A body with a request id, a building id, a slot and an order number.</summary>
    /// <param name="requestId">The request id.</param>
    /// <param name="buildingId">The building id.</param>
    /// <param name="slot">The slot, as JSON (<c>null</c> for the caravan).</param>
    /// <param name="orderNumber">The order number.</param>
    /// <returns>The JSON body.</returns>
    private static string Body(string requestId, int buildingId, string slot, long orderNumber) =>
        $$"""{"requestId":"{{requestId}}","buildingId":{{buildingId}},"slot":{{slot}},"orderNumber":{{orderNumber}}}""";

    /// <summary>Asserts that the store saved nothing: no save, no ledger row.</summary>
    /// <param name="store">The store.</param>
    private static void AssertNothingRan(FakeCityStore store)
    {
        Assert.Equal(0, store.SaveCount);
        Assert.Empty(store.Ledger);
    }

    /// <summary>A server copy with a store holding <see cref="OrderCity"/> and a fixed clock.</summary>
    /// <param name="now">The server time.</param>
    /// <returns>The store and the server; the caller disposes the server.</returns>
    private (FakeCityStore Store, WebApplicationFactory<Program> Server) Serve(DateTimeOffset now) => Serve(new FakeTimeProvider(now));

    /// <summary>A server copy with a store holding <see cref="OrderCity"/> and the given clock.</summary>
    /// <param name="clock">The server clock.</param>
    /// <param name="store">The Trading Post's goods; the city's default when null.</param>
    /// <param name="paused">Whether the Trading Post is paused.</param>
    /// <returns>The store and the server; the caller disposes the server.</returns>
    private (FakeCityStore Store, WebApplicationFactory<Program> Server) Serve(
        FakeTimeProvider clock, (string Item, long Quantity)[]? store = null, bool paused = false)
    {
        var cities = new FakeCityStore();
        cities.Add(OrderCity.Create(Guid.NewGuid(), _playerId, _settledAt, ContentOf(factory).ContentVersion, store, paused));
        return (cities, cities.Serve(factory, clock));
    }
}
