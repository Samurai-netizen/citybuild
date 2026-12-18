using CityBuilder.Application.Commands;
using CityBuilder.Application.Commands.TownManagement;
using CityBuilder.Application.Tests.Cities;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Rules;
using CityBuilder.Simulation.State;
using static CityBuilder.Application.Tests.Cities.SettleFixture;

namespace CityBuilder.Application.Tests.Commands;

/// <summary>
/// The town-management commands (M1-06): <see cref="RenameCityCommand"/>, <see cref="MoveBuildingCommand"/>,
/// <see cref="DemolishBuildingCommand"/>, <see cref="PlaceDecorationCommand"/>, <see cref="PutAwayDecorationCommand"/> and
/// <see cref="CancelResearchCommand"/>: their shape and content checks (before the lock, OD-13), their pinned canonical payloads, their ledger
/// reasons, and one run through <see cref="CommandPipeline"/> for each that writes. The rules' checks are the engine's tests; the endpoints and
/// PostgreSQL are the integration tests'.
/// </summary>
public sealed class TownManagementCommandTests
{
    /// <summary>The request id of the tests.</summary>
    private static readonly Guid _requestId = new("0199a1b2-c3d4-7e5f-8a9b-00000000000a");

    /// <summary>
    /// A town name that can never be valid is refused before the lock: longer than any content allows (40, the column) in the shape check;
    /// too short, too long, a bad character or a denied word for the server's content in the content check, with the rule in the message.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="shapeError">Whether the shape check refuses it.</param>
    /// <param name="contentError">The start of the content check's message, or null when it passes.</param>
    [Theory]
    [InlineData("Ashby", false, null)]
    [InlineData("Новый Брод", false, null)]
    [InlineData("Ab", false, "name is too short")]
    [InlineData("Abcdefghijklmnopqrstuvwxy", false, "name is too long")]
    [InlineData("Ash!by", false, "name may hold")]
    [InlineData(" Ashby", false, "name may hold")]
    [InlineData("Theadmins", false, "name holds a word")]
    [InlineData("Abcdefghijklmnopqrstuvwxyzabcdefghijklmno", true, null)]
    [InlineData("", false, "name is too short")]
    public void RenameCity_Validate_RefusesNamesThatCanNeverBeValid(string name, bool shapeError, string? contentError)
    {
        var command = new RenameCityCommand(_requestId, name);

        string? shape = command.ValidateShape();
        Assert.Equal(shapeError, shape is not null);
        if (!shapeError)
        {
            string? onContent = command.ValidateOnContent(SettleFixture.Content);
            Assert.Equal(contentError is null, onContent is null);
            if (contentError is not null)
            {
                Assert.StartsWith(contentError, onContent, StringComparison.Ordinal);
            }
        }
    }

    /// <summary>A missing name (a body the binding let through as null) is a shape error, not a crash.</summary>
    [Fact]
    public void RenameCity_NullName_IsAShapeError() => Assert.StartsWith("name ", new RenameCityCommand(_requestId, null!).ValidateShape(), StringComparison.Ordinal);

    /// <summary>An id below 1 or a negative tile is a shape error; a tile past the map a content error (OD-13).</summary>
    [Fact]
    public void TileAndIdCommands_ValidateShape_RefuseWhatNoCityHas()
    {
        Assert.NotNull(new MoveBuildingCommand(_requestId, 0, 1, 1).ValidateShape());
        Assert.NotNull(new MoveBuildingCommand(_requestId, 3, -1, 1).ValidateShape());
        Assert.NotNull(new MoveBuildingCommand(_requestId, 3, 4, 1).ValidateOnContent(SettleFixture.Content));
        Assert.Null(new MoveBuildingCommand(_requestId, 3, 3, 3).ValidateShape());
        Assert.Null(new MoveBuildingCommand(_requestId, 3, 3, 3).ValidateOnContent(SettleFixture.Content));
        Assert.NotNull(new DemolishBuildingCommand(_requestId, 0, false).ValidateShape());
        Assert.Null(new DemolishBuildingCommand(_requestId, 1, false).ValidateShape());
        Assert.NotNull(new PlaceDecorationCommand(_requestId, "Lamp!", 1, 1).ValidateShape());
        Assert.NotNull(new PlaceDecorationCommand(_requestId, "lamp", 1, -1).ValidateShape());
        Assert.NotNull(new PlaceDecorationCommand(_requestId, "lamp", 1, 4).ValidateOnContent(SettleFixture.Content));
        Assert.Null(new PlaceDecorationCommand(_requestId, "lamp", 1, 1).ValidateShape());
        Assert.NotNull(new PutAwayDecorationCommand(_requestId, -1, 0).ValidateShape());
        Assert.NotNull(new PutAwayDecorationCommand(_requestId, 0, 4).ValidateOnContent(SettleFixture.Content));
        Assert.NotNull(new CancelResearchCommand(_requestId, "Forestry").ValidateShape());
        Assert.Null(new CancelResearchCommand(_requestId, "forestry").ValidateShape());
    }

