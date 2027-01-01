using CityBuilder.BalanceSim.Strategies;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;

namespace CityBuilder.BalanceSim.Tests;

/// <summary>Checks the opt-in staffing control against the existing worker pool and hand-delivery reserve.</summary>
public sealed class WorkforceTests
{
    /// <summary>Only the control keeps a scribe when the research still lacks materials.</summary>
    /// <param name="control">Whether the turn reserves a waiting scribe.</param>
    /// <param name="expected">The expected number of assigned scribes.</param>
    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public void Assign_WaitingResearch_ReservesOneScribeOnlyInControl(bool control, int expected)
    {
        Turn turn = ResearchTurn(hasHouse: true, workers: 2) with { ReserveWaitingScribe = control };

        Workforce.Assign(turn);

        Assert.Equal(expected, turn.City.Buildings[1].AssignedWorkers);
        Assert.True(turn.City.ActiveResearch!.IsWaiting);
        Assert.True(CityQueries.FreeWorkers(turn.City, turn.Content) >= Workforce.HandDeliveryReserve);
    }

    /// <summary>The control leaves the slot empty when there is no resident to spare.</summary>
    [Fact]
    public void Assign_WaitingResearchWithoutResidents_DoesNotSpendTheReserve()
    {
        Turn turn = ResearchTurn(hasHouse: false, workers: 0) with { ReserveWaitingScribe = true };

        Workforce.Assign(turn);

        Assert.Equal(0, Assert.Single(turn.City.Buildings).AssignedWorkers);
    }

    /// <summary>A supplied research can use the regular workforce pool even when the control is enabled.</summary>
    [Fact]
    public void Assign_SuppliedResearch_UsesOrdinaryCapacity()
    {
        Turn turn = ResearchTurn(hasHouse: true, workers: 0, hasGoods: true) with { ReserveWaitingScribe = true };

        Workforce.Assign(turn);

        Assert.Equal(3, turn.City.Buildings[1].AssignedWorkers);
    }

    /// <summary>Creates a town with an active research order.</summary>
    /// <param name="hasHouse">Whether the town has residents.</param>
    /// <param name="workers">The Scriptorium's initial staff.</param>
    /// <param name="hasGoods">Whether the order has received all materials.</param>
    private static Turn ResearchTurn(bool hasHouse, int workers, bool hasGoods = false)
    {
        GameContent content = TestContent.Era1;
        var house = new Building(1, new BuildingTypeId("house"), 6, 6, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        var science = new Building(2, new BuildingTypeId("scriptorium"), 4, 5, 1, workers, BuildingPhase.Idle, 0, null, 0, 0, 0, 0);
        ResearchId node = content.Research[0].Id;
        var research = hasGoods
            ? new ActiveResearch(node, 0, null, null, new ResearchWork(0, 30, 30, 0))
            : new ActiveResearch(node, null, null, [KeyValuePair.Create(new ItemId("planks"), 1L)]);
        var city = new CityState(0, 1, 3, 0, hasHouse ? [house, science] : [science], [], research);
        var recorder = new RunRecorder(content);
        return new Turn(city, content, ContentChain.Of(content), new CityActions(city, content, recorder), false);
    }
}
