using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Cities;
using CityBuilder.IntegrationTests.Content;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.Extensions.Time.Testing;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>Exercises the survey command and discovery snapshots on the current Era I content.</summary>
/// <param name="factory">The in-process API.</param>
public sealed class SurveyCommandContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The survey endpoint.</summary>
    private const string _path = "/api/v1/commands/set-survey";

    /// <summary>The version of the same Era I content loaded by the fixture API.</summary>
    private static readonly string _contentVersion = JsonNode.Parse(File.ReadAllText(ContentFiles.RealEra1ContentPath))!["contentVersion"]!.GetValue<string>();

    /// <summary>Accepts a chosen order, settles work after the command, and replays a retry without applying it again.</summary>
    [Fact]
    public async Task SetSurvey_UsesTheStoredCrewAndIsIdempotent()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        store.Add(City(player, hasOffice: true));
        var clock = new FakeTimeProvider(PostgresApiFactory.Start);
        await using var server = store.Serve(factory, clock, ContentFiles.RealEra1ContentPath);
        string body = $$"""{"requestId":"{{Guid.NewGuid()}}","buildingId":1,"tiles":[{"x":10,"y":9},{"x":10,"y":8}]}""";

        ApiResponse first = await ApiClient.PostAsync(server, _path, player, body);
        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(2, first.Json()["city"]!["survey"]!["queue"]!.AsArray().Count);

        clock.Advance(TimeSpan.FromSeconds(199));
        ApiResponse retry = await ApiClient.PostAsync(server, _path, player, body);
        Assert.Equal(first.Body, retry.Body);
        Assert.Equal(1, store.SaveCount);
        JsonNode pending = (await ApiClient.GetAsync(server, "/api/v1/city", player)).Json()["city"]!["survey"]!;
        Assert.Empty(pending["discovered"]!.AsArray());
        Assert.Equal(597, (int)pending["workDone"]!);

        clock.Advance(TimeSpan.FromSeconds(1));
        JsonNode completed = (await ApiClient.GetAsync(server, "/api/v1/city", player)).Json()["city"]!["survey"]!;
        Assert.Equal(9, (int)Assert.Single(completed["discovered"]!.AsArray())!["y"]!);
        Assert.Equal(8, (int)Assert.Single(completed["queue"]!.AsArray())!["y"]!);
        Assert.Empty(store.Ledger);
    }

    /// <summary>The acting player's city is the only one searched for a building id.</summary>
    [Fact]
    public async Task Security_SurveyOfficeInAnotherCity_IsNotFound()
    {
        Guid attacker = Guid.NewGuid();
        var store = new FakeCityStore();
        store.Add(City(attacker, hasOffice: false));
        store.Add(City(Guid.NewGuid(), hasOffice: true));
        await using var server = store.Serve(factory, new FakeTimeProvider(PostgresApiFactory.Start), ContentFiles.RealEra1ContentPath);
        string body = $$"""{"requestId":"{{Guid.NewGuid()}}","buildingId":1,"tiles":[{"x":10,"y":9}]}""";

        ApiResponse response = await ApiClient.PostAsync(server, _path, attacker, body);

        Assert.Equal(HttpStatusCode.NotFound, response.Status);
        Assert.Equal("BUILDING_NOT_FOUND", (string?)response.Json()["code"]);
        Assert.Equal(0, store.SaveCount);
    }

    /// <summary>The endpoint rejects worker or progress values supplied in the body before any city lookup.</summary>
    [Fact]
    public async Task Security_AuthoritativeWorkInTheBody_IsRejectedBeforeLocking()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        store.Add(City(player, hasOffice: true));
        await using var server = store.Serve(factory, new FakeTimeProvider(PostgresApiFactory.Start), ContentFiles.RealEra1ContentPath);
        string body = $$"""{"requestId":"{{Guid.NewGuid()}}","buildingId":1,"tiles":[{"x":10,"y":9,"workDone":600}]}""";

        ApiResponse response = await ApiClient.PostAsync(server, _path, player, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal(0, store.LockCount);
    }

    /// <summary>A settled city, optionally with a staffed survey office.</summary>
    private static CityAggregate City(Guid player, bool hasOffice)
    {
        Building[] buildings = hasOffice
            ? [new Building(1, new BuildingTypeId("survey_station"), 15, 15, 1, 3, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
                new Building(2, new BuildingTypeId("house"), 13, 13, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0)]
            : [];
        var state = new CityState(0, 1, buildings.Length + 1, 1000, buildings, [], null);
        return new CityAggregate(Guid.NewGuid(), player, state, [], PostgresApiFactory.Start.ToUnixTimeSeconds(), 0, _contentVersion);
    }
}
