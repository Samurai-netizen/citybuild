using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using static CityBuilder.BalanceSim.ResearchTiming.Phase;

namespace CityBuilder.BalanceSim.Tests;

/// <summary>Research time is exclusive and uses engine event seconds rather than the run's step boundaries.</summary>
public sealed class ResearchTimingTests
{
    /// <summary>Goods and workers are both missing until the delivery, after which only staffing matters.</summary>
    [Fact]
    public void Advance_DeliveryTakesPriority_ThenWorkFollowsStaffing()
    {
        var (city, charter) = TownWithDelivery(workers: 0);
        var recorder = new RunRecorder(TestContent.Era1);
        var actions = new CityActions(city, TestContent.Era1, recorder);

        recorder.Advance(city, 10);
        Assert.True(actions.AssignWorkers(2, 2));
        recorder.Advance(city, 5);
        Assert.True(actions.AssignWorkers(2, 0));
        recorder.Advance(city, 4);

        Assert.Equal([
            new ResearchTiming.Interval(0, 7, WaitingForDelivery, charter.Id, 0),
            new ResearchTiming.Interval(7, 10, WaitingForScribes, charter.Id, 0),
            new ResearchTiming.Interval(10, 15, Working, charter.Id, 2),
            new ResearchTiming.Interval(15, 19, WaitingForScribes, charter.Id, 0),
        ], recorder.ResearchTime.Intervals);
    }

    /// <summary>A delivery and Charter completion inside one advance retain both exact seconds, regardless of slicing.</summary>
    [Fact]
    public void Advance_DeliveryAndCharterInOneWindow_MatchSplitAdvances()
    {
        var (city, charter) = TownWithDelivery(workers: 3);
        var (splitCity, _) = TownWithDelivery(workers: 3);
        var recorder = new RunRecorder(TestContent.Era1);
        var split = new RunRecorder(TestContent.Era1);
        long finished = 7 + charter.DurationSeconds;

        recorder.Advance(city, finished + 12);
        split.Advance(splitCity, 4);
        split.Advance(splitCity, 5);
        split.Advance(splitCity, finished - 9);
        split.Advance(splitCity, 12);

        Assert.Equal(finished, recorder.CharterAt);
        Assert.Equal(finished, split.CharterAt);
        Assert.Equal([
            new ResearchTiming.Interval(0, 7, WaitingForDelivery, charter.Id, 0),
            new ResearchTiming.Interval(7, finished, Working, charter.Id, 3),
        ], recorder.ResearchTime.Intervals);
        Assert.Equal(recorder.ResearchTime.Intervals.ToArray(), split.ResearchTime.Intervals.ToArray());
    }

    /// <summary>The empty slot before the first order is distinct from the gap after a fixed timer ends.</summary>
    [Fact]
    public void Advance_FirstOrderAndFixedTimer_LeaveSeparateGaps()
    {
        GameContent content = TestContent.Mvp;
        ResearchId node = content.Research[0].Id;
        var recorder = new RunRecorder(content);
        var empty = new CityState(0, 1, 1, 0, [], [], null);
        recorder.Advance(empty, 5);

        var ordered = new CityState(5, 1, 1, 0, [], [], new ActiveResearch(node, 5, 9));
        recorder.ResearchStarted(node, 5);
        recorder.Advance(ordered, 7);

        Assert.Equal([
            new ResearchTiming.Interval(0, 5, BeforeFirstOrder, null, 0),
            new ResearchTiming.Interval(5, 9, Working, node, 0),
            new ResearchTiming.Interval(9, 12, BetweenOrders, null, 0),
        ], recorder.ResearchTime.Intervals);
    }

    /// <summary>A restored fixed timer gives way to a staffing pause at the legacy cutoff inside the advance.</summary>
    [Fact]
    public void Advance_LegacyCutoff_SeparatesFixedTimeAndStaffingWait()
    {
        GameContent content = TestContent.Era1;
        ResearchId node = content.Research[0].Id;
        var research = new ActiveResearch(node, 0, 20, null, legacyUntil: 5);
        var city = new CityState(0, 1, 1, 0, [], [], research);
        var recorder = new RunRecorder(content);

        recorder.Advance(city, 10);

        Assert.Equal([
            new ResearchTiming.Interval(0, 5, Working, node, 0),
            new ResearchTiming.Interval(5, 10, WaitingForScribes, node, 0),
        ], recorder.ResearchTime.Intervals);
    }

    /// <summary>Creates a restored town whose one missing good for the Charter arrives at second seven.</summary>
    /// <param name="workers">The initial Scriptorium staffing.</param>
    private static (CityState City, ResearchDefinition Charter) TownWithDelivery(int workers)
    {
        ResearchDefinition charter = TestContent.Era1.Research.Single(node => node.Effects.OfType<GrantCharterEffect>().Any());
        var good = new ItemId("planks");
        var house = new Building(1, new BuildingTypeId("house"), 6, 6, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var science = new Building(2, new BuildingTypeId("scriptorium"), 4, 5, 1, workers, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var active = new ActiveResearch(charter.Id, null, null, [KeyValuePair.Create(good, 1L)]);
        var trip = new Trip(1, 1, 2, good, 1, 0, 7);
        return (new CityState(0, 1, 3, 0, [house, science], [], active, trips: [trip], nextTripId: 2), charter);
    }
}
