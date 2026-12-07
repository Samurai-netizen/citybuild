using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using CityBuilder.Simulation.Tests.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>
/// Cancelling a running research (M1-06; <c>25</c> → Cancelling research, G39): <see cref="CityRules.CancelResearch"/> gives back the
/// content's share of its coins (the fixture: 500 ‰, rounded down), keeps nothing of the goods already delivered, and frees the slot at once.
/// Fixture numbers: carpentry costs 50 gold; better saws 60 gold and 5 boards.
/// </summary>
public sealed class CancelResearchTests
{
    /// <summary>Half of carpentry's 50 gold comes back and the slot is free: a research can start in the same second.</summary>
    [Fact]
    public void Cancel_RefundsTheShareAndFreesTheSlot()
    {
        CityState city = City(purse: 50, buildings: [Idle(1, "school", 0, 0)], activeResearch: new ActiveResearch(new ResearchId("carpentry"), 990, 1090));

        RulesAssert.Moved(CityRules.CancelResearch(city, TestContent, new ResearchId("carpentry")), spent: "", refunded: "gold=25");

        Assert.Null(city.ActiveResearch);
        Assert.Equal(75, city.Purse);
        RulesAssert.Ok(CityRules.StartResearch(city, TestContent, new ResearchId("carpentry")));
    }

    /// <summary>Goods already delivered to a waiting research are not given back: only the coins' share (60 → 30).</summary>
    [Fact]
    public void Cancel_Waiting_KeepsNothingOfTheDeliveredGoods()
    {
        CityState city = City(
            buildings: [Idle(1, "school", 0, 0)],
            completedResearch: ["carpentry"],
            activeResearch: new ActiveResearch(new ResearchId("better_saws"), null, null, [new(new ItemId("boards"), 3)]));

        RulesAssert.Moved(CityRules.CancelResearch(city, TestContent, new ResearchId("better_saws")), spent: "", refunded: "gold=30");

        Assert.Equal(0, CityQueries.Total(city, TestContent, new ItemId("boards")));
    }

    /// <summary>Content without a cancel share gives nothing back, but the research still stops.</summary>
    [Fact]
    public void Cancel_WithoutAShare_GivesNothingBack()
    {
        GameContent content = ContentAssert.Valid(ContentFixture.ValidWith(data =>
        {
            Extend(data);
            data.Rules!.CancelResearchRefundPermille = null;
        }));
        CityState city = City(activeResearch: new ActiveResearch(new ResearchId("carpentry"), 990, 1090));

        RulesAssert.Moved(CityRules.CancelResearch(city, content, new ResearchId("carpentry")), spent: "", refunded: "");

        Assert.Null(city.ActiveResearch);
    }

    /// <summary>Nothing running, or another research running: refused.</summary>
    [Fact]
    public void Cancel_NotRunning_IsRefused()
    {
        RulesAssert.Rejected(MutationErrorCode.ResearchNotRunning, City(), city => CityRules.CancelResearch(city, TestContent, new ResearchId("carpentry")));
        RulesAssert.Rejected(
            MutationErrorCode.ResearchNotRunning,
            City(activeResearch: new ActiveResearch(new ResearchId("carpentry"), 990, 1090)),
            city => CityRules.CancelResearch(city, TestContent, new ResearchId("better_saws")));
    }
}
