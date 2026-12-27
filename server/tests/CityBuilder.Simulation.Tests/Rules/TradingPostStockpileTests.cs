using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>CR-0028: the Era I sale recipe starts only when its input stock reaches capacity in Stockpile mode.</summary>
public sealed class TradingPostStockpileTests
{
    /// <summary>The Era I Trading Post and its sales recipe.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>The material consumed by an ordinary sale.</summary>
    private static readonly ItemId _planks = new("planks");

    /// <summary>A shipment that leaves the post short does not start a sale. The next shipment fills it and starts exactly one cycle.</summary>
    [Fact]
    public void Advance_DeliveriesReachCapacity_StartsOnlyOneSaleAndSettlesInSteps()
    {
        CityState whole = WithDeliveries();
        CityState split = WithDeliveries();
        Assert.True(CityRules.SetStockpile(whole, _content, 1, true).IsOk);
        Assert.True(CityRules.SetStockpile(split, _content, 1, true).IsOk);

        Simulator.Advance(split, _content, 1);
        Building post = split.Buildings[0];
        Assert.Equal((39L, BuildingPhase.Idle), (post.GetStock(_planks), post.Phase));
        Assert.Equal("Stockpiling:planks", StallReason.Of(split, _content, post)?.ToString());

        Simulator.Advance(split, _content, 1);
        Assert.Equal((38L, BuildingPhase.Producing, 1002L), (post.GetStock(_planks), post.Phase, post.PhaseStartedAt));

        Simulator.Advance(split, _content, 180);
        Simulator.Advance(whole, _content, 182);
        Assert.Equal((38L, BuildingPhase.Idle, 10L), (post.GetStock(_planks), post.Phase, split.Purse));
        Assert.Equal((post.GetStock(_planks), post.Phase, split.Purse), (whole.Buildings[0].GetStock(_planks), whole.Buildings[0].Phase, whole.Purse));
    }

    /// <summary>An ordinary sale already in progress finishes, then below-capacity stock remains available for a manual order.</summary>
    [Fact]
    public void SetStockpile_CycleRunning_FinishesAndLeavesPlanksForManualOrders()
    {
        MerchantOrder order = new(1, new MerchantId("woodmonger"), [KeyValuePair.Create(_planks, 10L)], 60, 1000);
        CityState city = City(
            buildings: [Idle(1, "trading_post", 0, 0, workers: 1, store: [("planks", 14)])],
            orders: new OrderBoard(0, 0, true, [new OrderSlot(order), new OrderSlot(2000), new OrderSlot(2000)], 2, null, 3000, 1));

        Simulator.Advance(city, _content, 0);
        Assert.Equal(BuildingPhase.Producing, city.Buildings[0].Phase);
        Assert.True(CityRules.SetStockpile(city, _content, 1, true).IsOk);
        Simulator.Advance(city, _content, 120);
        Assert.Equal((12L, 10L), (city.Buildings[0].GetStock(_planks), city.Purse));
        Assert.True(MerchantRules.FulfilOrder(city, _content, 1, 0, 1).IsOk);
        Assert.False(MerchantRules.FulfilOrder(city, _content, 1, 0, 1).IsOk);
        Assert.Equal((2L, 70L), (city.Buildings[0].GetStock(_planks), city.Purse));
        Assert.True(CityRules.SetStockpile(city, _content, 1, false).IsOk);
        Simulator.Advance(city, _content, 0);
        Assert.Equal(BuildingPhase.Producing, city.Buildings[0].Phase);
    }