    /// <summary>
    /// The canonical payloads (command type, then the data in ordinal name order) and their hashes are pinned (computed outside the code:
    /// <c>printf '…' | shasum -a 256</c>), so a renamed property or command type fails here.
    /// </summary>
    [Fact]
    public void Payloads_AreTheCommandTypeAndTheDataWithPinnedHashes()
    {
        const string id = "\"RequestId\":\"0199a1b2-c3d4-7e5f-8a9b-00000000000a\"";
        (ICityCommand Command, string Canonical, string Hash)[] cases =
        [
            (new RenameCityCommand(_requestId, "Ashby"), "rename-city\n{\"Name\":\"Ashby\"," + id + "}",
                "047e96b5ac54ffe3842f2300197f11b81d73cd5ca5b353d70f3b60a274358bc7"),
            (new MoveBuildingCommand(_requestId, 3, 1, 2), "move-building\n{\"BuildingId\":3," + id + ",\"X\":1,\"Y\":2}",
                "cbd4b8a81921f8de620b2f6162304b602b2ea944f65d7f126fc829ecf40e5578"),
            (new DemolishBuildingCommand(_requestId, 3, true), "demolish-building\n{\"BuildingId\":3,\"ConfirmLoss\":true," + id + "}",
                "2007cd6305bafe72e40545bd5989dc58ec1a5b0d4be07a2f2ffdac371082f6e6"),
            (new PlaceDecorationCommand(_requestId, "lamp", 1, 2), "place-decoration\n{\"DecorationId\":\"lamp\"," + id + ",\"X\":1,\"Y\":2}",
                "5efc063c5c2c984effbc510ad827d7d64b551fd3410f573da9e4ec2d99f1006b"),
            (new PutAwayDecorationCommand(_requestId, 1, 2), "put-away-decoration\n{" + id + ",\"X\":1,\"Y\":2}",
                "9b479f1408b42de2e24abfe9b36ee5eea575b783d2c075d76966d7142f7ab65b"),
            (new CancelResearchCommand(_requestId, "forestry"), "cancel-research\n{" + id + ",\"ResearchId\":\"forestry\"}",
                "bd6b88732fc7bb1950b85d10613d8d5abed97b345bfc22c35ad76a5583658fa2"),
        ];

        Assert.All(cases, entry =>
        {
            Assert.Equal(entry.Canonical, CommandPayload.Canonical(entry.Command));
            Assert.Equal(entry.Hash, Convert.ToHexStringLower(CommandPayload.Hash(entry.Command)));
        });
    }

    /// <summary>
    /// Demolishing writes lost goods as <c>DEMOLISH_GOODS_LOST</c> and the refund as <c>REFUND_DEMOLISH</c>; a cancelled research's refund is
    /// <c>REFUND_RESEARCH</c>; renaming, moving and decorations pay and refund nothing.
    /// </summary>
    [Fact]
    public void LedgerReasons_AreTheTasksReasons()
    {
        Assert.Equal(
            ((LedgerReason?)LedgerReason.DemolishGoodsLost, (LedgerReason?)LedgerReason.RefundDemolish),
            (new DemolishBuildingCommand(_requestId, 3, true).CostReason, new DemolishBuildingCommand(_requestId, 3, true).RefundReason));
        Assert.Equal(
            ((LedgerReason?)null, (LedgerReason?)LedgerReason.RefundResearch),
            (new CancelResearchCommand(_requestId, "forestry").CostReason, new CancelResearchCommand(_requestId, "forestry").RefundReason));
        ICityCommand[] free =
        [
            new RenameCityCommand(_requestId, "Ashby"), new MoveBuildingCommand(_requestId, 3, 1, 2), new PlaceDecorationCommand(_requestId, "lamp", 1, 2),
            new PutAwayDecorationCommand(_requestId, 1, 2),
        ];
        Assert.All(free, command => Assert.Equal(((LedgerReason?)null, (LedgerReason?)null), (command.CostReason, command.RefundReason)));
    }

