using System.Net;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Contracts;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation.State;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using static CityBuilder.IntegrationTests.Commands.DatabaseCommands;
using static CityBuilder.IntegrationTests.Commands.HandBuiltCities;
using static CityBuilder.IntegrationTests.Concurrency.SoundCity;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Commands;

/// <summary>
/// <c>POST /api/v1/commands/fulfil-order</c> (M1-05) over HTTP on PostgreSQL: the stored <c>city_orders</c> and <c>city_order_goods</c>
/// rows, the purse, the Trading Post's store, the <c>ORDER_GOODS</c> and <c>ORDER_PAYMENT</c> ledger rows and the receipt; the caravan with
/// its decoration; the replay; every refusal storing nothing; a closed board a settle opens; and the races (two fulfils, then 50 at once),
/// each ending with the ledger audit and the soundness check (<see cref="Concurrency.SoundCity"/>). The city is <see cref="OrderCity"/>,
/// stored by <see cref="HandBuiltCities.StoreOrderCityAsync"/>.
/// </summary>
/// <param name="server">The run's PostgreSQL server; each test gets a fresh database on it.</param>
[Trait("Category", "Integration")]
public sealed class FulfilOrderDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The endpoint under test.</summary>
    private const string _path = "/api/v1/commands/fulfil-order";

    /// <summary>
    /// Fulfilling order 4 stores slot 0 empty until the clock plus the refill wait with no goods rows, the purse 52 coins up, the Trading
    /// Post 20 logs down, an <c>ORDER_GOODS</c> row (−20 logs, balance 10) and an <c>ORDER_PAYMENT</c> row (+52 coins, balance 152), both
    /// with the request id as reference, and the receipt; the audit is clean.
    /// </summary>
    [Fact]
    public async Task Post_HeldOrder_StoresTheEmptySlotTheLedgerRowsAndTheReceipt()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);
        Guid requestId = Guid.CreateVersion7();

        ApiResponse response = await FulfilAsync(player, requestId, "0", 4);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        CityOrderRow slot = await OrderRowAsync(city, 0);
        Assert.Equal(((long?)null, (string?)null, (long?)(OrderCity.Clock + OrderCity.RefillSeconds)), (slot.OrderNumber, slot.MerchantId, slot.RefillAt));
        Assert.Empty(await GoodRowsAsync(city, 0));
        Assert.Equal(
            [$"coins 52 {OrderCity.Purse + 52} ORDER_PAYMENT command {requestId}", $"logs -20 10 ORDER_GOODS command {requestId}"],
            (await LedgerAsync(Database, city)).Where(row => row.Reason.StartsWith("ORDER_", StringComparison.Ordinal)).Select(Line).Order(StringComparer.Ordinal));
        CityState stored = (await LoadAsync(Factory, player)).State;
        Assert.Equal((OrderCity.Purse + 52, 10L), (stored.Purse, stored.Buildings[0].Store.Single(good => good.Key.Value == "logs").Value));
        Assert.Single(await ReceiptsAsync(Database, player));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// Fulfilling caravan 2 (a <c>null</c> slot) deletes the caravan's row (slot −1) and its goods rows, stores the bench in
    /// <c>city_decorations</c> and writes three ledger rows (−30 logs, −15 planks, +540 coins); the next caravan stays due at 86 400.
    /// </summary>
    [Fact]
    public async Task Post_Caravan_DeletesItsRowsAndStoresTheDecoration()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);

        ApiResponse response = await FulfilAsync(player, Guid.CreateVersion7(), "null", 2);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        await using CityBuilderDbContext db = Database.CreateContext();
        Assert.False(await db.CityOrders.AnyAsync(row => row.CityId == city && row.Slot == -1, TestContext.Current.CancellationToken));
        Assert.False(await db.CityOrderGoods.AnyAsync(row => row.CityId == city && row.Slot == -1, TestContext.Current.CancellationToken));
        CityDecorationRow bench = await db.CityDecorations.SingleAsync(row => row.CityId == city, TestContext.Current.CancellationToken);
        Assert.Equal(("bench", 1L), (bench.DecorationId, bench.Count));
        CityRow cityRow = await db.Cities.AsNoTracking().SingleAsync(row => row.Id == city, TestContext.Current.CancellationToken);
        Assert.Equal((long?)86_400, cityRow.NextCaravanAt);
        Assert.Equal(
            ["coins ORDER_PAYMENT 540", "logs ORDER_GOODS -30", "planks ORDER_GOODS -15"],
            (await LedgerAsync(Database, city)).Where(row => row.Reason.StartsWith("ORDER_", StringComparison.Ordinal))
                .Select(row => $"{row.ItemId} {row.Reason} {row.Delta}").Order(StringComparer.Ordinal));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>The same request again answers the stored response and pays once: one <c>ORDER_PAYMENT</c> row, the purse up 52 once.</summary>
    [Fact]
    public async Task Post_SameRequestAgain_PaysOnce()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);
        Guid requestId = Guid.CreateVersion7();
        ApiResponse first = await FulfilAsync(player, requestId, "0", 4);

        ApiResponse retry = await FulfilAsync(player, requestId, "0", 4);

        Assert.Equal((HttpStatusCode.OK, first.Body), (retry.Status, retry.Body));
        Assert.Single(await LedgerAsync(Database, city), row => row.Reason == "ORDER_PAYMENT");
        Assert.Equal(OrderCity.Purse + 52, (await LoadAsync(Factory, player)).State.Purse);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// Every rule's refusal stores nothing but its player event: an order number the slot doesn't hold, an empty slot, a caravan that isn't
    /// in town (<c>ORDER_NOT_FOUND</c>), a building that isn't a Trading Post (<c>ORDER_BUILDING_MISSING</c>), and, in cities of their own,
    /// a Trading Post short of the goods (<c>ORDER_GOODS_SHORT</c>) and a paused one (<c>ORDER_BUILDING_PAUSED</c>).
    /// </summary>
    [Fact]
    public async Task Post_RuleRefuses_StoresNothingButTheEvents()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);
        (Guid shortPlayer, Guid shortCity) = await StoreOrderCityAsync(Factory, Database, "short", store: [("logs", 19)]);
        (Guid pausedPlayer, Guid pausedCity) = await StoreOrderCityAsync(Factory, Database, "paused", paused: true);
        string before = await StoredAsync(Factory, Database, player, city);
        string shortBefore = await StoredAsync(Factory, Database, shortPlayer, shortCity);
        string pausedBefore = await StoredAsync(Factory, Database, pausedPlayer, pausedCity);

        string[] codes =
        [
            await CodeAsync(player, "0", 6),
            await CodeAsync(player, "1", 5),
            await CodeAsync(player, "null", 1),
            await CodeAsync(player, "0", 4, buildingId: 99),
            await CodeAsync(shortPlayer, "0", 4),
            await CodeAsync(pausedPlayer, "0", 4),
        ];

        Assert.Equal(["ORDER_NOT_FOUND", "ORDER_NOT_FOUND", "ORDER_NOT_FOUND", "ORDER_BUILDING_MISSING", "ORDER_GOODS_SHORT", "ORDER_BUILDING_PAUSED"], codes);
        await AssertStoredWithRefusalsAsync(Factory, Database, player, city, before, codes[..4]);
        await AssertStoredWithRefusalsAsync(Factory, Database, shortPlayer, shortCity, shortBefore, codes[4]);
        await AssertStoredWithRefusalsAsync(Factory, Database, pausedPlayer, pausedCity, pausedBefore, codes[5]);
    }

    /// <summary>
    /// A stored city with a Trading Post and a closed board (as the migration leaves one) gets its board on the next settle: slots 0 to 2
    /// hold orders 1 to 3 with their goods rows, caravan 1 is in town, the next order is 4; one of the new orders can then be fulfilled.
    /// </summary>
    [Fact]
    public async Task Settle_ClosedBoardWithATradingPost_OpensItAndStoresTheOrders()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database, store: [("logs", 40), ("planks", 40)], open: false);
        Factory.Clock.Advance(TimeSpan.FromSeconds(1));

        await SettleAsync(Factory, player);

        await using (CityBuilderDbContext db = Database.CreateContext())
        {
            CityRow cityRow = await db.Cities.AsNoTracking().SingleAsync(row => row.Id == city, TestContext.Current.CancellationToken);
            Assert.Equal((true, 4L, 1L), (cityRow.OrdersOpen, cityRow.NextOrderNumber, cityRow.CaravansArrived));
            List<CityOrderRow> orders = await db.CityOrders.AsNoTracking().Where(row => row.CityId == city).OrderBy(row => row.Slot)
                .ToListAsync(TestContext.Current.CancellationToken);
            Assert.Equal(["-1 1", "0 1", "1 2", "2 3"], orders.Select(row => $"{row.Slot} {row.OrderNumber}"));
            Assert.All(orders, row => Assert.True(db.CityOrderGoods.Any(good => good.CityId == city && good.Slot == row.Slot), $"slot {row.Slot} has no goods"));
        }

        ApiResponse response = await FulfilAsync(player, Guid.CreateVersion7(), "0", 1);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// Two fulfils of order 4 at once under two request ids: the city's row lock puts them one after the other, so exactly one is paid and
    /// the other is <c>ORDER_NOT_FOUND</c> (the slot is empty by then); one <c>ORDER_PAYMENT</c> row; the city is sound.
    /// </summary>
    [Fact]
    public async Task Security_TwoFulfilsRacing_PayExactlyOnce()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);

        ApiResponse[] responses = await Task.WhenAll(
            FulfilAsync(player, Guid.CreateVersion7(), "0", 4), FulfilAsync(player, Guid.CreateVersion7(), "0", 4));

        Assert.Equal(["OK", "ORDER_NOT_FOUND"], Outcomes(responses));
        Assert.Single(await LedgerAsync(Database, city), row => row.Reason == "ORDER_PAYMENT");
        Assert.Equal(OrderCity.Purse + 52, (await LoadAsync(Factory, player)).State.Purse);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// 50 fulfils of the caravan at once, each with its own request id: exactly one is paid; every other is <c>ORDER_NOT_FOUND</c>, or
    /// <c>CONCURRENCY_CONFLICT</c> where it gave up waiting for the lock. One <c>ORDER_PAYMENT</c> row, the purse up 540 once, one bench, and
    /// the audit is clean.
    /// </summary>
    [Fact]
    public async Task Security_FiftyCaravanFulfilsAtOnce_PayExactlyOnce()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);

        ApiResponse[] responses = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => FulfilAsync(player, Guid.CreateVersion7(), "null", 2)));

        string[] outcomes = Outcomes(responses);
        Assert.Single(outcomes, outcome => outcome == "OK");
        Assert.All(outcomes.Where(outcome => outcome != "OK"), outcome => Assert.Contains(outcome, (string[])["ORDER_NOT_FOUND", "CONCURRENCY_CONFLICT"]));
        Assert.Single(await LedgerAsync(Database, city), row => row.Reason == "ORDER_PAYMENT");
        CityState stored = (await LoadAsync(Factory, player)).State;
        Assert.Equal((OrderCity.Purse + 540, 1L), (stored.Purse, stored.OwnedDecorations.Single().Value));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>Stockpiling survives a fresh database read and keeps order fulfilment and ledger reconciliation available.</summary>
    [Fact]
    public async Task SetStockpile_ReloadAndFulfil_KeepsTheModeAndReconciles()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);
        Assert.False((await LoadAsync(Factory, player)).State.Buildings[0].Stockpile);
        ApiResponse changed = await ApiClient.PostAsync(Factory, "/api/v1/commands/set-stockpile", player,
            $$"""{"requestId":"{{Guid.CreateVersion7()}}","buildingId":{{OrderCity.TradingPostId}},"stockpile":true}""");
        Assert.Equal(HttpStatusCode.OK, changed.Status);
        Assert.True((await LoadAsync(Factory, player)).State.Buildings[0].Stockpile);

        Assert.Equal(HttpStatusCode.OK, (await FulfilAsync(player, Guid.CreateVersion7(), "0", 4)).Status);
        Assert.True((await LoadAsync(Factory, player)).State.Buildings[0].Stockpile);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>A Trading Post and a held card survive the migration from the preceding schema in an isolated test database.</summary>
    [Fact]
    public async Task SetStockpile_PreviousSchema_GivesExistingPostImmediateSalesAndKeepsItsCard()
    {
        (Guid player, Guid _) = await StoreOrderCityAsync(Factory, Database);
        await using CityBuilderDbContext db = Database.CreateContext();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        IMigrator migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261222185336_CourierWalkOrigin", cancellationToken);
        await migrator.MigrateAsync(cancellationToken: cancellationToken);

        CityState state = (await LoadAsync(Factory, player)).State;
        Assert.False(state.Buildings[0].Stockpile);
        Assert.Equal(4L, state.Orders.Slots[0].Order!.Number);
        Assert.Equal(20L, state.Buildings[0].Store.Single(good => good.Key.Value == "planks").Value);
    }

    /// <summary>Fulfils an order from the Trading Post (or another building) with the request id.</summary>
    /// <param name="player">The player.</param>
    /// <param name="requestId">The request id.</param>
    /// <param name="slot">The slot as JSON (<c>null</c> for the caravan).</param>
    /// <param name="orderNumber">The order number.</param>
    /// <param name="buildingId">The building id.</param>
    /// <returns>The answer.</returns>
    private Task<ApiResponse> FulfilAsync(Guid player, Guid requestId, string slot, long orderNumber, int buildingId = OrderCity.TradingPostId) =>
        ApiClient.PostAsync(
            Factory, _path, player, $$"""{"requestId":"{{requestId}}","buildingId":{{buildingId}},"slot":{{slot}},"orderNumber":{{orderNumber}}}""");

    /// <summary>Sends a fulfil that a rule refuses and gives its error code.</summary>
    /// <param name="player">The player.</param>
    /// <param name="slot">The slot as JSON.</param>
    /// <param name="orderNumber">The order number.</param>
    /// <param name="buildingId">The building id.</param>
    /// <returns>The code.</returns>
    private async Task<string> CodeAsync(Guid player, string slot, long orderNumber, int buildingId = OrderCity.TradingPostId) =>
        (string)(await FulfilAsync(player, Guid.CreateVersion7(), slot, orderNumber, buildingId)).Json()["code"]!;

    /// <summary>The stored <c>city_orders</c> row of the slot.</summary>
    /// <param name="city">The city.</param>
    /// <param name="slot">The slot (−1 the caravan).</param>
    /// <returns>The row.</returns>
    private async Task<CityOrderRow> OrderRowAsync(Guid city, short slot)
    {
        await using CityBuilderDbContext db = Database.CreateContext();
        return await db.CityOrders.AsNoTracking().SingleAsync(row => row.CityId == city && row.Slot == slot, TestContext.Current.CancellationToken);
    }

    /// <summary>The stored <c>city_order_goods</c> rows of the slot.</summary>
    /// <param name="city">The city.</param>
    /// <param name="slot">The slot (−1 the caravan).</param>
    /// <returns>The rows.</returns>
    private async Task<List<CityOrderGoodRow>> GoodRowsAsync(Guid city, short slot)
    {
        await using CityBuilderDbContext db = Database.CreateContext();
        return await db.CityOrderGoods.AsNoTracking().Where(row => row.CityId == city && row.Slot == slot).ToListAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>The answers as their codes in ordinal order, <c>OK</c> for a 200.</summary>
    /// <param name="responses">The answers.</param>
    /// <returns>The sorted outcomes.</returns>
    private static string[] Outcomes(ApiResponse[] responses) =>
        [.. responses.Select(response => response.Status == HttpStatusCode.OK ? "OK" : (string)response.Json()["code"]!).Order(StringComparer.Ordinal)];
}