    /// <summary>A delivery covers the largest caravan's plank request without starting an ordinary sale.</summary>
    [Fact]
    public void FulfilCaravan_MaximumPlankOrder_CanBeStockpiledWithoutPausing()
    {
        CityState city = City(
            buildings: [Idle(1, "trading_post", 0, 0, workers: 1, store: [("logs", 40), ("planks", 29)]), Idle(2, "sawmill", 5, 0)],
            trips: [new Trip(1, 2, 1, _planks, 1, 990, 1001)]);
        MerchantOrder caravan = Enumerable.Range(1, 100)
            .Select(number => OrderGenerator.Caravan(city, _content, number, 1000)!)
            .Where(order => order.Goods.Any(good => good.Item == _planks))
            .MaxBy(order => order.Goods.Single(good => good.Item == _planks).Quantity)!;
        CityState stocked = City(
            buildings: city.Buildings.ToArray(),
            trips: city.Trips.ToArray(),
            orders: new OrderBoard(0, 0, true, [new OrderSlot(2000), new OrderSlot(2000), new OrderSlot(2000)], 1, caravan, 3000, caravan.Number));

        Assert.True(CityRules.SetStockpile(stocked, _content, 1, true).IsOk);
        Simulator.Advance(stocked, _content, 1);
        Assert.Equal((30L, BuildingPhase.Idle), (stocked.Buildings[0].GetStock(_planks), stocked.Buildings[0].Phase));
        Assert.True(MerchantRules.FulfilCaravan(stocked, _content, 1, caravan.Number).IsOk);
        Assert.Equal((0L, caravan.Price), (stocked.Buildings[0].GetStock(_planks), stocked.Purse));
    }

    /// <summary>A card saved before the reserve keeps its full quantity and remains manually payable.</summary>
    [Fact]
    public void FulfilOrder_SavedAtTheOldMaximum_KeepsItsTerms()
    {
        var order = new MerchantOrder(1, new MerchantId("woodmonger"), [KeyValuePair.Create(new ItemId("logs"), 40L)], 106, 1000);
        CityState city = City(
            buildings: [Idle(1, "trading_post", 0, 0, store: [("logs", 40)])],
            orders: new OrderBoard(0, 0, true, [new OrderSlot(order), new OrderSlot(2000), new OrderSlot(2000)], 2, null, 3000, 1));

        Simulator.Advance(city, _content, 1);
        Assert.True(MerchantRules.FulfilOrder(city, _content, 1, 0, order.Number).IsOk);
        Assert.Equal((0L, 106L), (city.Buildings[0].GetStock(new ItemId("logs")), city.Purse));
    }

    /// <summary>Finishing an upgrade preserves mode and uses the new effective limit of that Trading Post.</summary>
    [Fact]
    public void Advance_UpgradeFinishes_KeepsStockpileModeOnThatPost()
    {
        var upgrading = new Building(1, new BuildingTypeId("trading_post"), 0, 0, 1, 1,
            BuildingPhase.Upgrading, 1000, 1010, 2, 0, 0, 0, Pairs([("planks", 40)]));
        CityState city = City(buildings: [upgrading, Idle(2, "trading_post", 5, 0, workers: 1, store: [("planks", 2)])]);
        Assert.True(CityRules.SetStockpile(city, _content, 1, true).IsOk);

        Simulator.Advance(city, _content, 10);

        Assert.Equal((2, true, BuildingPhase.Idle), (upgrading.Level, upgrading.Stockpile, upgrading.Phase));
        Assert.False(city.Buildings[1].Stockpile);
        Assert.Equal(BuildingPhase.Producing, city.Buildings[1].Phase);
    }

    /// <summary>The command applies only to a finished order building in the acting city.</summary>
    [Theory]
    [InlineData(0, MutationErrorCode.BuildingNotFound)]
    [InlineData(2, MutationErrorCode.InvalidArgument)]
    [InlineData(3, MutationErrorCode.BuildingBusy)]
    public void SetStockpile_InvalidTarget_RefusesWithoutChangingCity(int buildingId, MutationErrorCode code)
    {
        CityState city = City(buildings: [Idle(1, "trading_post", 0, 0), Idle(2, "sawmill", 5, 0), Constructing(3, "trading_post", 5, 5, 1000, 1100)]);
        RulesAssert.Rejected(code, city, state => CityRules.SetStockpile(state, _content, buildingId, true));
    }

    /// <summary>A post with 38 planks and two resident trips that each bring one more at consecutive seconds.</summary>
    private static CityState WithDeliveries() =>
        City(
            buildings: [Idle(1, "trading_post", 0, 0, workers: 2, store: [("planks", 38)]), Idle(2, "sawmill", 5, 0)],
            trips: [new Trip(1, 2, 1, _planks, 1, 990, 1001), new Trip(2, 2, 1, _planks, 1, 991, 1002)]);
}
