using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Content.Data;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using CityBuilder.Simulation.Tests.State;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.Rules;

/// <summary>Checks financing, delivery priority and automatic handoff for a prepared research project.</summary>
public sealed class PreparedResearchTests
{
    /// <summary>The active prerequisite takes 50 seconds with the two assigned workers.</summary>
    private static readonly ResearchId _carpentry = new("carpentry");

    /// <summary>The prepared project takes 100 seconds after its prerequisite and five wood are in.</summary>
    private static readonly ResearchId _betterSaws = new("better_saws");

    /// <summary>Both projects receive wood at the school.</summary>
    private static readonly ItemId _wood = new("wood");

    /// <summary>Deliveries fill the active project first. The prepared project can work only after promotion and the last delivery.</summary>
    [Theory]
    [InlineData(10, 55)]
    [InlineData(55, 55)]
    [InlineData(100, 100)]
    public void Advance_PreparedProjectBeginsOnlyAfterPrerequisiteAndGoods(long lastArrival, long startsAt)
    {
        GameContent content = WithPreparation();
        CityState city = City(clock: 0, purse: 200,
            buildings: [Idle(1, "depot", 0, 0), Idle(2, "school", 1, 0, workers: 2), Idle(3, "hut", 2, 0)],
            trips: [Trip(1, 1, 2, "wood", 6, 0, 5), Trip(2, 1, 2, "wood", 2, 0, lastArrival)]);
        RulesAssert.Moved(CityRules.StartResearch(city, content, _carpentry), "gold=50", "");
        RulesAssert.Moved(CityRules.StartResearch(city, content, _betterSaws), "gold=61", "");
        Assert.Equal(8, CityQueries.ResearchNeedAt(city, content, city.Buildings[1], _wood));

        Assert.Equal(6, Simulator.Advance(city, content, 5).Delivered[_wood]);
        Assert.Equal(_carpentry, city.ActiveResearch?.Id);
        Assert.Equal(55, city.ActiveResearch?.EndsAt);
        Assert.Equal(2, CityQueries.ResearchNeedAt(city, content, city.Buildings[1], _wood));
        Assert.Empty(Simulator.Advance(city, content, 49).CompletedResearch);
        Assert.Equal(_carpentry, city.ActiveResearch?.Id);

        Assert.Equal(_carpentry, Assert.Single(Simulator.Advance(city, content, 1).CompletedResearch));
        Assert.Equal(_betterSaws, city.ActiveResearch?.Id);
        if (lastArrival > 55)
        {
            Assert.Null(city.ActiveResearch?.StartedAt);
            Simulator.Advance(city, content, lastArrival - 55);
        }

        Assert.Equal(startsAt, city.ActiveResearch?.StartedAt);
        Assert.Equal(startsAt + 100, city.ActiveResearch?.EndsAt);
        Assert.Equal(2, city.Buildings[1].AssignedWorkers);
        Assert.Equal(89, city.Purse);
        Assert.Equal(_betterSaws, Assert.Single(Simulator.Advance(city, content, 100).CompletedResearch));
    }

    /// <summary>Only a separate same-era project with no other missing prerequisites can be prepared, and only one fits.</summary>
    [Fact]
    public void StartResearch_InvalidPreparationKeepsExistingProjectsAndPurse()
    {
        GameContent content = WithPreparation();
        CityState city = City(purse: 112, buildings: [Idle(1, "school", 0, 0)]);
        RulesAssert.Ok(CityRules.StartResearch(city, content, _carpentry));
        RulesAssert.Rejected(MutationErrorCode.ResearchInProgress, city, c => CityRules.StartResearch(c, content, _carpentry));
        RulesAssert.Rejected(MutationErrorCode.ResearchLocked, city, c => CityRules.StartResearch(c, content, new ResearchId("guild")));
        RulesAssert.Rejected(MutationErrorCode.ResearchLocked, city, c => CityRules.StartResearch(c, content, new ResearchId("warehouses")));
        RulesAssert.Ok(CityRules.StartResearch(city, content, _betterSaws));
        RulesAssert.Rejected(MutationErrorCode.ResearchInProgress, city, c => CityRules.StartResearch(c, content, new ResearchId("tallying")));
        Assert.Equal(_carpentry, city.ActiveResearch?.Id);
        Assert.Equal(8, CityQueries.ResearchNeedAt(city, content, city.Buildings[0], _wood));
        Assert.Equal(1, city.Purse);
    }

