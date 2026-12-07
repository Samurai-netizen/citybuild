using CityBuilder.Application.Tests.Cities;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.State;

namespace CityBuilder.Application.Tests.Commands;

/// <summary>
/// Merchant orders for the command tests (M1-05): <see cref="SettleFixture"/>'s content with a market (a warehouse holding 200 logs and 200
/// planks, the order building) and orders, and a city at clock 1 000 whose board is open. The other fixtures' cities have no market, so their
/// boards stay closed on this content too.
/// </summary>
internal static class OrderFixture
{
    /// <summary>The market's id in <see cref="City"/>.</summary>
    public const int MarketId = 1;

    /// <summary>The refill wait of the content's only tier, in seconds.</summary>
    public const long RefillSeconds = 1200;

    /// <summary>The city clock of <see cref="City"/>.</summary>
    public const long Clock = 1000;

    /// <summary>
    /// The content: <see cref="SettleFixture.ContentData"/> plus the market and orders: 3 slots, a day of 86 400 s from 3 600, prices logs 2
    /// and planks 5; merchants <c>forester</c> (logs), <c>joiner</c> (planks), the mixer <c>steward</c> and the caravan's <c>trader</c>; one
    /// tier (logs 10–30, planks 5–15, 1–2 kinds, 1 300–1 500 ‰, refill <see cref="RefillSeconds"/>); a caravan of 2–3 kinds, 3 × the amounts,
    /// 2 000 ‰, every second one bringing the lamp.
    /// </summary>
    public static GameContent Content { get; } = CreateContent();

    /// <summary>
    /// A city at <see cref="Clock"/> with 5 coins, the market (id <see cref="MarketId"/>, finished, holding <paramref name="store"/>: by default
    /// 100 logs and 50 planks; paused when <paramref name="paused"/>) and an open board: slot 0 holds order 1 (forester, 20 logs, 52 coins),
    /// slot 1 is empty until 2 200, slot 2 holds order 3 (steward, 10 logs and 5 planks, 60 coins); the next order is 4; caravan 2 is in town
    /// (trader, 60 logs and 30 planks, 540 coins, the lamp), the next is due at 3 600.
    /// </summary>
    /// <param name="store">The market's goods.</param>
    /// <param name="paused">Whether the market is paused.</param>
    /// <returns>A new state each call.</returns>
    public static CityState City((string Item, long Quantity)[]? store = null, bool paused = false)
    {
        var market = new Building(
            MarketId, new BuildingTypeId("market"), 0, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0,
            SettleFixture.Store(store ?? [("logs", 100), ("planks", 50)]), paused: paused);
        var board = new OrderBoard(
            -7,
            1_789_999_000,
            true,
            [
                new OrderSlot(new MerchantOrder(1, new MerchantId("forester"), SettleFixture.Store(("logs", 20)), 52, 900)),
                new OrderSlot(2200),
                new OrderSlot(new MerchantOrder(3, new MerchantId("steward"), SettleFixture.Store(("logs", 10), ("planks", 5)), 60, 950)),
            ],
            4,
            new MerchantOrder(2, new MerchantId("trader"), SettleFixture.Store(("logs", 60), ("planks", 30)), 540, 800, new DecorationId("lamp")),
            3600,
            2);
        return new CityState(
            Clock, 1, 2, 5, [market], [], activeResearch: null,
            chronicle: new ChronicleState(1, null, null, null, 0, 0, false), orders: board);
    }

    /// <summary>A repository with <see cref="City"/> as the player's city, last settled at <see cref="SettleFixture.LastSettled"/>.</summary>
    /// <param name="state">The city; <see cref="City"/> by default.</param>
    /// <returns>The repository.</returns>
    public static InMemoryCityRepository Repository(CityState? state = null) =>
        SettleFixture.RepositoryWith(state ?? City(), contentVersion: Content.ContentVersion);

    /// <summary>Builds <see cref="Content"/>.</summary>
    /// <returns>The content.</returns>
    private static GameContent CreateContent()
    {
        GameContentData data = SettleFixture.ContentData();
        data.ContentVersion = "settle-test-orders-1";
        data.Buildings!.Add(new BuildingData
        {
            Id = "market",
            Name = "Market",
            Kind = "warehouse",
            Era = 1,
            AvailableAtStart = true,
            Cost = new() { ["coins"] = 10 },
            BuildSeconds = SettleFixture.StartClock,
            Levels = [new BuildingLevelData { Level = 1, Storage = new() { ["logs"] = 200, ["planks"] = 200 } }],
        });
        data.Orders = new OrdersData
        {
            Building = "market",
            Slots = 3,
            DaySeconds = 86_400,
            DayStartSecond = 3_600,
            Prices = new() { ["logs"] = 2, ["planks"] = 5 },
            ShapeBudget = 4096,
            Merchants =
            [
                new MerchantData { Id = "forester", Name = "Forester", Items = ["logs"] },
                new MerchantData { Id = "joiner", Name = "Joiner", Items = ["planks"] },
                new MerchantData { Id = "steward", Name = "Steward" },
                new MerchantData { Id = "trader", Name = "Trader" },
            ],
            Mixer = "steward",
            Tiers =
            [
                new OrderTierData
                {
                    FromChapter = 1, Merchants = ["forester", "joiner"], Kinds = Range(1, 2),
                    Amounts = new() { ["logs"] = Range(10, 30), ["planks"] = Range(5, 15) }, MarkupPermille = Range(1300, 1500),
                    RefillSeconds = RefillSeconds,
                },
            ],
            Caravan = new CaravanData
            {
                Merchant = "trader",
                Kinds = Range(2, 3),
                AmountFactor = 3,
                MarkupPermille = 2000,
                DecorationEvery = 2,
                Decorations = ["lamp"],
            },
        };
        return SettleFixture.Build(data);
    }

    /// <summary>A content range.</summary>
    /// <param name="min">The smallest value.</param>
    /// <param name="max">The largest value.</param>
    /// <returns>The range.</returns>
    private static RangeData Range(long min, long max) => new() { Min = min, Max = max };
}
