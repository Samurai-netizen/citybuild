using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Cities;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>CR-0028's sale-mode intent, city scope, receipt and snapshot over the real HTTP pipeline with an in-memory store.</summary>
/// <param name="factory">The in-memory server factory.</param>
public sealed class SetStockpileContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The sale-mode command route.</summary>
    private const string _path = "/api/v1/commands/set-stockpile";

    /// <summary>The id reused by an exact retry.</summary>
    private const string _requestId = "0199a1b2-c3d4-7e5f-8a9b-000000000075";

    /// <summary>The player's request intent, with stockpiling selected.</summary>
    private const string _body = $$"""{"requestId":"{{_requestId}}","buildingId":1,"stockpile":true}""";

    /// <summary>The fake clock at the city's last settle.</summary>
    private static readonly DateTimeOffset _now = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The command sets only the mode, preserves held cards and balances, and replays exactly once.</summary>
    [Fact]
    public async Task Post_ValidModeAndRetry_SavesOnceAndKeepsTheOrder()
    {
        Guid player = Guid.NewGuid();
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(player);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse first = await ApiClient.PostAsync(server, _path, player, _body);
        Assert.Equal(HttpStatusCode.OK, first.Status);
        JsonNode city = first.Json()["city"]!;
        Assert.True((bool)city["buildings"]![0]!["stockpile"]!);
        Assert.Equal(OrderCity.Purse, (long)city["purse"]!);
        Assert.Equal(4L, (long)city["orders"]!["slots"]![0]!["order"]!["number"]!);
        Assert.Empty(store.Ledger);

        ApiResponse retry = await ApiClient.PostAsync(server, _path, player, _body);
        Assert.Equal((HttpStatusCode.OK, first.Body, 1), (retry.Status, retry.Body, store.SaveCount));

        ApiResponse conflict = await ApiClient.PostAsync(server, _path, player, _body.Replace("true", "false", StringComparison.Ordinal));
        AssertProblem(conflict, HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT", _requestId);
        Assert.True(store.Stored(player).State.Buildings[0].Stockpile);
    }

    /// <summary>A player can only name a building in their own city.</summary>
    [Fact]
    public async Task Security_PostBuildingFromAnotherCity_LeavesItsModeAlone()
    {
        Guid owner = Guid.NewGuid();
        Guid player = Guid.NewGuid();
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(owner);
        await using WebApplicationFactory<Program> _ = server;
        store.Add(new CityAggregate(Guid.NewGuid(), player, new CityState(0, 1, 1, 0, [], [], null),
            [], _now.ToUnixTimeSeconds(), 0, ContentOf(factory).ContentVersion));

        ApiResponse response = await ApiClient.PostAsync(server, _path, player, _body);

        AssertProblem(response, HttpStatusCode.NotFound, "BUILDING_NOT_FOUND", _requestId);
        Assert.False(store.Stored(owner).State.Buildings[0].Stockpile);
    }

    /// <summary>An invalid building id, missing mode or an extra quantity cannot reach the city command.</summary>
    [Theory]
    [InlineData("""{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000075","buildingId":0,"stockpile":true}""")]
    [InlineData("""{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000075","buildingId":1}""")]
    [InlineData("""{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000075","buildingId":1,"stockpile":true,"quantity":40}""")]
    public async Task Post_InvalidIntent_IsRejectedBeforeSaving(string body)
    {
        Guid player = Guid.NewGuid();
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(player);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, player, body);
        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal(0, store.SaveCount);
    }

    /// <summary>An HTTP server holding a Trading Post with an open order board for the given player.</summary>
    private (FakeCityStore Store, WebApplicationFactory<Program> Server) Serve(Guid player)
    {
        var store = new FakeCityStore();
        store.Add(OrderCity.Create(Guid.NewGuid(), player, _now, ContentOf(factory).ContentVersion));
        return (store, store.Serve(factory, new FakeTimeProvider(_now)));
    }
}
