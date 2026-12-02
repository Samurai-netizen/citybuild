using CityBuilder.Application.Commands;
using CityBuilder.Application.Commands.ClaimGoalReward;
using CityBuilder.Application.Tests.Cities;
using CityBuilder.Domain.Commands;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using static CityBuilder.Application.Tests.Cities.SettleFixture;

namespace CityBuilder.Application.Tests.Commands;

/// <summary>
/// <see cref="ClaimGoalRewardCommand"/> (M1-04): its shape check, its pinned canonical payload, its ledger reasons, that it applies the
/// engine's rule (<see cref="GoalRules.ClaimGoalReward"/>) and nothing else, and one run through <see cref="CommandPipeline"/> over the
/// in-memory fakes. The city of <see cref="SettleFixture.Repository"/> has completed <c>g_cottage</c> (<see cref="SettleFixture.GoalCoins"/>
/// coins and the lamp) and not claimed it. The rule's checks are the engine's tests; the endpoint and PostgreSQL are the integration tests'.
/// </summary>
public sealed class ClaimGoalRewardCommandTests
{
    /// <summary>The request id of the tests.</summary>
    private static readonly Guid _requestId = new("0199a1b2-c3d4-7e5f-8a9b-00000000000a");

    /// <summary>
    /// A goal id that can't be a content id is a wrong shape (blank, a number, a character the id format doesn't have, too long), so it never
    /// locks the city (OD-13, the spec's "goal id below 1"; M1-04 decision 1); an id of the right form is left to the content, even one the
    /// content doesn't have.
    /// </summary>
    /// <param name="goalId">The goal id.</param>
    /// <param name="valid">Whether the shape is fine.</param>
    [Theory]
    [InlineData("", false)]
    [InlineData(" ", false)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("c1-name", false)]
    [InlineData("C1_name", false)]
    [InlineData("c1_name_town", true)]
    [InlineData("no_such_goal", true)]
    public void ValidateShape_GoalId_RefusesWhatCantBeAContentId(string goalId, bool valid)
    {
        string? error = new ClaimGoalRewardCommand(_requestId, goalId).ValidateShape();

        Assert.Equal(valid, error is null);
    }

    /// <summary>An id of 65 characters is past the id format's 64 and refused before the lock; the message names the field.</summary>
    [Fact]
    public void ValidateShape_TooLongGoalId_NamesTheField()
    {
        Assert.Null(new ClaimGoalRewardCommand(_requestId, new string('a', 64)).ValidateShape());
        Assert.StartsWith("goalId ", new ClaimGoalRewardCommand(_requestId, new string('a', 65)).ValidateShape(), StringComparison.Ordinal);
    }

    /// <summary>
    /// The canonical payload is <c>claim-goal-reward</c> and the data in ordinal name order, and its hash is pinned (computed outside the
    /// code: <c>printf 'claim-goal-reward\n{…}' | shasum -a 256</c>), so a renamed property or command type fails here.
    /// </summary>
    [Fact]
    public void Payload_IsTheCommandTypeAndTheDataWithAPinnedHash()
    {
        var command = new ClaimGoalRewardCommand(_requestId, "c1_name_town");

        Assert.Equal(
            "claim-goal-reward\n{\"GoalId\":\"c1_name_town\",\"RequestId\":\"0199a1b2-c3d4-7e5f-8a9b-00000000000a\"}",
            CommandPayload.Canonical(command));
        Assert.Equal("9a611819d35a7d3f31a03435c7e26a4f4487d013e7c1a46bdf39b791592d1927", Convert.ToHexStringLower(CommandPayload.Hash(command)));
    }

    /// <summary>A claim pays nothing and gains the reward's coins under <c>REWARD_GOAL</c>.</summary>
    [Fact]
    public void LedgerReasons_AreNoCostAndRewardGoal()
    {
        var command = new ClaimGoalRewardCommand(_requestId, "g_cottage");

        Assert.Equal(((LedgerReason?)null, (LedgerReason?)LedgerReason.RewardGoal), (command.CostReason, command.RefundReason));
    }

    /// <summary>The event detail is the goal id when the content has the goal, else none (CR-0009).</summary>
    [Fact]
    public void EventDetail_IsTheGoalWhenTheContentHasIt()
    {
        CityState city = SettleFixture.Repository().Stored(PlayerId).State;

        Assert.Equal("g_cottage", new ClaimGoalRewardCommand(_requestId, "g_cottage").EventDetail(city, SettleFixture.Content));
        Assert.Null(new ClaimGoalRewardCommand(_requestId, "g_castle").EventDetail(city, SettleFixture.Content));
    }

