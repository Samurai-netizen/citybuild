using System.Net;
using CityBuilder.Application.Cities;
using CityBuilder.Domain.Players;
using CityBuilder.IntegrationTests.Contracts;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using static CityBuilder.IntegrationTests.Commands.DatabaseCommands;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;
using static CityBuilder.IntegrationTests.Persistence.DatabaseLocks;

namespace CityBuilder.IntegrationTests.Commands;

/// <summary>Checks version races and duplicate workforce mutations against the stored city, ledger, receipt, and metrics.</summary>
/// <param name="server">The PostgreSQL fixture.</param>
[Trait("Category", "Integration")]
public sealed class TransferWorkersDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The founding workforce command endpoint.</summary>
    private const string _path = "/api/v1/commands/transfer-workers";

    /// <summary>Two submissions behind the same lock start the upgrade and record its refund once.</summary>
    /// <param name="replay">Whether both submissions carry the original request id.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Post_ConcurrentTransfers_CommitOneCrewChangeAndRefund(bool replay)
    {
        await using var catalogHost = Factory.WithWebHostBuilder(builder => builder.UseSetting(
            "Content:FilePath", Path.Combine(AppContext.BaseDirectory, "content", "era1-founding-content.json")));
        await using var host = WithLockTimeout(catalogHost, 30_000);
        CityAggregate city = await StoreUpgradeAsync(host);
        Guid requestId = Guid.NewGuid();
        Guid contenderId = replay ? requestId : Guid.NewGuid();

        (ApiResponse first, ApiResponse second) = await RaceAsync(Database, host, city.PlayerId,
            () => SubmitAsync(host, city.PlayerId, requestId, 1, crew: 3),
            () => SubmitAsync(host, city.PlayerId, contenderId, 1, crew: replay ? 3 : 2));

        Assert.Equal(HttpStatusCode.OK, first.Status);
        if (replay)
        {
            Assert.Equal((HttpStatusCode.OK, first.Body), (second.Status, second.Body));
        }
        else
        {
            AssertProblem(second, HttpStatusCode.Conflict, "STALE_STATE_VERSION", contenderId.ToString());
        }

        ApiResponse conflict = await SubmitAsync(host, city.PlayerId, requestId, 2, crew: 3);
        AssertProblem(conflict, HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT", requestId.ToString());
        await AssertCommittedAsync(host, city, requestId);
    }

    /// <summary>Checks persistence and audit records after both the race and the conflicting retry.</summary>
    private async Task AssertCommittedAsync(WebApplicationFactory<Program> host, CityAggregate city, Guid requestId)
    {
        CityAggregate saved = await LoadAsync(host, city.PlayerId);
        Assert.Equal(2, saved.StateVersion);
        Building mill = saved.State.Buildings[1];
        Assert.Equal((BuildingPhase.Upgrading, 1, 3), (mill.Phase, mill.AssignedWorkers, mill.ConstructionWorkers));
        Assert.Equal(2, mill.GetStock(new ItemId("logs")));

        var refund = Assert.Single(await LedgerAsync(Database, city.CityId));
        Assert.Equal(("logs", 2L, "REFUND_UPGRADE", requestId.ToString()), (refund.ItemId, refund.Delta, refund.Reason, refund.RefId));
        Assert.Equal(requestId, Assert.Single(await ReceiptsAsync(Database, city.PlayerId)).RequestId);
        var metric = Assert.Single(await PlayerEventsAsync(Database, city.PlayerId), row => row.EventType == "command.transfer-workers");
        Assert.Equal("accepted", metric.Outcome);
        Assert.Null(metric.Detail);
    }

    /// <summary>Stores a running sawmill with a fully funded upgrade waiting for its first crew.</summary>
    private async Task<CityAggregate> StoreUpgradeAsync(WebApplicationFactory<Program> host)
    {
        Guid player = Guid.NewGuid();
        Building[] buildings =
        [
            new(1, new BuildingTypeId("town_hall"), 12, 12, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(2, new BuildingTypeId("sawmill"), 13, 12, 1, 2, BuildingPhase.Producing, 0, 90, 0, 180, 180, 0,
                constructionWorkRemaining: 1_000_000_000),
        ];
        var state = new CityState(0, 1, 3, 0, buildings, [], null);
        var city = new CityAggregate(Guid.NewGuid(), player, state, [], Factory.Clock.GetUtcNow().ToUnixTimeSeconds(),
            stateVersion: 0, ContentOf(host).ContentVersion);
        await StoreAsync(host, new Player(player, "founding_labor"), city);
        return city;
    }

    /// <summary>Sends a staffing plan that frees one sawmill worker and appoints an upgrade crew to the same building.</summary>
    private static Task<ApiResponse> SubmitAsync(WebApplicationFactory<Program> host, Guid player, Guid requestId, long version, int crew) =>
        ApiClient.PostFoundingAsync(host, _path, player,
            $$"""{"requestId":"{{requestId}}","expectedStateVersion":{{version}},"assignments":[{"buildingId":2,"workers":1}],"crews":[{"buildingId":2,"workers":{{crew}}}]}""");
}
