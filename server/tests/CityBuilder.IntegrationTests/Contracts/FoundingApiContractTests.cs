using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Cities;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>Exercises the public contract for funded research and the founding Hall.</summary>
/// <param name="factory">The in-process API.</param>
public sealed class FoundingApiContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>Research funding and its prerequisites survive a refusal, and cancellation of both projects refunds once.</summary>
    [Fact]
    public async Task Research_PreparedDependent_IsVisibleAndRequiresExplicitJointCancellation()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        store.Add(City(player));
        await using var host = Serve(store);

        ApiResponse started = await SendAsync(host, player, "start-research", Guid.NewGuid(), ""","researchId":"trade_charter" """);
        Assert.Equal(HttpStatusCode.OK, started.Status);
        ApiResponse prepared = await SendAsync(host, player, "start-research", Guid.NewGuid(), ""","researchId":"stone_cutting" """);
        Assert.Equal(HttpStatusCode.OK, prepared.Status);
        JsonNode research = prepared.Json()["city"]!["research"]!;
        Assert.Equal("trade_charter", (string?)research["activeId"]);
        Assert.Equal("stone_cutting", (string?)research["prepared"]?["id"]);
        Assert.Equal(6L, (long?)research["prepared"]?["needs"]?["planks"]);

        ApiResponse refused = await SendAsync(host, player, "cancel-research", Guid.NewGuid(), ""","researchId":"trade_charter" """);
        Assert.Equal(HttpStatusCode.Conflict, refused.Status);
        Assert.Equal("RESEARCH_IN_PROGRESS", (string?)refused.Json()["code"]);
        Guid request = Guid.NewGuid();
        const string pair = ""","researchId":"trade_charter","preparedResearchId":"stone_cutting" """;
        ApiResponse cancelled = await SendAsync(host, player, "cancel-research-plan", request, pair);
        Assert.Equal(HttpStatusCode.OK, cancelled.Status);
        Assert.Null(store.Stored(player).State.ActiveResearch);
        Assert.Null(store.Stored(player).State.PreparedResearch);
        Assert.Equal(cancelled.Body, (await SendAsync(host, player, "cancel-research-plan", request, pair)).Body);
        Assert.Equal(3, store.Ledger.Count);
    }

    /// <summary>Requests can choose the permanent Hall once after the Charter and can replay the committed choice.</summary>
    [Fact]
    public async Task Hall_Chartered_TransformsOnceAtTheSameId()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        store.Add(City(player, chartered: true));
        await using var host = Serve(store);
        JsonNode before = (await ApiClient.GetAsync(host, "/api/v1/city", player)).Json()["city"]!;

        Guid request = Guid.NewGuid();
        ApiResponse transformed = await SendAsync(host, player, "transform-town-hall", request);
        Assert.Equal(HttpStatusCode.OK, transformed.Status);
        JsonNode? startingHall = before["founding"]?["hall"];
        JsonNode? permanentHall = transformed.Json()["city"]!["founding"]?["hall"];
        Assert.Equal((1, "Camp", true), ((int?)startingHall?["buildingId"], (string?)startingHall?["form"], (bool?)startingHall?["canTransform"]));
        Assert.Equal((1, "Permanent", false), ((int?)permanentHall?["buildingId"], (string?)permanentHall?["form"], (bool?)permanentHall?["canTransform"]));
        Assert.Equal(transformed.Body, (await SendAsync(host, player, "transform-town-hall", request)).Body);
        Guid second = Guid.NewGuid();
        AssertProblem(await SendAsync(host, player, "transform-town-hall", second),
            HttpStatusCode.Conflict, "TOWN_HALL_ALREADY_TRANSFORMED", second.ToString());
        Assert.Empty(store.Ledger);
    }

    /// <summary>A founding snapshot reports disjoint jobs and supply demand in addition to the city totals.</summary>
    [Fact]
    public async Task Snapshot_StaffedResearchAndPantry_ReportsFoundingState()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        store.Add(City(player));
        await using var host = Serve(store);

        JsonNode city = (await ApiClient.GetAsync(host, "/api/v1/city", player)).Json()["city"]!;

        Assert.Equal(3, (int?)city["founding"]?["cottageLimit"]);
        Assert.Equal(5, (int?)city["founding"]?["crewLimit"]);
        Assert.Equal(1, (int?)city["founding"]?["labor"]?["research"]);
        JsonNode logs = city["founding"]!["supplies"]!["logs"]!;
        Assert.Equal(4L, (long?)logs["stock"]);
        Assert.Equal(5L, (long?)logs["residents"]);
        Assert.False((bool?)logs["shortage"]);
    }

    /// <summary>A legacy client cannot place the Hall in a founding city without supporting the founding snapshot and commands.</summary>
    [Fact]
    public async Task Security_LegacyClient_LeavesFoundingCityUntouched()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        var city = new CityAggregate(Guid.NewGuid(), player, new CityState(0, 1, 1, 1000, [], [], null), [],
            PostgresApiFactory.Start.ToUnixTimeSeconds(), 7, "era1-founding-1");
        store.Add(city);
        await using var host = Serve(store);

        Guid request = Guid.NewGuid();
        ApiResponse rejected = await ApiClient.PostAsync(host, "/api/v1/commands/place-building", player,
            $$"""{"requestId":"{{request}}","buildingTypeId":"town_hall","x":12,"y":12}""");

        AssertProblem(rejected, HttpStatusCode.UpgradeRequired, "UNSUPPORTED_CLIENT_VERSION", request.ToString());
        Assert.Empty(store.Stored(player).State.Buildings);
        Assert.Equal(0, store.SaveCount);
        Assert.Empty(store.Ledger);
    }

    /// <summary>Creates a server copy running the opt-in catalog at the fixture clock.</summary>
    private WebApplicationFactory<Program> Serve(FakeCityStore store) =>
        store.Serve(factory, new FakeTimeProvider(PostgresApiFactory.Start),
            Path.Combine(AppContext.BaseDirectory, "content", "era1-founding-content.json"));

    /// <summary>Posts one command under the acting player's token.</summary>
    private static Task<ApiResponse> SendAsync(WebApplicationFactory<Program> host, Guid player, string command, Guid id, string fields = "") =>
        ApiClient.PostFoundingAsync(host, "/api/v1/commands/" + command, player, $$"""{"requestId":"{{id}}"{{fields}}}""");

    /// <summary>Builds a founding Hall and staffed Scriptorium with enough coins for two research orders.</summary>
    private static CityAggregate City(Guid player, bool chartered = false)
    {
        Building[] buildings =
        [
            new(1, new BuildingTypeId("town_hall"), 12, 12, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(2, new BuildingTypeId("scriptorium"), 13, 12, 1, 1, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
        ];
        var state = new CityState(0, 1, 3, 1000, buildings, [], null, charteredAt: chartered ? 0 : null, supplies: new SupplyState(timberStock: 4));
        return new CityAggregate(Guid.NewGuid(), player, state, [], PostgresApiFactory.Start.ToUnixTimeSeconds(), 7, "era1-founding-1");
    }
}
