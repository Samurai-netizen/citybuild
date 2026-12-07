using System.Net;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Contracts;
using CityBuilder.IntegrationTests.Postgres;
using Microsoft.EntityFrameworkCore;
using static CityBuilder.IntegrationTests.Commands.DatabaseCommands;
using static CityBuilder.IntegrationTests.Commands.HandBuiltCities;
using static CityBuilder.IntegrationTests.Concurrency.SoundCity;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Commands;

/// <summary>
/// <c>POST /api/v1/commands/dismiss-order</c> (M1-05) over HTTP on PostgreSQL: the stored empty slot with its refill second and no ledger
/// row; the replay; a refusal storing nothing; the refill a later settle stores; and two dismisses racing. The city is <see cref="OrderCity"/>,
/// stored by <see cref="HandBuiltCities.StoreOrderCityAsync"/>.
/// </summary>
/// <param name="server">The run's PostgreSQL server; each test gets a fresh database on it.</param>
[Trait("Category", "Integration")]
public sealed class DismissOrderDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The endpoint under test.</summary>
    private const string _path = "/api/v1/commands/dismiss-order";

    /// <summary>
    /// Dismissing order 6 stores slot 2 empty until the clock plus the refill wait, deletes its goods rows, writes no ledger row and stores
    /// the receipt; the purse and the Trading Post are as they were.
    /// </summary>
    [Fact]
    public async Task Post_HeldOrder_StoresTheEmptySlotAndNoLedgerRow()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);
        List<LedgerEntryRow> ledgerBefore = await LedgerAsync(Database, city);

        ApiResponse response = await DismissAsync(player, Guid.CreateVersion7(), 2, 6);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        await using CityBuilderDbContext db = Database.CreateContext();
        CityOrderRow slot = await db.CityOrders.AsNoTracking().SingleAsync(row => row.CityId == city && row.Slot == 2, TestContext.Current.CancellationToken);
        Assert.Equal(((long?)null, (long?)(OrderCity.Clock + OrderCity.RefillSeconds)), (slot.OrderNumber, slot.RefillAt));
        Assert.False(await db.CityOrderGoods.AnyAsync(row => row.CityId == city && row.Slot == 2, TestContext.Current.CancellationToken));
        Assert.Equal(ledgerBefore.Select(Line), (await LedgerAsync(Database, city)).Select(Line));
        Assert.Single(await ReceiptsAsync(Database, player));
        Assert.Equal(OrderCity.Purse, (await LoadAsync(Factory, player)).State.Purse);
    }

    /// <summary>The same request again answers the stored response and stores one receipt.</summary>
    [Fact]
    public async Task Post_SameRequestAgain_AnswersTheStoredResponse()
    {
        (Guid player, _) = await StoreOrderCityAsync(Factory, Database);
        Guid requestId = Guid.CreateVersion7();
        ApiResponse first = await DismissAsync(player, requestId, 2, 6);

        ApiResponse retry = await DismissAsync(player, requestId, 2, 6);

        Assert.Equal((HttpStatusCode.OK, first.Body), (retry.Status, retry.Body));
        Assert.Single(await ReceiptsAsync(Database, player));
    }

    /// <summary>An empty slot and a number the slot doesn't hold are <c>ORDER_NOT_FOUND</c> and store nothing but their player events.</summary>
    [Fact]
    public async Task Post_NoSuchOrder_StoresNothingButTheEvents()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);
        string before = await StoredAsync(Factory, Database, player, city);

        ApiResponse empty = await DismissAsync(player, Guid.CreateVersion7(), 1, 5);
        ApiResponse other = await DismissAsync(player, Guid.CreateVersion7(), 2, 4);

        Assert.Equal(["ORDER_NOT_FOUND", "ORDER_NOT_FOUND"], [(string)empty.Json()["code"]!, (string)other.Json()["code"]!]);
        await AssertStoredWithRefusalsAsync(Factory, Database, player, city, before, "ORDER_NOT_FOUND", "ORDER_NOT_FOUND");
    }

    /// <summary>
    /// After a dismiss, a settle past the refill second stores the new orders: slots 1 and 2 (both due at 2 200) hold orders 7 and 8 in slot
    /// order with their goods rows, and the next order is 9.
    /// </summary>
    [Fact]
    public async Task Settle_PastTheRefillSecond_StoresTheNewOrders()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);
        Assert.Equal(HttpStatusCode.OK, (await DismissAsync(player, Guid.CreateVersion7(), 2, 6)).Status);
        Factory.Clock.Advance(TimeSpan.FromSeconds(OrderCity.RefillSeconds));

        await SettleAsync(Factory, player);

        await using CityBuilderDbContext db = Database.CreateContext();
        CityRow cityRow = await db.Cities.AsNoTracking().SingleAsync(row => row.Id == city, TestContext.Current.CancellationToken);
        Assert.Equal(9L, cityRow.NextOrderNumber);
        List<CityOrderRow> slots = await db.CityOrders.AsNoTracking().Where(row => row.CityId == city && row.Slot >= 0).OrderBy(row => row.Slot)
            .ToListAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["0 4 ", "1 7 ", "2 8 "], slots.Select(row => $"{row.Slot} {row.OrderNumber} {row.RefillAt}"));
        Assert.True(await db.CityOrderGoods.AnyAsync(row => row.CityId == city && row.Slot == 1, TestContext.Current.CancellationToken));
        Assert.True(await db.CityOrderGoods.AnyAsync(row => row.CityId == city && row.Slot == 2, TestContext.Current.CancellationToken));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// Two dismisses of order 6 at once under two request ids: the city's row lock puts them one after the other, so one empties the slot and
    /// the other is <c>ORDER_NOT_FOUND</c>; the slot's refill second is the first dismiss's.
    /// </summary>
    [Fact]
    public async Task Security_TwoDismissesRacing_EmptyTheSlotOnce()
    {
        (Guid player, Guid city) = await StoreOrderCityAsync(Factory, Database);

        ApiResponse[] responses = await Task.WhenAll(DismissAsync(player, Guid.CreateVersion7(), 2, 6), DismissAsync(player, Guid.CreateVersion7(), 2, 6));

        Assert.Equal(
            ["OK", "ORDER_NOT_FOUND"],
            responses.Select(response => response.Status == HttpStatusCode.OK ? "OK" : (string)response.Json()["code"]!).Order(StringComparer.Ordinal));
        Assert.Equal(OrderCity.Clock + OrderCity.RefillSeconds, (await LoadAsync(Factory, player)).State.Orders.Slots[2].RefillAt);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>Dismisses an order with the request id.</summary>
    /// <param name="player">The player.</param>
    /// <param name="requestId">The request id.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="orderNumber">The order number.</param>
    /// <returns>The answer.</returns>
    private Task<ApiResponse> DismissAsync(Guid player, Guid requestId, int slot, long orderNumber) =>
        ApiClient.PostAsync(Factory, _path, player, $$"""{"requestId":"{{requestId}}","slot":{{slot}},"orderNumber":{{orderNumber}}}""");
}
