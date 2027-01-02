using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.Display;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;
using CityBuilder.Simulation.Tests.Content;
using CityBuilder.Simulation.Tests.Rules;
using static CityBuilder.Simulation.Tests.State.CityFixture;

namespace CityBuilder.Simulation.Tests.EngineRules;

/// <summary>Verifies Era I research labor, staffing caps and completion times.</summary>
public sealed class ScriptoriumResearchTests
{
    /// <summary>The playable content, including both Scriptorium levels.</summary>
    private static readonly GameContent _content = ContentAssert.Valid(ContentFile.ReadServer("era1-content.json"));

    /// <summary>A coin-only research taking 900 seconds with three workers.</summary>
    private static readonly ResearchId _research = new("sharp_axes");

    /// <summary>The cap comes from the current level and the rate scales by headcount.</summary>
    [Theory]
    [InlineData(1, 3, 900)]
    [InlineData(1, 6, 450)]
    [InlineData(2, 6, 450)]
    [InlineData(2, 10, 270)]
    public void Start_WithAssignedWorkers_CompletesAtScaledSecond(int level, int workers, long duration)
    {
        CityState city = Town(level);
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city,
            current => CityRules.AssignWorkers(current, _content, 1, level == 1 ? 7 : 11));
        RulesAssert.Ok(CityRules.AssignWorkers(city, _content, 1, workers));
        RulesAssert.Ok(CityRules.StartResearch(city, _content, _research));

        Assert.Equal(city.Clock + duration, city.ActiveResearch!.EndsAt);
        Assert.Empty(Simulator.Advance(city, _content, duration - 1).CompletedResearch);
        Assert.Equal(_research, Assert.Single(Simulator.Advance(city, _content, 1).CompletedResearch));
    }

    /// <summary>Paused research keeps its exact work and can finish after an offline advance.</summary>
    [Fact]
    public void AssignmentChanges_KeepWorkAcrossPauseAndResume()
    {
        CityState city = Town(2);
        RulesAssert.Ok(CityRules.StartResearch(city, _content, _research));
        Assert.Null(city.ActiveResearch!.EndsAt);
        Simulator.Advance(city, _content, 500);
        RulesAssert.Ok(CityRules.AssignWorkers(city, _content, 1, 3));
        Simulator.Advance(city, _content, 600);
        RulesAssert.Ok(CityRules.AssignWorkers(city, _content, 1, 0));
        Assert.Null(city.ActiveResearch.EndsAt);
        Assert.Empty(Simulator.Advance(city, _content, 4000).CompletedResearch);
        Assert.Equal(666, ProgressDisplay.ResearchProgressPermille(city, city.Clock));

        RulesAssert.Ok(CityRules.AssignWorkers(city, _content, 1, 10));
        Assert.Equal(city.Clock + 90, city.ActiveResearch.EndsAt);
        Assert.Equal(666, ProgressDisplay.ResearchProgressPermille(city, city.Clock));
        Assert.Equal(_research, Assert.Single(Simulator.Advance(city, _content, 5000).CompletedResearch));
    }

    /// <summary>A partial second rounds the finish up and repeated settlements do not round away earned work.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FinishWithFractionalSecond_IsIndependentOfSettlementSplits(bool split)
    {
        CityState city = Town(2);
        RulesAssert.Ok(CityRules.AssignWorkers(city, _content, 1, 3));
        RulesAssert.Ok(CityRules.StartResearch(city, _content, _research));
        Simulator.Advance(city, _content, 1);
        RulesAssert.Ok(CityRules.AssignWorkers(city, _content, 1, 10));
        Assert.Equal(1271, city.ActiveResearch!.EndsAt);

        if (split)
        {
            for (int index = 0; index < 269; index++)
            {
                Assert.Empty(Simulator.Advance(city, _content, 1).CompletedResearch);
            }
        }
        else
        {
            Assert.Empty(Simulator.Advance(city, _content, 269).CompletedResearch);
        }

        Assert.Equal(_research, Assert.Single(Simulator.Advance(city, _content, 1).CompletedResearch));
    }

    /// <summary>Deliveries satisfy the upgrade first; research starts with its last good and keeps working during the upgrade.</summary>
    [Fact]
    public void UpgradeAndResearchDeliveries_KeepTheOldCapUntilUpgradeCompletes()
    {
        var stoneCutting = new ResearchId("stone_cutting");
        CityState city = City(clock: 1000, purse: 1000, completedResearch: ["trade_charter"],
            buildings: [Idle(1, "scriptorium", 12, 12), Idle(2, "house", 13, 12),
                Idle(3, "house", 14, 12), Idle(4, "house", 15, 12), Idle(5, "warehouse", 12, 13)],
            trips: [Trip(1, 5, 1, "logs", 30, 990, 1010), Trip(2, 5, 1, "planks", 40, 990, 1010),
                Trip(3, 5, 1, "stone", 30, 990, 1010), Trip(4, 5, 1, "cut_stone", 20, 990, 1010),
                Trip(5, 5, 1, "planks", 30, 990, 1020)]);
        RulesAssert.Moved(CityRules.UpgradeBuilding(city, _content, 1), "coins=500", "");
        Assert.Equal(4, city.Buildings[0].Needs.Count);
        RulesAssert.Ok(CityRules.AssignWorkers(city, _content, 1, 6));
        RulesAssert.Ok(CityRules.StartResearch(city, _content, stoneCutting));

        Simulator.Advance(city, _content, 19);
        Assert.True(city.ActiveResearch!.IsWaiting);
        Assert.Equal(BuildingPhase.Upgrading, city.Buildings[0].Phase);
        Simulator.Advance(city, _content, 1);
        Assert.Equal(1920, city.ActiveResearch.EndsAt);
        RulesAssert.Rejected(MutationErrorCode.WorkerLimit, city, current => CityRules.AssignWorkers(current, _content, 1, 7));

        Simulator.Advance(city, _content, 170);
        Assert.Equal(2, city.Buildings[0].Level);
        Assert.Equal(6, city.Buildings[0].AssignedWorkers);
        Assert.Equal(188, ProgressDisplay.ResearchProgressPermille(city, city.Clock));
        RulesAssert.Ok(CityRules.AssignWorkers(city, _content, 1, 10));
        Assert.Equal(1628, city.ActiveResearch.EndsAt);
    }

    /// <summary>Three cottages provide enough labor to isolate the Scriptorium's cap.</summary>
    private static CityState Town(int level) => City(clock: 1000, purse: 500,
        buildings: [Idle(1, "scriptorium", 12, 12, level), Idle(2, "house", 13, 12),
            Idle(3, "house", 14, 12), Idle(4, "house", 15, 12)]);
}