    /// <summary>Preparation only applies to catalogs that enable it and give the Scriptorium a staffed work rate.</summary>
    [Fact]
    public void Content_PreparationRequiresStaffedResearch()
    {
        GameContentData data = ContentFixture.ValidWith(Extend);
        data.Rules!.AllowPreparedResearch = true;
        ContentAssert.SingleError(data, ContentErrorCode.InvalidScienceLevel, "rules.researchBaselineWorkers");
    }

    /// <summary>Preparation stays disabled even with staffed research if the catalog omits the option.</summary>
    [Fact]
    public void StartResearch_LegacyCatalogStillRejectsSecondProject()
    {
        GameContent content = WithPreparation(data => data.Rules!.AllowPreparedResearch = null);
        CityState city = SchoolTown();
        RulesAssert.Ok(CityRules.StartResearch(city, content, _carpentry));
        RulesAssert.Rejected(MutationErrorCode.ResearchInProgress, city, c => CityRules.StartResearch(c, content, _betterSaws));
        Assert.Null(city.PreparedResearch);
    }

    /// <summary>Demolition and an unconfirmed or stale pair cancellation preserve the paid projects.</summary>
    [Fact]
    public void Cancel_DependentPairRequiresMatchingConfirmationAndRefundsEachSeparately()
    {
        GameContent content = WithPreparation(data => ContentFixture.Research(data, "carpentry").Cost!["gold"] = 51);
        CityState city = SchoolTown();
        RulesAssert.Ok(CityRules.StartResearch(city, content, _carpentry));
        RulesAssert.Ok(CityRules.StartResearch(city, content, _betterSaws));
        Simulator.Advance(city, content, 5);

        RulesAssert.Rejected(MutationErrorCode.ResearchInProgress, city, c => CityRules.DemolishBuilding(c, content, 2, confirmLoss: true));
        RulesAssert.Rejected(MutationErrorCode.ResearchInProgress, city, c => CityRules.CancelResearch(c, content, _carpentry));
        RulesAssert.Rejected(MutationErrorCode.ResearchNotRunning, city,
            c => CityRules.CancelResearch(c, content, _carpentry, new ResearchId("tallying")));
        Assert.Equal(88, city.Purse);
        Assert.Equal(2, city.PreparedResearch?.Needs[_wood]);

        RulesAssert.Moved(CityRules.CancelResearch(city, content, _carpentry, _betterSaws), "", "gold=55");
        Assert.Equal(143, city.Purse);
        Assert.Null(city.ActiveResearch);
        Assert.Null(city.PreparedResearch);
        Assert.Equal(0, CityQueries.Total(city, content, _wood));
        RulesAssert.Rejected(MutationErrorCode.ResearchNotRunning, city, c => CityRules.CancelResearch(c, content, _carpentry, _betterSaws));
    }

    /// <summary>Cancelling only the prepared project leaves the active timer and staffing intact, and consumes delivered goods.</summary>
    [Fact]
    public void Cancel_PreparedProjectRefundsCoinsAndLeavesActiveWork()
    {
        GameContent content = WithPreparation();
        CityState city = SchoolTown();
        RulesAssert.Ok(CityRules.StartResearch(city, content, _carpentry));
        RulesAssert.Ok(CityRules.StartResearch(city, content, _betterSaws));
        Simulator.Advance(city, content, 5);

        RulesAssert.Moved(CityRules.CancelResearch(city, content, _betterSaws), "", "gold=30");
        Assert.Equal(119, city.Purse);
        Assert.Null(city.PreparedResearch);
        Assert.Equal(_carpentry, city.ActiveResearch?.Id);
        Assert.Equal(55, city.ActiveResearch?.EndsAt);
        Assert.Equal(0, CityQueries.Total(city, content, _wood));
    }

