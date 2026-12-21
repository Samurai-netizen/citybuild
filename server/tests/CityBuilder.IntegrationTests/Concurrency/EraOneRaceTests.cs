using System.Net;
using CityBuilder.IntegrationTests.Contracts;
using CityBuilder.IntegrationTests.Golden;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.EntityFrameworkCore;
using static CityBuilder.IntegrationTests.Commands.DatabaseCommands;
using static CityBuilder.IntegrationTests.Commands.HandBuiltCities;
using static CityBuilder.IntegrationTests.Concurrency.SoundCity;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;
using static CityBuilder.IntegrationTests.Persistence.DatabaseLocks;

namespace CityBuilder.IntegrationTests.Concurrency;

/// <summary>Forces overlapping HTTP requests by observing PostgreSQL lock waiters before releasing the city.</summary>
/// <param name="server">The PostgreSQL fixture, with an isolated database for each race.</param>
[Trait("Category", "Integration")]
public sealed class EraOneRaceTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>Allow time for both contenders to reach PostgreSQL even on a cold CI host.</summary>
    private const int _timeoutMilliseconds = 30_000;

    /// <summary>Exactly one command takes the card. Only a winning fulfil transfers goods and coins.</summary>
    /// <param name="fulfilFirst">Whether the fulfil queues before the dismissal.</param>
    /// <returns>Completes when the winning receipt and ledger agree.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Security_FulfilAgainstDismiss_ConsumesTheHeldCardOnce(bool fulfilFirst)
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);
        await using var host = WithLockTimeout(Factory, _timeoutMilliseconds);
        Guid fulfilId = Guid.NewGuid();
        Guid dismissId = Guid.NewGuid();
        // Both requests target the same held card.
        Task<ApiResponse> Fulfil() => ApiClient.PostAsync(host, "/api/v1/commands/fulfil-order", player,
            $$"""{"requestId":"{{fulfilId}}","buildingId":1,"slot":0,"orderNumber":4}""");
        // Dismissal must consume no stock.
        Task<ApiResponse> Dismiss() => ApiClient.PostAsync(host, "/api/v1/commands/dismiss-order", player,
            $$"""{"requestId":"{{dismissId}}","slot":0,"orderNumber":4}""");

        var (first, second) = await RaceAsync(Database, host, player, fulfilFirst ? Fulfil : Dismiss, fulfilFirst ? Dismiss : Fulfil);
        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(HttpStatusCode.NotFound, second.Status);
        Assert.Equal("ORDER_NOT_FOUND", (string?)second.Json()["code"]);
        Guid winner = fulfilFirst ? fulfilId : dismissId;
        Assert.Equal(winner, Assert.Single(await ReceiptsAsync(Database, player)).RequestId);
        CityState state = (await LoadAsync(Factory, player)).State;
        Assert.Null(state.Orders.Slots[0].Order);
        Assert.Equal(OrderCity.Clock + OrderCity.RefillSeconds, state.Orders.Slots[0].RefillAt);
        Assert.Equal(OrderCity.Purse + (fulfilFirst ? 52 : 0), state.Purse);
        Assert.Equal(fulfilFirst ? 10L : 30L, state.Buildings[0].Store[new ItemId("logs")]);
        var transfers = (await LedgerAsync(Database, city)).Where(row => row.Reason.StartsWith("ORDER_", StringComparison.Ordinal)).ToArray();
        Assert.Equal(fulfilFirst ? 2 : 0, transfers.Length);
        Assert.All(transfers, row => Assert.Equal(winner.ToString(), row.RefId));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>Moving the destination at the delivery second and settling the city delivers one load to the same building id.</summary>
    /// <param name="moveFirst">Whether the move queues before the city read.</param>
    /// <returns>Completes when all thirty logs have been accounted for.</returns>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Security_MoveAtCourierStop_DeliversOnceToTheMovedWarehouse(bool moveFirst)
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, 1000, House(1),
            Woodcutter(2, BuildingPhase.Idle, 0, logs: 30), Warehouse(3, 0, 0), CourierStation(4), Scriptorium(5, x: 6));
        await using var host = WithLockTimeout(Factory, _timeoutMilliseconds);
        ApiResponse staff = await ApiClient.PostAsync(host, "/api/v1/commands/assign-workers", player,
            $$"""{"requestId":"{{Guid.NewGuid()}}","buildingId":4,"workers":1}""");
        Assert.Equal(HttpStatusCode.OK, staff.Status);
        ApiResponse route = await ApiClient.PostAsync(host, "/api/v1/commands/set-route", player, $$"""
            {"requestId":"{{Guid.NewGuid()}}","stationId":4,"slot":1,"stops":[
              {"buildingId":2,"actions":[{"kind":"take","itemId":"logs","amount":"all"}]},
              {"buildingId":3,"actions":[{"kind":"put","itemId":"logs","amount":"all"}]}]}
            """);
        Assert.Equal(HttpStatusCode.OK, route.Status);
        // Both snapshots describe a walking courier, so the arrival time is present.
        Factory.Clock.Advance(TimeSpan.FromSeconds((long)route.Json()["city"]!["couriers"]![0]!["arrivesAt"]!));
        ApiResponse pickup = await ApiClient.GetAsync(host, "/api/v1/city", player);
        Assert.Equal(HttpStatusCode.OK, pickup.Status);
        await using var db = Database.CreateContext();
        Assert.Equal(10L, (await db.CityCourierLoads.AsNoTracking().SingleAsync(TestContext.Current.CancellationToken)).Quantity);
        Factory.Clock.SetUtcNow(PostgresApiFactory.Start.AddSeconds((long)pickup.Json()["city"]!["couriers"]![0]!["arrivesAt"]!));
        Guid moveId = Guid.NewGuid();
        // The destination is still building 3 after its coordinates change.
        Task<ApiResponse> Move() => ApiClient.PostAsync(host, "/api/v1/commands/move-building", player,
            $$"""{"requestId":"{{moveId}}","buildingId":3,"x":7,"y":9}""");
        // Either request can settle the delivery first.
        Task<ApiResponse> Read() => ApiClient.GetAsync(host, "/api/v1/city", player);

        var (first, second) = await RaceAsync(Database, host, player, moveFirst ? Move : Read, moveFirst ? Read : Move);
        Assert.Equal((HttpStatusCode.OK, HttpStatusCode.OK), (first.Status, second.Status));
        CityState state = (await LoadAsync(Factory, player)).State;
        Building warehouse = Assert.Single(state.Buildings, building => building.Id == 3);
        Assert.Equal((7, 9, 10L), (warehouse.X, warehouse.Y, warehouse.Store[new ItemId("logs")]));
        Assert.Equal(20L, Assert.Single(state.Buildings, building => building.Id == 2).Store[new ItemId("logs")]);
        Assert.False(await db.CityCourierLoads.AnyAsync(TestContext.Current.CancellationToken));
        Assert.Single(await ReceiptsAsync(Database, player), receipt => receipt.RequestId == moveId);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>Deletion wins against a queued rename and prevents settlement or replay with the original guest token.</summary>
    /// <returns>Completes after checking the pending account and its retained city.</returns>
    [Fact]
    public async Task Security_DeleteDuringCommand_KeepsDeletionPendingAndOneReceipt()
    {
        await using var host = WithLockTimeout(Factory, _timeoutMilliseconds);
        using GoldenHttpPlayer guest = await GoldenHttpPlayer.GuestAsync(host);
        Guid player = guest.PlayerId;
        Guid requestId = Guid.NewGuid();
        var original = new { requestId, name = "Oakford" };
        Assert.Equal(HttpStatusCode.OK, (await guest.SendAsync("rename-city", original)).Status);
        var before = await LoadAsync(Factory, player);
        Factory.Clock.Advance(TimeSpan.FromSeconds(5));
        var (command, deletion) = await RaceAsync(Database, host, player,
            () => ApiClient.PostAsync(host, "/api/v1/commands/rename-city", player, $$"""{"requestId":"{{Guid.NewGuid()}}","name":"Elmford"}"""),
            () => ApiClient.PostAsync(host, "/api/v1/account/delete", player, """{"confirm":true}"""), independent: true);

        Assert.Equal(HttpStatusCode.OK, deletion.Status);
        Assert.Equal(HttpStatusCode.Unauthorized, command.Status);
        Assert.Equal("AUTHENTICATION_REQUIRED", (string?)command.Json()["code"]);
        Assert.Equal(HttpStatusCode.Unauthorized, await guest.GetCityStatusAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.SendAsync("rename-city", original)).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await guest.SendAsync("rename-city", new { requestId = Guid.NewGuid(), name = "Ashby" })).Status);
        await using var db = Database.CreateContext();
        var account = await db.Players.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(player, account.Id);
        Assert.Equal(Factory.Clock.GetUtcNow(), account.DeletionRequestedAt);
        Assert.Null(account.DeletedAt);
        var token = await db.RefreshTokens.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal(player, token.PlayerId);
        Assert.Equal(account.DeletionRequestedAt, token.RevokedAt);
        var stored = await db.Cities.SingleAsync(TestContext.Current.CancellationToken);
        Assert.Equal((before.CityId, before.StateVersion, before.State.Clock), (stored.Id, stored.StateVersion, stored.ClockSeconds));
        Assert.Equal("Oakford", stored.TownName);
        Assert.Equal(requestId, Assert.Single(await ReceiptsAsync(Database, player)).RequestId);
        await AssertSoundAsync(Factory, Database, player, stored.Id, retained: true);
    }

    /// <summary>Once admitted, a city transaction finishes before deletion can report success.</summary>
    /// <returns>Completes when deletion commits and the original guest can no longer settle.</returns>
    [Fact]
    public async Task Security_DeleteDuringAdmittedTransaction_WaitsForCommit()
    {
        await using var host = WithLockTimeout(Factory, _timeoutMilliseconds);
        using GoldenHttpPlayer guest = await GoldenHttpPlayer.GuestAsync(host);
        var locked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task holder = HoldAsync(host, guest.PlayerId, locked, release.Task);
        Task<ApiResponse> deletion;
        try
        {
            await locked.Task.WaitAsync(TestContext.Current.CancellationToken);
            deletion = ApiClient.PostAsync(host, "/api/v1/account/delete", guest.PlayerId, """{"confirm":true}""");
            await WaitUntilWaitingAsync(Database, 1);
            Assert.False(deletion.IsCompleted);
        }
        finally
        {
            release.TrySetResult();
            await holder;
        }

        Assert.Equal(HttpStatusCode.OK, (await deletion).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, await guest.GetCityStatusAsync());
    }
}
