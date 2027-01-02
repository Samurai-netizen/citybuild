using System.Net;
using CityBuilder.Application.Cities;
using CityBuilder.Domain.Players;
using CityBuilder.Infrastructure.Content;
using CityBuilder.IntegrationTests.Content;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>Checks that PostgreSQL versions govern content reads, settling and command snapshots.</summary>
/// <param name="server">The PostgreSQL fixture.</param>
[Trait("Category", "Integration")]
public sealed class CityContentVersionDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The opt-in catalog included in the server build.</summary>
    private static readonly string _foundingPath = Path.Combine(AppContext.BaseDirectory, "content", "era1-founding-content.json");

    /// <summary>With either catalog as the creation default, each existing city keeps its original catalog through a write.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Requests_UseTheSavedCityVersionWithBothCatalogs(bool foundingDefault)
    {
        using WebApplicationFactory<Program> host = WithCatalogs(foundingDefault);
        GameContent legacy = ContentFileLoader.Load(ContentFiles.RealEra1ContentPath);
        GameContent founding = ContentFileLoader.Load(_foundingPath);
        Guid oldPlayer = Guid.NewGuid();
        Guid newPlayer = Guid.NewGuid();
        long now = Factory.Clock.GetUtcNow().ToUnixTimeSeconds();
        await StoreAsync(host, new Player(oldPlayer, "legacy_city"), Starter(legacy, Guid.NewGuid(), oldPlayer, now));
        await StoreAsync(host, new Player(newPlayer, "founding_city"), Starter(founding, Guid.NewGuid(), newPlayer, now));
        Factory.Clock.Advance(TimeSpan.FromSeconds(5));

        await CheckPlayerAsync(host, oldPlayer, legacy);
        await CheckPlayerAsync(host, newPlayer, founding);
    }

    /// <summary>A tile allowed by another catalog still cannot settle a city whose map excludes it.</summary>
    [Fact]
    public async Task PlaceBuilding_UsesTheSavedMapForValidation()
    {
        using WebApplicationFactory<Program> host = Factory.WithWebHostBuilder(builder => builder
            .UseSetting("Content:FilePath", ContentFiles.RealMvpContentPath)
            .UseSetting("Content:AdditionalFilePaths:0", ContentFiles.RealEra1ContentPath));
        Guid smallMapPlayer = Guid.NewGuid();
        Guid largeMapPlayer = Guid.NewGuid();
        long now = Factory.Clock.GetUtcNow().ToUnixTimeSeconds();
        await StoreAsync(host, new Player(smallMapPlayer, "small_map"), Starter(ContentOf(host), Guid.NewGuid(), smallMapPlayer, now));
        GameContent largeMap = ContentFileLoader.Load(ContentFiles.RealEra1ContentPath);
        await StoreAsync(host, new Player(largeMapPlayer, "large_map"), Starter(largeMap, Guid.NewGuid(), largeMapPlayer, now));
        Factory.Clock.Advance(TimeSpan.FromSeconds(5));
        string placement = $$"""{"requestId":"{{Guid.NewGuid()}}","buildingTypeId":"house","x":12,"y":12}""";

        ApiResponse rejected = await ApiClient.PostAsync(host, "/api/v1/commands/place-building", smallMapPlayer, placement);
        ApiResponse accepted = await ApiClient.PostAsync(host, "/api/v1/commands/place-building", largeMapPlayer, placement);

        Assert.Equal(HttpStatusCode.BadRequest, rejected.Status);
        Assert.Equal(0, (await LoadAsync(host, smallMapPlayer)).State.Clock);
        Assert.Equal(HttpStatusCode.OK, accepted.Status);
        Assert.Equal(largeMap.ContentVersion, (string?)accepted.Json()["contentVersion"]);
    }

    /// <summary>A version that is absent from the mixed catalog cannot settle or rewrite its city.</summary>
    [Fact]
    public async Task Requests_UnknownSavedVersion_LeaveTheCityUntouched()
    {
        using WebApplicationFactory<Program> host = WithCatalogs(foundingDefault: false);
        Guid player = Guid.NewGuid();
        long now = Factory.Clock.GetUtcNow().ToUnixTimeSeconds();
        CityAggregate sample = Starter(ContentOf(host), Guid.NewGuid(), player, now);
        var city = new CityAggregate(sample.CityId, player, sample.State, [], now, 0, "missing-version");
        await StoreAsync(host, new Player(player, "unknown_catalog"), city);
        Factory.Clock.Advance(TimeSpan.FromSeconds(5));

        Assert.Equal(HttpStatusCode.InternalServerError, (await ApiClient.GetAsync(host, "/api/v1/city", player)).Status);

        CityAggregate saved = await LoadAsync(host, player);
        Assert.Equal("missing-version", saved.ContentVersion);
        Assert.Equal(0, saved.State.Clock);
        Assert.Equal(1, saved.StateVersion);
    }

    /// <summary>A restored research pair can finish during one request and keeps both actual completion seconds.</summary>
    [Fact]
    public async Task Settle_RestoredPreparedResearch_KeepsBothCompletionSeconds()
    {
        using WebApplicationFactory<Program> host = WithCatalogs(foundingDefault: true);
        GameContent content = ContentOf(host);
        Guid player = Guid.NewGuid();
        var trade = new ResearchId("trade_charter");
        var tally = new ResearchId("tally_sticks");
        var hall = new Building(1, new BuildingTypeId("town_hall"), 12, 12, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var school = new Building(2, new BuildingTypeId("scriptorium"), 13, 12, 1, 1, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var active = new ActiveResearch(trade, 0, 10, null, new ResearchWork(0, 10, 10, 1));
        var state = new CityState(0, 1, 3, 100, [hall, school], [], active, preparedResearch: new PreparedResearch(tally, []));
        long now = Factory.Clock.GetUtcNow().ToUnixTimeSeconds();
        var city = new CityAggregate(Guid.NewGuid(), player, state, [], now, 0, content.ContentVersion);
        await StoreAsync(host, new Player(player, "prepared_pair"), city);
        Factory.Clock.Advance(TimeSpan.FromSeconds(1000));

        ApiResponse response = await ApiClient.GetAsync(host, "/api/v1/city", player);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        CityAggregate settled = await LoadAsync(host, player);
        Assert.Equal(10, settled.ResearchCompletedAt[trade]);
        Assert.Equal(910, settled.ResearchCompletedAt[tally]);
        Assert.Null(settled.State.PreparedResearch);
    }

    /// <summary>Uses the chosen creation catalog and makes both catalogs available to existing cities.</summary>
    private WebApplicationFactory<Program> WithCatalogs(bool foundingDefault) => Factory.WithWebHostBuilder(builder => builder
        .UseSetting("Content:FilePath", foundingDefault ? _foundingPath : ContentFiles.RealEra1ContentPath)
        .UseSetting("Content:AdditionalFilePaths:0", foundingDefault ? ContentFiles.RealEra1ContentPath : _foundingPath));

    /// <summary>Checks the public responses and the stored version after a command.</summary>
    private static async Task CheckPlayerAsync(WebApplicationFactory<Program> host, Guid player, GameContent expected)
    {
        ApiResponse catalog = await ApiClient.GetAsync(host, "/api/v1/content", player);
        Assert.Equal(HttpStatusCode.OK, catalog.Status);
        Assert.Equal(expected.ContentVersion, (string?)catalog.Json()["contentVersion"]);

        ApiResponse snapshot = await ApiClient.GetAsync(host, "/api/v1/city", player);
        Assert.Equal(HttpStatusCode.OK, snapshot.Status);
        Assert.Equal(expected.ContentVersion, (string?)snapshot.Json()["contentVersion"]);
        Assert.Equal(5, (long)snapshot.Json()["city"]!["clock"]!);

        string rename = $$"""{"requestId":"{{Guid.NewGuid()}}","name":"Ashby"}""";
        ApiResponse command = expected.Founding is null
            ? await ApiClient.PostAsync(host, "/api/v1/commands/rename-city", player, rename)
            : await ApiClient.PostFoundingAsync(host, "/api/v1/commands/rename-city", player, rename);
        Assert.Equal(HttpStatusCode.OK, command.Status);
        Assert.Equal(expected.ContentVersion, (string?)command.Json()["contentVersion"]);
        Assert.Equal(expected.ContentVersion, (await LoadAsync(host, player)).ContentVersion);
    }
}