    /// <summary>
    /// Apply does exactly what the engine's rule does on a copy of the same city: the completed <c>g_cottage</c>, the open
    /// <c>g_forestry</c> (refused as not completed) and a goal the content doesn't have (refused as unknown).
    /// </summary>
    /// <param name="goalId">The goal to claim.</param>
    [Theory]
    [InlineData("g_cottage")]
    [InlineData("g_forestry")]
    [InlineData("g_castle")]
    public void Apply_DoesWhatTheEngineRuleDoes(string goalId)
    {
        CityState byCommand = SettleFixture.Repository().Stored(PlayerId).State;
        CityState byRule = SettleFixture.Repository().Stored(PlayerId).State;

        MutationResult commandResult = new ClaimGoalRewardCommand(_requestId, goalId).Apply(byCommand, SettleFixture.Content);
        MutationResult ruleResult = GoalRules.ClaimGoalReward(byRule, SettleFixture.Content, new GoalId(goalId));

        Assert.Equal(ruleResult.ToString(), commandResult.ToString());
        Assert.Equal((byRule.Purse, byRule.OwnedDecorations.Count), (byCommand.Purse, byCommand.OwnedDecorations.Count));
        Assert.Equal(Describe(byRule), Describe(byCommand));
    }

    /// <summary>
    /// Through the pipeline, the claim puts the goal's coins into the purse and the lamp into the owned decorations, marks the goal claimed at
    /// the settled clock, writes one ledger row (<c>REWARD_GOAL</c>, +<see cref="SettleFixture.GoalCoins"/> coins, the request id as reference)
    /// and stores a receipt of type <c>claim-goal-reward</c> with the response.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_ClaimCompletedGoal_SavesTheRewardTheLedgerRowAndTheReceipt()
    {
        InMemoryCityRepository repository = SettleFixture.Repository();
        long purseBefore = repository.Stored(PlayerId).State.Purse;

        CommandResult result = await PipelineFixture.Pipeline(repository, ClockAtLastSettled())
            .ExecuteAsync(PlayerId, new ClaimGoalRewardCommand(_requestId, "g_cottage"), PipelineFixture.Writer(repository), TestContext.Current.CancellationToken);

        Assert.Equal(CommandOutcome.Succeeded, result.Outcome);
        CityState stored = repository.Stored(PlayerId).State;
        Assert.True(stored.Chronicle.TryGetGoal(new GoalId("g_cottage"), out GoalRecord? record));
        Assert.Equal((purseBefore + GoalCoins, (long?)stored.Clock), (stored.Purse, record.ClaimedAt));
        Assert.Equal([("lamp", 1L)], stored.OwnedDecorations.Select(pair => (pair.Key.Value, pair.Value)));
        LedgerEntry reward = Assert.Single(repository.LastLedger!);
        Assert.Equal((LedgerReason.RewardGoal, _requestId.ToString(), "coins", GoalCoins), (reward.Reason, reward.RefId, reward.Item.Value, reward.Delta));
        CommandReceipt receipt = repository.StoredReceipt(PlayerId, _requestId)!;
        Assert.Equal((ClaimGoalRewardCommand.Type, result.ResponseJson), (receipt.CommandType, receipt.ResponseJson));
    }

    /// <summary>A claim of a goal not completed yet is refused with <c>GOAL_NOT_COMPLETED</c> and writes no ledger row.</summary>
    [Fact]
    public async Task ExecuteAsync_OpenGoal_IsRefusedWithNoLedgerRow()
    {
        InMemoryCityRepository repository = SettleFixture.Repository();

        CommandResult result = await PipelineFixture.Pipeline(repository, ClockAtLastSettled())
            .ExecuteAsync(PlayerId, new ClaimGoalRewardCommand(_requestId, "g_forestry"), PipelineFixture.Writer(repository), TestContext.Current.CancellationToken);

        Assert.Equal((CommandOutcome.Rejected, (MutationErrorCode?)MutationErrorCode.GoalNotCompleted), (result.Outcome, result.ErrorCode));
        Assert.True(repository.LastLedger is null || repository.LastLedger.Count == 0);
    }
}