    /// <summary>Through the pipeline, renaming keeps the name in the city, marks it named, writes no ledger row and stores the receipt.</summary>
    [Fact]
    public async Task ExecuteAsync_RenameCity_SavesTheNameAndTheReceipt()
    {
        InMemoryCityRepository repository = SettleFixture.Repository();

        CommandResult result = await RunAsync(repository, new RenameCityCommand(_requestId, "Ashby"));

        Assert.Equal(CommandOutcome.Succeeded, result.Outcome);
        CityState stored = repository.Stored(PlayerId).State;
        Assert.Equal(("Ashby", true), (stored.TownName, stored.Chronicle.TownNamed));
        Assert.Empty(repository.LastLedger!);
        Assert.Equal(RenameCityCommand.Type, repository.StoredReceipt(PlayerId, _requestId)!.CommandType);
    }

    /// <summary>A name the content refuses never reaches the city: <c>INVALID_ARGUMENT</c> before the lock, nothing saved.</summary>
    [Fact]
    public async Task ExecuteAsync_RenameCityDeniedWord_IsInvalidArgumentAndSavesNothing()
    {
        InMemoryCityRepository repository = SettleFixture.Repository();

        CommandResult result = await RunAsync(repository, new RenameCityCommand(_requestId, "Admin Town"));

        Assert.Equal(CommandOutcome.InvalidArgument, result.Outcome);
        Assert.Null(repository.Stored(PlayerId).State.TownName);
        Assert.Null(repository.StoredReceipt(PlayerId, _requestId));
    }

    /// <summary>
    /// Through the pipeline, cancelling the running <c>forestry</c> empties the slot and pays half its 10 coins back under
    /// <c>REFUND_RESEARCH</c>, with the request id as reference.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_CancelResearch_RefundsHalfUnderRefundResearch()
    {
        InMemoryCityRepository repository = SettleFixture.Repository();
        long purseBefore = repository.Stored(PlayerId).State.Purse;

        CommandResult result = await RunAsync(repository, new CancelResearchCommand(_requestId, "forestry"));

        Assert.Equal(CommandOutcome.Succeeded, result.Outcome);
        CityState stored = repository.Stored(PlayerId).State;
        Assert.Null(stored.ActiveResearch);
        Assert.Equal(purseBefore + 5, stored.Purse);
        LedgerEntry refund = Assert.Single(repository.LastLedger!);
        Assert.Equal((LedgerReason.RefundResearch, _requestId.ToString(), "coins", 5L), (refund.Reason, refund.RefId, refund.Item.Value, refund.Delta));
    }

