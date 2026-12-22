using System.Net;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Contracts;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.EntityFrameworkCore;
using static CityBuilder.IntegrationTests.Commands.DatabaseCommands;
using static CityBuilder.IntegrationTests.Commands.HandBuiltCities;
using static CityBuilder.IntegrationTests.Concurrency.SoundCity;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Commands;

/// <summary>
/// The town-management commands (M1-06) over HTTP on PostgreSQL: the stored rows (<c>cities.town_name</c>, <c>city_placed_decorations</c>,
/// the building rows), the ledger rows (<c>REFUND_DEMOLISH</c>, <c>DEMOLISH_GOODS_LOST</c>, <c>REFUND_RESEARCH</c>) and the receipts; a
/// refusal stores nothing but the settle; another player's building; each success ends with the ledger audit and the soundness check
/// (<see cref="Concurrency.SoundCity"/>). The cities stand on the Era I content in the hand-built town (<see cref="HandBuiltCities"/>).
/// </summary>
/// <param name="server">The run's PostgreSQL server; each test gets a fresh database on it.</param>
[Trait("Category", "Integration")]
public sealed class TownManagementDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The coins in the purse before a command.</summary>
    private const long _purse = 100;

    /// <summary>Concurrent retries reset one player once, keep another town and reconcile the existing ledger.</summary>
    [Fact]
    public async Task Post_RestartCity_ConcurrentRetriesClearOnlyTheOwnersTown()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse,
            House(1), Woodcutter(2, BuildingPhase.Idle, 0, logs: 30));
        (Guid other, Guid otherCity) = await StoreCityAsync(Factory, "other-town", 140, House(1));
        Guid requestId = Guid.CreateVersion7();
        ApiResponse[] results = await Task.WhenAll(
            PostAsync(player, "restart-city", "\"confirm\":true", requestId),
            PostAsync(player, "restart-city", "\"confirm\":true", requestId));

        Assert.All(results, result => Assert.Equal(HttpStatusCode.OK, result.Status));
        Assert.Equal(results[0].Json().ToJsonString(), results[1].Json().ToJsonString());
        Assert.Equal(1000, (await CityRowAsync(city)).Purse);
        Assert.Equal(140, (await CityRowAsync(otherCity)).Purse);
        Assert.Single(await ReceiptsAsync(Database, player));
        Assert.Empty(await ReceiptsAsync(Database, other));
        Assert.Single((await LedgerAsync(Database, city)), row => row.Reason == "RESTART_GRANT");
        Assert.Single((await LedgerAsync(Database, city)), row => row.Reason == "RESTART_DISCARDED");
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>Valid player text survives binding, the database write and a fresh city read unchanged.</summary>
    /// <param name="name">A name containing Cyrillic, a space, hyphens or an apostrophe.</param>
    [Theory]
    [InlineData("Новый Город")]
    [InlineData("Ростов-на-Дону")]
    [InlineData("O'Brien")]
    public async Task Post_RenameCity_RoundTripsPlayerText(string name)
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));

        ApiResponse response = await PostAsync(player, "rename-city", $"\"name\":{System.Text.Json.JsonSerializer.Serialize(name)}");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal(name, (await CityRowAsync(city)).TownName);
        Assert.Equal(name, (string?)(await ApiClient.GetAsync(Factory, "/api/v1/city", player)).Json()["city"]!["townName"]);
    }

    /// <summary>
    /// Renaming stores the name in <c>cities.town_name</c> and marks the town named, so the Chronicle's <c>c1_name_town</c> completes; no
    /// ledger row; one receipt; a later <c>GET /city</c> shows the name.
    /// </summary>
    [Fact]
    public async Task Post_RenameCity_StoresTheNameAndCompletesTheGoal()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));

        ApiResponse response = await PostAsync(player, "rename-city", "\"name\":\"Ashby\"");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        CityRow row = await CityRowAsync(city);
        Assert.Equal(("Ashby", true), (row.TownName, row.TownNamed));
        await using (CityBuilderDbContext db = Database.CreateContext())
        {
            Assert.True(await db.CityGoals.AnyAsync(goal => goal.CityId == city && goal.GoalId == "c1_name_town", TestContext.Current.CancellationToken));
        }

        Assert.Equal("Ashby", (string?)(await ApiClient.GetAsync(Factory, "/api/v1/city", player)).Json()["city"]!["townName"]);
        Assert.All(
            await LedgerAsync(Database, city),
            entry => Assert.True(entry.Reason == "STARTING_GRANT" || entry.Reason.StartsWith("SETTLEMENT_", StringComparison.Ordinal), entry.Reason));
        Assert.Single(await ReceiptsAsync(Database, player));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// Demolishing an idle woodcutter with 30 logs, confirmed: its row is gone, half its 80 coins come back (<c>REFUND_DEMOLISH</c> +40) and
    /// the logs are written off (<c>DEMOLISH_GOODS_LOST</c> −30), both with the request id; the audit is clean. Unconfirmed first, it is
    /// <c>GOODS_INSIDE</c> and stays.
    /// </summary>
    [Fact]
    public async Task Post_DemolishBuilding_StoresTheRefundAndTheLostGoods()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1), Woodcutter(2, BuildingPhase.Idle, 0, logs: 30));
        Guid requestId = Guid.CreateVersion7();

        ApiResponse refused = await PostAsync(player, "demolish-building", "\"buildingId\":2,\"confirmLoss\":false");
        ApiResponse response = await PostAsync(player, "demolish-building", "\"buildingId\":2,\"confirmLoss\":true", requestId);

        Assert.Equal("GOODS_INSIDE", (string?)refused.Json()["code"]);
        Assert.Equal(HttpStatusCode.OK, response.Status);
        await using (CityBuilderDbContext db = Database.CreateContext())
        {
            Assert.False(await db.CityBuildings.AnyAsync(row => row.CityId == city && row.BuildingId == 2, TestContext.Current.CancellationToken));
        }

        List<LedgerEntryRow> ledger = await LedgerAsync(Database, city);
        Assert.Equal(
            ["coins 40 140 REFUND_DEMOLISH command " + requestId, "logs -30 0 DEMOLISH_GOODS_LOST command " + requestId],
            ledger.Where(row => row.Reason is "REFUND_DEMOLISH" or "DEMOLISH_GOODS_LOST").Select(Line).Order(StringComparer.Ordinal));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>Moving the warehouse updates its row's tile and keeps its goods; nothing is paid.</summary>
    [Fact]
    public async Task Post_MoveBuilding_StoresTheNewTileAndKeepsTheStore()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1), Warehouse(2, logs: 12, planks: 3));

        ApiResponse response = await PostAsync(player, "move-building", "\"buildingId\":2,\"x\":7,\"y\":9");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        CityState stored = (await LoadAsync(Factory, player)).State;
        Assert.True(stored.TryGetBuilding(2, out Building? warehouse));
        Assert.Equal((7, 9, 12L, 3L), (warehouse!.X, warehouse.Y, warehouse.Store[new ItemId("logs")], warehouse.Store[new ItemId("planks")]));
        Assert.Equal(_purse, stored.Purse);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// Cancelling a research the player started: the slot is free, half the Trade Charter's 150 coins come back as one <c>REFUND_RESEARCH</c>
    /// row (+75) with the request id; the audit is clean.
    /// </summary>
    [Fact]
    public async Task Post_CancelResearch_StoresTheFreeSlotAndTheRefund()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, 200, House(1), Scriptorium(2));
        Assert.Equal(HttpStatusCode.OK, (await PostAsync(player, "start-research", "\"researchId\":\"trade_charter\"")).Status);
        Guid requestId = Guid.CreateVersion7();

        ApiResponse response = await PostAsync(player, "cancel-research", "\"researchId\":\"trade_charter\"", requestId);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null((await LoadAsync(Factory, player)).State.ActiveResearch);
        LedgerEntryRow refund = Assert.Single(await LedgerAsync(Database, city), row => row.Reason == "REFUND_RESEARCH");
        Assert.Equal(("coins", 75L, 125L, requestId.ToString()), (refund.ItemId, refund.Delta, refund.BalanceAfter, refund.RefId));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// Placing the one well the city owns stores a <c>city_placed_decorations</c> row and removes the <c>city_decorations</c> row; a second
    /// well is <c>DECORATION_NOT_OWNED</c> and stores nothing; putting it away brings the owned row back and deletes the placed one.
    /// </summary>
    [Fact]
    public async Task Post_PlaceAndPutAwayDecoration_MovesTheRowsAndNeverPlacesMoreThanOwned()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));
        await using (CityBuilderDbContext db = Database.CreateContext())
        {
            db.CityDecorations.Add(new CityDecorationRow { CityId = city, DecorationId = "well", Count = 1 });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        ApiResponse placed = await PostAsync(player, "place-decoration", "\"decorationId\":\"well\",\"x\":7,\"y\":9");
        ApiResponse second = await PostAsync(player, "place-decoration", "\"decorationId\":\"well\",\"x\":7,\"y\":10");
        (List<CityPlacedDecorationRow> placedRows, List<CityDecorationRow> ownedRows) = await DecorationRowsAsync(city);

        Assert.Equal(HttpStatusCode.OK, placed.Status);
        Assert.Equal("DECORATION_NOT_OWNED", (string?)second.Json()["code"]);
        Assert.Equal([("well", (short)7, (short)9)], placedRows.Select(row => (row.DecorationId, row.X, row.Y)));
        Assert.Empty(ownedRows);

        Assert.Equal(HttpStatusCode.OK, (await PostAsync(player, "put-away-decoration", "\"x\":7,\"y\":9")).Status);
        (placedRows, ownedRows) = await DecorationRowsAsync(city);
        Assert.Empty(placedRows);
        Assert.Equal([("well", 1L)], ownedRows.Select(row => (row.DecorationId, row.Count)));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// A player can't touch another player's building: the token picks the city, so naming the other city's woodcutter id (which this city
    /// doesn't have) is <c>BUILDING_NOT_FOUND</c> for a demolish and a move, and the other city's row is unchanged.
    /// </summary>
    [Fact]
    public async Task Security_DemolishOrMove_AnotherPlayersBuilding_IsNotFoundAndChangesNothing()
    {
        (Guid owner, Guid ownerCity) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1), Woodcutter(2, BuildingPhase.Idle, 0, logs: 30));
        (Guid other, Guid _) = await StoreCityAsync(Factory, "intruder", _purse, House(1));
        string before = await BuildingAsync(Database, ownerCity, 2);

        ApiResponse demolish = await PostAsync(other, "demolish-building", "\"buildingId\":2,\"confirmLoss\":true");
        ApiResponse move = await PostAsync(other, "move-building", "\"buildingId\":2,\"x\":7,\"y\":9");

        Assert.Equal(("BUILDING_NOT_FOUND", "BUILDING_NOT_FOUND"), ((string?)demolish.Json()["code"], (string?)move.Json()["code"]));
        Assert.Equal(before, await BuildingAsync(Database, ownerCity, 2));
        await AssertSoundAsync(Factory, Database, owner, ownerCity);
    }

    /// <summary>Posts a town-management command with a new or the given request id.</summary>
    /// <param name="player">The player.</param>
    /// <param name="command">The endpoint's last segment.</param>
    /// <param name="fields">The body's fields after the request id.</param>
    /// <param name="requestId">The request id; a new one when null.</param>
    /// <returns>The answer.</returns>
    private Task<ApiResponse> PostAsync(Guid player, string command, string fields, Guid? requestId = null) =>
        ApiClient.PostAsync(
            Factory, "/api/v1/commands/" + command, player, $$"""{"requestId":"{{requestId ?? Guid.CreateVersion7()}}",{{fields}}}""");

    /// <summary>The stored <c>cities</c> row.</summary>
    /// <param name="city">The city.</param>
    /// <returns>The row.</returns>
    private async Task<CityRow> CityRowAsync(Guid city)
    {
        await using CityBuilderDbContext db = Database.CreateContext();
        return await db.Cities.AsNoTracking().SingleAsync(row => row.Id == city, TestContext.Current.CancellationToken);
    }

    /// <summary>The city's stored placed and owned decoration rows.</summary>
    /// <param name="city">The city.</param>
    /// <returns>Both lists.</returns>
    private async Task<(List<CityPlacedDecorationRow> Placed, List<CityDecorationRow> Owned)> DecorationRowsAsync(Guid city)
    {
        await using CityBuilderDbContext db = Database.CreateContext();
        return (
            await db.CityPlacedDecorations.AsNoTracking().Where(row => row.CityId == city).ToListAsync(TestContext.Current.CancellationToken),
            await db.CityDecorations.AsNoTracking().Where(row => row.CityId == city).ToListAsync(TestContext.Current.CancellationToken));
    }
}
