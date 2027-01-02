using System.Net;
using CityBuilder.Application.Cities;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>Exercises the founding workforce request, version check, and receipt over HTTP with a counted city lock.</summary>
/// <param name="factory">The in-process API.</param>
public sealed class TransferWorkersContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The founding workforce command endpoint.</summary>
    private const string _path = "/api/v1/commands/transfer-workers";

    /// <summary>The request id used for the transfer and its replay.</summary>
    private const string _requestId = "0199a1b2-c3d4-7e5f-8a9b-000000000016";

    /// <summary>The two absolute assignments for moving one resident onto a construction site.</summary>
    private const string _transfer = """
        "assignments":[{"buildingId":2,"workers":1}],"crews":[{"buildingId":3,"workers":4}]
        """;

    /// <summary>Repeated targets in either role and malformed rows fail before locking or settling the city.</summary>
    /// <param name="version">The source version as JSON.</param>
    /// <param name="fields">The assignment and crew fields as JSON.</param>
    [Theory]
    [InlineData(7, """
        "assignments":[{"buildingId":2,"workers":2},{"buildingId":2,"workers":1}],"crews":[]
        """)]
    [InlineData(7, """
        "assignments":[],"crews":[{"buildingId":3,"workers":1},{"buildingId":3,"workers":2}]
        """)]
    [InlineData(-1, _transfer)]
    [InlineData(7, """
        "assignments":[{"buildingId":0,"workers":2}],"crews":[]
        """)]
    [InlineData(7, """
        "assignments":[],"crews":[{"buildingId":3,"workers":-1}]
        """)]
    [InlineData(7, """
        "assignments":[],"crews":[null]
        """)]
    [InlineData(7, """
        "assignments":[],"crews":[{"buildingId":3,"workers":1,"labor":25}]
        """)]
    public async Task Security_InvalidAssignmentShape_IsRefusedBeforeLock(int version, string fields)
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        await using var server = store.Serve(factory, new FakeTimeProvider(PostgresApiFactory.Start), FoundingCatalog());

        ApiResponse response = await ApiClient.PostFoundingAsync(server, _path, player, Body(version, fields));

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal("INVALID_ARGUMENT", (string?)response.Json()["code"]);
        Assert.Equal(0, store.LockCount);
        Assert.Equal(0, store.SaveCount);
    }

    /// <summary>Releases one producer and assigns them to a crew in one save, then replays after the version has changed.</summary>
    [Fact]
    public async Task Post_MatchingVersion_TransfersAndReplays()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        store.Add(City(player));
        await using var server = store.Serve(factory, new FakeTimeProvider(PostgresApiFactory.Start), FoundingCatalog());

        ApiResponse accepted = await ApiClient.PostFoundingAsync(server, _path, player, Body(7, _transfer));
        Assert.Equal(HttpStatusCode.OK, accepted.Status);
        Assert.Equal(8, (long?)accepted.Json()["stateVersion"]);
        Assert.Equal(1, store.Stored(player).State.Buildings[1].AssignedWorkers);
        Assert.Equal(4, store.Stored(player).State.Buildings[2].ConstructionWorkers);

        ApiResponse replay = await ApiClient.PostFoundingAsync(server, _path, player, Body(7, _transfer));
        Assert.Equal(accepted.Body, replay.Body);
        Assert.Equal(1, store.SaveCount);
        Assert.Empty(store.Ledger);
    }

    /// <summary>A version from before another write leaves all staffing intact and requires a fresh snapshot.</summary>
    [Fact]
    public async Task Post_StaleVersion_LeavesStaffingIntact()
    {
        Guid player = Guid.NewGuid();
        var store = new FakeCityStore();
        store.Add(City(player));
        await using var server = store.Serve(factory, new FakeTimeProvider(PostgresApiFactory.Start), FoundingCatalog());

        ApiResponse stale = await ApiClient.PostFoundingAsync(server, _path, player, Body(6, _transfer));

        AssertProblem(stale, HttpStatusCode.Conflict, "STALE_STATE_VERSION", _requestId);
        Assert.Equal(1, store.LockCount);
        Assert.Equal(0, store.SaveCount);
        Assert.Equal(2, store.Stored(player).State.Buildings[1].AssignedWorkers);
        Assert.Equal(3, store.Stored(player).State.Buildings[2].ConstructionWorkers);
    }

    /// <summary>Builds the full JSON request for the given source snapshot and assignments.</summary>
    private static string Body(long version, string fields) =>
        $$"""{"requestId":"{{_requestId}}","expectedStateVersion":{{version}},{{fields}}}""";

    /// <summary>The catalog that enables founding rules and construction crews.</summary>
    private static string FoundingCatalog() => Path.Combine(AppContext.BaseDirectory, "content", "era1-founding-content.json");

    /// <summary>A founding hall, a staffed woodcutter, and a cottage site, with all five founders committed.</summary>
    private static CityAggregate City(Guid player)
    {
        Building[] buildings =
        [
            new(1, new BuildingTypeId("town_hall"), 12, 12, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(2, new BuildingTypeId("woodcutter"), 12, 13, 1, 2, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(3, new BuildingTypeId("house"), 13, 12, 1, 0, BuildingPhase.Constructing, 0, null, 0, 0, 0, 0,
                needs: [new(new ItemId("logs"), 1)], constructionWorkers: 3, constructionWorkRemaining: 1000000000),
        ];
        var state = new CityState(0, 1, 4, 1000, buildings, [], null);
        return new CityAggregate(Guid.NewGuid(), player, state, [], PostgresApiFactory.Start.ToUnixTimeSeconds(), 7, "era1-founding-1");
    }
}