    /// <summary>
    /// Through the pipeline, demolishing the sawmill with goods inside is <c>GOODS_INSIDE</c> until confirmed; confirmed, the sawmill is gone,
    /// half its 10 coins come back under <c>REFUND_DEMOLISH</c>, and every log that leaves with it is a <c>DEMOLISH_GOODS_LOST</c> row, so the
    /// ledger shows each good that leaves.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_DemolishSawmill_RefundsCoinsAndLogsTheLostGoods()
    {
        InMemoryCityRepository repository = SawmillRepository();
        long logsBefore = Total(repository.Stored(PlayerId).State, new ItemId("logs"));

        CommandResult refused = await RunAsync(repository, new DemolishBuildingCommand(Guid.NewGuid(), 3, false));
        CommandResult result = await RunAsync(repository, new DemolishBuildingCommand(_requestId, 3, true));

        Assert.Equal((CommandOutcome.Rejected, MutationErrorCode.GoodsInside), (refused.Outcome, refused.ErrorCode));
        Assert.Equal(CommandOutcome.Succeeded, result.Outcome);
        CityState stored = repository.Stored(PlayerId).State;
        Assert.False(stored.TryGetBuilding(3, out _));
        IReadOnlyList<LedgerEntry> ledger = repository.LastLedger!;
        Assert.Contains(ledger, entry => entry is { Reason: LedgerReason.RefundDemolish, Delta: 5 } && entry.Item.Value == "coins");
        long logsLedger = ledger.Where(entry => entry.Item.Value == "logs").Sum(entry => entry.Delta);
        Assert.Equal(Total(stored, new ItemId("logs")) - logsBefore, logsLedger);
        Assert.Contains(ledger, entry => entry.Reason == LedgerReason.DemolishGoodsLost && entry.Item.Value == "logs" && entry.Delta < 0);
    }

    /// <summary>Through the pipeline, moving keeps the building and puts it on the new tile; nothing is paid.</summary>
    [Fact]
    public async Task ExecuteAsync_MoveBuilding_PutsItOnTheNewTile()
    {
        InMemoryCityRepository repository = SawmillRepository();

        CommandResult result = await RunAsync(repository, new MoveBuildingCommand(_requestId, 3, 2, 2));

        Assert.Equal(CommandOutcome.Succeeded, result.Outcome);
        Assert.True(repository.Stored(PlayerId).State.TryGetBuilding(3, out Building? moved));
        Assert.Equal((2, 2), (moved!.X, moved.Y));
        Assert.Empty(repository.LastLedger!);
    }

    /// <summary>
    /// Through the pipeline, the lamp the city owns is placed on a free tile (it leaves the owned ones), a second is <c>DECORATION_NOT_OWNED</c>,
    /// and putting it away gives it back.
    /// </summary>
    [Fact]
    public async Task ExecuteAsync_PlaceAndPutAwayDecoration_MovesTheLampBetweenOwnedAndPlaced()
    {
        CityState city = SawmillState();
        CityState owning = new(
            city.Clock, city.Era, city.NextBuildingId, city.Purse, city.Buildings, city.CompletedResearch, city.ActiveResearch,
            ownedDecorations: [KeyValuePair.Create(new DecorationId("lamp"), 1L)]);
        InMemoryCityRepository repository = RepositoryWith(owning);

        CommandResult placed = await RunAsync(repository, new PlaceDecorationCommand(Guid.NewGuid(), "lamp", 3, 3));
        CommandResult second = await RunAsync(repository, new PlaceDecorationCommand(Guid.NewGuid(), "lamp", 2, 3));
        PlacedDecoration standing = Assert.Single(repository.Stored(PlayerId).State.PlacedDecorations);
        CommandResult putAway = await RunAsync(repository, new PutAwayDecorationCommand(Guid.NewGuid(), 3, 3));

        Assert.Equal(CommandOutcome.Succeeded, placed.Outcome);
        Assert.Equal((CommandOutcome.Rejected, MutationErrorCode.DecorationNotOwned), (second.Outcome, second.ErrorCode));
        Assert.Equal(("lamp", 3, 3), (standing.Id.Value, standing.X, standing.Y));
        Assert.Equal(CommandOutcome.Succeeded, putAway.Outcome);
        CityState stored = repository.Stored(PlayerId).State;
        Assert.Empty(stored.PlacedDecorations);
        Assert.Equal(1L, stored.OwnedDecorations[new DecorationId("lamp")]);
    }

    /// <summary>Runs one command for the fixture's player over the in-memory fakes, the clock at the city's last settle.</summary>
    /// <param name="repository">The repository with the city.</param>
    /// <param name="command">The command.</param>
    /// <returns>The pipeline's result.</returns>
    private static Task<CommandResult> RunAsync(InMemoryCityRepository repository, ICityCommand command) =>
        PipelineFixture.Pipeline(repository, ClockAtLastSettled())
            .ExecuteAsync(PlayerId, command, PipelineFixture.Writer(repository), TestContext.Current.CancellationToken);
}
