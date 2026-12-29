using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Cities;
using CityBuilder.IntegrationTests.Content;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.Extensions.Time.Testing;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>Exercises a staffed research through the normal city commands and snapshots.</summary>
/// <param name="factory">The in-process API.</param>
public sealed class StaffedResearchContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>A staff change settles the old rate once, the paused snapshot carries progress, and resuming can complete offline.</summary>
    [Fact]
    public async Task AssignWorkers_PausesAndResumesResearch()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        Building[] buildings =
        [
            new(1, new BuildingTypeId("scriptorium"), 12, 12, 1, 3, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(2, new BuildingTypeId("house"), 13, 12, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
        ];
        var state = new CityState(0, 1, 3, 1000, buildings, [], null);
        var clock = new FakeTimeProvider(PostgresApiFactory.Start);
        store.Add(new CityAggregate(Guid.NewGuid(), player, state, [], clock.GetUtcNow().ToUnixTimeSeconds(), 0, "era1-15"));
        await using var server = store.Serve(factory, clock, ContentFiles.RealEra1ContentPath);
        string start = $$"""{"requestId":"{{Guid.NewGuid()}}","researchId":"trade_charter"}""";
        Assert.Equal(HttpStatusCode.OK, (await ApiClient.PostAsync(server, "/api/v1/commands/start-research", player, start)).Status);

        clock.Advance(TimeSpan.FromSeconds(60));
        string pause = $$"""{"requestId":"{{Guid.NewGuid()}}","buildingId":1,"workers":0}""";
        ApiResponse paused = await ApiClient.PostAsync(server, "/api/v1/commands/assign-workers", player, pause);
        Assert.Equal(HttpStatusCode.OK, paused.Status);
        JsonNode research = paused.Json()["city"]!["research"]!;
        Assert.Null(research["endsAt"]);
        JsonNode work = Assert.IsAssignableFrom<JsonNode>(research["work"]);
        Assert.Equal(360, (long)work["remaining"]!);
        Assert.Equal(0, (int)work["workers"]!);
        Assert.Equal(paused.Body, (await ApiClient.PostAsync(server, "/api/v1/commands/assign-workers", player, pause)).Body);

        clock.Advance(TimeSpan.FromSeconds(500));
        string resume = $$"""{"requestId":"{{Guid.NewGuid()}}","buildingId":1,"workers":3}""";
        ApiResponse resumed = await ApiClient.PostAsync(server, "/api/v1/commands/assign-workers", player, resume);
        Assert.Equal(HttpStatusCode.OK, resumed.Status);
        const long completionClock = 680;
        Assert.Equal(completionClock, (long)resumed.Json()["city"]!["research"]!["endsAt"]!);

        clock.Advance(TimeSpan.FromSeconds(120));
        ApiResponse completed = await ApiClient.GetAsync(server, "/api/v1/city", player);
        Assert.Equal("trade_charter", (string?)Assert.Single(completed.Json()["settlement"]!["completedResearch"]!.AsArray()));
        Assert.Equal(completionClock, store.Stored(player).ResearchCompletedAt[new ResearchId("trade_charter")]);
    }
}
