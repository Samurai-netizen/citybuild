using System.Net;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Contracts;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation.State;
using static CityBuilder.IntegrationTests.Commands.DatabaseCommands;
using static CityBuilder.IntegrationTests.Commands.HandBuiltCities;
using static CityBuilder.IntegrationTests.Concurrency.SoundCity;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;
using static CityBuilder.IntegrationTests.Persistence.DatabaseLocks;

namespace CityBuilder.IntegrationTests.Security;

/// <summary>Exercises the nine M1 city commands against two players and two revisions of the same city.</summary>
/// <param name="server">The PostgreSQL fixture, with a fresh database for each case.</param>
[Trait("Category", "Integration")]
public sealed class EraOneCommandTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>A receipt belongs to one player and remains immutable after a later write. Invalid intent never settles the city.</summary>
    /// <param name="command">The command route.</param>
    /// <param name="fields">Valid intent for the owner.</param>
    /// <param name="invalid">An impossible identifier, tile or name.</param>
    /// <param name="otherCode">The other player's refusal, or null for a rename of their own town.</param>
    /// <returns>Completes after checking both cities and the owner's audit.</returns>
    [Theory]
    [InlineData("claim-goal-reward", "\"goalId\":\"c1_cottage\"", "\"goalId\":\"!\"", "GOAL_NOT_COMPLETED")]
    [InlineData("fulfil-order", "\"buildingId\":1,\"slot\":0,\"orderNumber\":4", "\"buildingId\":0,\"slot\":0,\"orderNumber\":4", "ORDER_NOT_FOUND")]
    [InlineData("dismiss-order", "\"slot\":0,\"orderNumber\":4", "\"slot\":0,\"orderNumber\":0", "ORDER_NOT_FOUND")]
    [InlineData("rename-city", "\"name\":\"Ashby\"", "\"name\":\"\"", null)]
    [InlineData("move-building", "\"buildingId\":2,\"x\":7,\"y\":9", "\"buildingId\":0,\"x\":7,\"y\":9", "BUILDING_NOT_FOUND")]
    [InlineData("demolish-building", "\"buildingId\":2,\"confirmLoss\":true", "\"buildingId\":0,\"confirmLoss\":true", "BUILDING_NOT_FOUND")]
    [InlineData("place-decoration", "\"decorationId\":\"well\",\"x\":7,\"y\":9", "\"decorationId\":\"!\",\"x\":7,\"y\":9", "DECORATION_NOT_OWNED")]
    [InlineData("put-away-decoration", "\"x\":7,\"y\":9", "\"x\":-1,\"y\":9", "DECORATION_NOT_FOUND")]
    [InlineData("cancel-research", "\"researchId\":\"trade_charter\"", "\"researchId\":\"!\"", "RESEARCH_NOT_RUNNING")]
    public async Task Security_NewCommand_RejectsImpossibleIntentAndIsolatesOldReceipts(string command, string fields, string invalid, string? otherCode)
    {
        (Guid owner, Guid city) = await PrepareAsync(command);
        (Guid other, _) = await StoreCityAsync(Factory, "visitor", 50, Scriptorium(1));
        Guid id = Guid.NewGuid();
        string before = await StoredAsync(Factory, Database, owner, city);
        Factory.Clock.Advance(TimeSpan.FromSeconds(1));
        foreach (string bad in new[] { invalid, fields + ",\"stateVersion\":0", fields + $",\"playerId\":\"{other}\"" })
        {
            ApiResponse rejected = await SendAsync(owner, command, id, bad);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.Status);
            Assert.Equal("INVALID_ARGUMENT", (string?)rejected.Json()["code"]);
        }

        Assert.Equal(before, await StoredAsync(Factory, Database, owner, city));
        long previous = (await LoadAsync(Factory, owner)).StateVersion;
        await using var host = WithLockTimeout(Factory, 30_000);
        // Both HTTP requests must be waiting on the same row before either can write the receipt.
        Task<ApiResponse> Submit() => ApiClient.PostAsync(host, "/api/v1/commands/" + command, owner, $$"""{"requestId":"{{id}}",{{fields}}}""");
        var (first, duplicate) = await RaceAsync(Database, host, owner, Submit, Submit);
        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal((HttpStatusCode.OK, first.Body), (duplicate.Status, duplicate.Body));
        long version = (await LoadAsync(Factory, owner)).StateVersion;
        Assert.Equal(previous + 1, version);
        ApiResponse newer = await SendAsync(owner, "rename-city", Guid.NewGuid(), "\"name\":\"Oakford\"");
        Assert.Equal(HttpStatusCode.OK, newer.Status);
        Assert.True((await LoadAsync(Factory, owner)).StateVersion > version);
        string latest = await StoredAsync(Factory, Database, owner, city);
        Factory.Clock.Advance(TimeSpan.FromMinutes(5));
        ApiResponse replay = await SendAsync(owner, command, id, fields);
        Assert.Equal((HttpStatusCode.OK, first.Body), (replay.Status, replay.Body));

        ApiResponse conflict = await SendAsync(owner, "rename-city", id, "\"name\":\"Elmford\"");
        Assert.Equal(HttpStatusCode.Conflict, conflict.Status);
        Assert.Equal("IDEMPOTENCY_CONFLICT", (string?)conflict.Json()["code"]);
        ApiResponse foreign = await SendAsync(other, command, id, fields);
        if (otherCode is null)
        {
            Assert.Equal(HttpStatusCode.OK, foreign.Status);
            Assert.NotEqual(first.Body, foreign.Body);
            Assert.Equal("Ashby", (await LoadAsync(Factory, other)).State.TownName);
            Assert.Equal(id, Assert.Single(await ReceiptsAsync(Database, other)).RequestId);
        }
        else
        {
            Assert.Equal(otherCode, (string?)foreign.Json()["code"]);
            Assert.Empty(await ReceiptsAsync(Database, other));
        }

        Assert.Equal(latest, await StoredAsync(Factory, Database, owner, city));
        Assert.Single(await ReceiptsAsync(Database, owner), row => row.RequestId == id);
        await AssertSoundAsync(Factory, Database, owner, city);
    }

    /// <summary>Creates the exact city in which this intent is legal.</summary>
    /// <param name="command">The command to prepare.</param>
    /// <returns>The owner and city ids.</returns>
    private async Task<(Guid Player, Guid City)> PrepareAsync(string command)
    {
        if (command is "fulfil-order" or "dismiss-order")
        {
            return await StoreOrderCityAsync(Factory, Database);
        }

        (Guid player, Guid city) = await StoreAuditedCityAsync(
            Factory, Database, 200, House(1), command == "move-building" ? Warehouse(2, 12, 3) : Woodcutter(2, BuildingPhase.Idle, 0, logs: 30), Scriptorium(3));
        if (command == "cancel-research")
        {
            ApiResponse start = await SendAsync(player, "start-research", Guid.NewGuid(), "\"researchId\":\"trade_charter\"");
            Assert.Equal(HttpStatusCode.OK, start.Status);
        }

        if (command is "place-decoration" or "put-away-decoration")
        {
            await using var db = Database.CreateContext();
            db.CityDecorations.Add(new CityDecorationRow { CityId = city, DecorationId = "well", Count = 1 });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            if (command == "put-away-decoration")
            {
                ApiResponse placed = await SendAsync(player, "place-decoration", Guid.NewGuid(), "\"decorationId\":\"well\",\"x\":7,\"y\":9");
                Assert.Equal(HttpStatusCode.OK, placed.Status);
            }
        }

        return (player, city);
    }

    /// <summary>Posts the same intent under the specified player's token.</summary>
    /// <param name="player">The authenticated player.</param>
    /// <param name="command">The command route.</param>
    /// <param name="id">The receipt key.</param>
    /// <param name="fields">The remaining JSON fields.</param>
    /// <returns>The raw HTTP response for exact comparison.</returns>
    private Task<ApiResponse> SendAsync(Guid player, string command, Guid id, string fields) =>
        ApiClient.PostAsync(Factory, "/api/v1/commands/" + command, player, $$"""{"requestId":"{{id}}",{{fields}}}""");
}