    /// <summary>An independent project takes the slot immediately in either order and waits if no scribes are assigned.</summary>
    [Theory]
    [InlineData("carpentry", "boots", "gold=25", 50)]
    [InlineData("boots", "carpentry", "gold=10", 20)]
    public void Cancel_IndependentProjectTakesSlotWithoutASecondPayment(string first, string next, string refund, long duration)
    {
        GameContent content = WithPreparation();
        CityState city = SchoolTown(workers: 0);
        ResearchId successor = new(next);
        RulesAssert.Ok(CityRules.StartResearch(city, content, new ResearchId(first)));
        RulesAssert.Ok(CityRules.StartResearch(city, content, successor));
        Simulator.Advance(city, content, 5);

        RulesAssert.Moved(CityRules.CancelResearch(city, content, new ResearchId(first)), "", refund);
        Assert.Null(city.PreparedResearch);
        Assert.Equal(successor, city.ActiveResearch?.Id);
        Assert.Equal(5, city.ActiveResearch?.StartedAt);
        Assert.Null(city.ActiveResearch?.EndsAt);
        RulesAssert.Ok(CityRules.AssignWorkers(city, content, 2, 2));
        Assert.Equal(5 + duration, city.ActiveResearch?.EndsAt);
        Assert.Equal(successor, Assert.Single(Simulator.Advance(city, content, duration).CompletedResearch));
    }

    /// <summary>Both projects finish offline at the same times as settlement split at their deliveries and handoff.</summary>
    [Fact]
    public void Advance_LongOfflineSettlementMatchesEventBoundarySplits()
    {
        GameContent content = WithPreparation();
        CityState whole = SchoolTown(secondDeliveryAt: 55);
        CityState split = SchoolTown(secondDeliveryAt: 55);
        foreach (CityState city in new[] { whole, split })
        {
            RulesAssert.Ok(CityRules.StartResearch(city, content, _carpentry));
            RulesAssert.Ok(CityRules.StartResearch(city, content, _betterSaws));
        }

        const long offline = 48 * 60 * 60;
        SettlementReport offlineReport = Simulator.Advance(whole, content, offline, absentFrom: 0);
        long delivered = Simulator.Advance(split, content, 5).Delivered[_wood];
        SettlementReport handoff = Simulator.Advance(split, content, 50);
        Assert.Equal(_carpentry, Assert.Single(handoff.CompletedResearch));
        Assert.Empty(Simulator.Advance(split, content, 99).CompletedResearch);
        Assert.Equal(_betterSaws, Assert.Single(Simulator.Advance(split, content, 1).CompletedResearch));
        Simulator.Advance(split, content, offline - 155);

        Assert.Equal(delivered + handoff.Delivered[_wood], offlineReport.Delivered[_wood]);
        Assert.Equal(new[] { _betterSaws, _carpentry }, offlineReport.CompletedResearch);
        Assert.Equal(CityDump.Describe(split), CityDump.Describe(whole));
    }

    /// <summary>Provides six wood for both projects and an optional later delivery of two more wood.</summary>
    private static CityState SchoolTown(int workers = 2, long? secondDeliveryAt = null) => City(clock: 0, purse: 200,
        buildings: [Idle(1, "depot", 0, 0), Idle(2, "school", 1, 0, workers: workers), Idle(3, "hut", 2, 0)],
        trips: secondDeliveryAt is long arrival
            ? [Trip(1, 1, 2, "wood", 6, 0, 5), Trip(2, 1, 2, "wood", 2, 0, arrival)]
            : [Trip(1, 1, 2, "wood", 6, 0, 5)]);

    /// <summary>A staffed school and two funded projects that use the same material.</summary>
    private static GameContent WithPreparation(Action<GameContentData>? change = null) => ContentAssert.Valid(ContentFixture.ValidWith(data =>
    {
        Extend(data);
        data.Rules!.AllowPreparedResearch = true;
        data.Rules.CancelResearchRefundPermille = 500;
        data.Rules.ResearchBaselineWorkers = 1;
        ContentFixture.Level(data, "school", 1).MaxWorkers = 2;
        ContentFixture.Research(data, "carpentry").Cost!["wood"] = 3;
        ContentFixture.Research(data, "better_saws").Cost = new() { ["gold"] = 61, ["wood"] = 5 };
        change?.Invoke(data);
    }));
}
