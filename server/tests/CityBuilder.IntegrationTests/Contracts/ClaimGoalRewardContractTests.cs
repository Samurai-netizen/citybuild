using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Cities;
using CityBuilder.Domain.Ledger;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>
/// <c>POST /api/v1/commands/claim-goal-reward</c> (M1-04) against the contract (<c>core-instructions/05-api-contract.md</c>) on the raw
/// JSON, over a small city in a <see cref="FakeCityStore"/> on the server's content (the Era I Chronicle): the real endpoint, pipeline,
/// engine and serializer, no database. The city has a house standing and its Chronicle in chapter 1 with <c>c1_cottage</c> (50 coins) and
/// <c>c1_first_coins</c> (the well) completed at clock 0; the snapshot's <c>chronicle</c> and <c>decorations</c> blocks and
/// <c>settlement.completedGoals</c> are checked here too. The stored rows, the race and the 50 concurrent claims are
/// <c>ClaimGoalRewardDatabaseTests</c>'. In memory, no Docker.
/// </summary>
/// <param name="factory">The in-memory server; each test derives a copy with its city and clock.</param>
public sealed class ClaimGoalRewardContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The endpoint under test.</summary>
    private const string _path = "/api/v1/commands/claim-goal-reward";

    /// <summary>The request id the tests send.</summary>
    private const string _requestId = "0199a1b2-c3d4-7e5f-8a9b-00000000004a";

    /// <summary>A valid body: the completed <c>c1_cottage</c>.</summary>
    private const string _claimCottage = $$"""{"requestId":"{{_requestId}}","goalId":"c1_cottage"}""";

    /// <summary>The coins in the purse before a claim.</summary>
    private const long _purse = 280;

    /// <summary>The server second the city was last settled at.</summary>
    private static readonly DateTimeOffset _settledAt = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The player of the city.</summary>
    private static readonly Guid _playerId = Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4b40");

    /// <summary>
    /// Claiming answers 200 with the snapshot of the city as it is saved: the purse 50 coins up, the goal claimed at the clock in the
    /// <c>chronicle</c> block (chapter 1 open, its eight goals listed), and the one <c>REWARD_GOAL</c> ledger row (+50, the request id as
    /// reference). It is the same snapshot <c>GET /city</c> shows.
    /// </summary>
    [Fact]
    public async Task Post_CompletedGoal_PaysTheCoinsAndShowsItClaimed()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, _claimCottage);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        JsonNode snapshot = response.Json();
        Assert.Equal(_purse + 50, (long)snapshot["city"]!["purse"]!);
        JsonNode chronicle = snapshot["city"]!["chronicle"]!;
        JsonShape.AssertObject(chronicle, "openChapter:int goals:array", "$.city.chronicle");
        Assert.Equal(1, (long)chronicle["openChapter"]!);
        Assert.Equal(8, chronicle["goals"]!.AsArray().Count);
        Assert.Equal(
            """{"id":"c1_cottage","chapter":1,"current":1,"target":1,"completedAt":0,"claimedAt":0}""",
            Goal(chronicle, "c1_cottage").ToJsonString());

        Assert.Equal(1, store.SaveCount);
        LedgerEntry reward = Assert.Single(store.Ledger);
        Assert.Equal((LedgerReason.RewardGoal, "coins", 50L, _purse + 50, _requestId), (reward.Reason, reward.Item.Value, reward.Delta, reward.BalanceAfter, reward.RefId));

        JsonNode city = (await ApiClient.GetAsync(server, "/api/v1/city", _playerId)).Json();
        Assert.Equal(city["city"]!.ToJsonString(), snapshot["city"]!.ToJsonString());
    }

    /// <summary>
    /// A goal with a decoration and no coins gives it: <c>decorations</c> shows the well once, the purse is unchanged, and no ledger row
    /// is written (a decoration is no item).
    /// </summary>
    [Fact]
    public async Task Post_GoalWithDecoration_ShowsTheDecorationOwned()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, "c1_first_coins"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        JsonNode snapshot = response.Json();
        Assert.Equal("""{"well":1}""", snapshot["city"]!["decorations"]!.ToJsonString());
        Assert.Equal(_purse, (long)snapshot["city"]!["purse"]!);
        Assert.Empty(store.Ledger);
    }

    /// <summary>
    /// A goal of the open chapter in progress shows its progress: <c>c1_logs</c> wants 10 logs and none were made, so 0 of 10 and no times.
    /// </summary>
    [Fact]
    public async Task Get_OpenGoal_ShowsItsProgress()
    {
        WebApplicationFactory<Program> server = Serve(_settledAt).Server;
        await using WebApplicationFactory<Program> _ = server;

        JsonNode city = (await ApiClient.GetAsync(server, "/api/v1/city", _playerId)).Json();

        Assert.Equal(
            """{"id":"c1_logs","chapter":1,"current":0,"target":10,"completedAt":null,"claimedAt":null}""",
            Goal(city["city"]!["chronicle"]!, "c1_logs").ToJsonString());
        Assert.Equal("{}", city["city"]!["decorations"]!.ToJsonString());
    }

    /// <summary>
    /// A city whose Chronicle has not opened yet (stored before M1-04) opens chapter 1 at its next settle, completes <c>c1_cottage</c> for its
    /// standing house, and <c>settlement.completedGoals</c> names it: the welcome-back line.
    /// </summary>
    [Fact]
    public async Task Get_CityBeforeTheChronicle_OpensChapterOneAndNamesTheCompletedGoal()
    {
        WebApplicationFactory<Program> server = Serve(_settledAt, chronicle: false).Server;
        await using WebApplicationFactory<Program> _ = server;

        JsonNode city = (await ApiClient.GetAsync(server, "/api/v1/city", _playerId)).Json();

        Assert.Equal("""["c1_cottage"]""", city["settlement"]!["completedGoals"]!.ToJsonString());
        Assert.Equal(1, (long)city["city"]!["chronicle"]!["openChapter"]!);
    }

    /// <summary>
    /// A retry with the same request id and body, a minute later, answers with the stored response byte for byte and runs nothing: the
    /// coins are paid once.
    /// </summary>
    [Fact]
    public async Task Post_SameRequestAgain_ReturnsTheSameBytesAndPaysOnce()
    {
        FakeTimeProvider clock = new(_settledAt);
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(clock);
        await using WebApplicationFactory<Program> _ = server;
        ApiResponse first = await ApiClient.PostAsync(server, _path, _playerId, _claimCottage);
        clock.Advance(TimeSpan.FromMinutes(1));

        ApiResponse retry = await ApiClient.PostAsync(server, _path, _playerId, _claimCottage);

        Assert.Equal((HttpStatusCode.OK, first.Body), (retry.Status, retry.Body));
        Assert.Equal(1, store.SaveCount);
        Assert.Single(store.Ledger);
        Assert.Equal(_purse + 50, store.Stored(_playerId).State.Purse);
    }

    /// <summary>A second claim of the goal under a new request id is <c>GOAL_ALREADY_CLAIMED</c> (409) with that id; only the first was paid.</summary>
    [Fact]
    public async Task Post_ClaimedGoalAgain_Is409AlreadyClaimed()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;
        await ApiClient.PostAsync(server, _path, _playerId, _claimCottage);
        const string secondId = "0199a1b2-c3d4-7e5f-8a9b-00000000004b";

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(secondId, "c1_cottage"));

        AssertProblem(response, HttpStatusCode.Conflict, "GOAL_ALREADY_CLAIMED", secondId);
        Assert.Equal(1, store.SaveCount);
        Assert.Single(store.Ledger);
    }

    /// <summary>The same request id for another goal is <c>IDEMPOTENCY_CONFLICT</c> (409): the goal id is the payload. Nothing more runs.</summary>
    [Fact]
    public async Task Post_SameRequestIdWithAnotherGoal_Is409IdempotencyConflict()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;
        await ApiClient.PostAsync(server, _path, _playerId, _claimCottage);

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, "c1_first_coins"));

        AssertProblem(response, HttpStatusCode.Conflict, "IDEMPOTENCY_CONFLICT", _requestId);
        Assert.Equal(1, store.SaveCount);
    }

    /// <summary>
    /// A rule's refusal is Problem Details with the rule's code and status and the request id, and nothing is saved: an id of the right form
    /// the Chronicle doesn't have is <c>UNKNOWN_GOAL</c> (422); <c>c1_logs</c> (open) and <c>c2_route</c> (chapter 2, not opened) are
    /// <c>GOAL_NOT_COMPLETED</c> (422).
    /// </summary>
    /// <param name="goalId">The goal id sent.</param>
    /// <param name="code">The expected code.</param>
    [Theory]
    [InlineData("no_such_goal", "UNKNOWN_GOAL")]
    [InlineData("c1_logs", "GOAL_NOT_COMPLETED")]
    [InlineData("c2_route", "GOAL_NOT_COMPLETED")]
    public async Task Post_RuleRefuses_IsProblemWithTheRulesCode(string goalId, string code)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, goalId));

        AssertProblem(response, (HttpStatusCode)422, code, _requestId);
        AssertNothingRan(store);
    }

    /// <summary>
    /// A goal id that can't be a content id (blank, a number, other characters, too long) is <c>INVALID_ARGUMENT</c> (400) with the request
    /// id before the city is locked (OD-13, the spec's "goal id below 1"; M1-04 decision 1): the store was never asked for the city.
    /// </summary>
    /// <param name="goalId">The goal id sent, as a JSON string's content.</param>
    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("C1_cottage")]
    [InlineData("c1-cottage")]
    [InlineData("c1_cottage; DROP TABLE cities")]
    [InlineData("../c1_cottage")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public async Task Security_GoalIdThatCantBeAContentId_Is400BeforeTheCityIsLocked(string goalId)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, Body(_requestId, goalId));

        AssertProblem(response, HttpStatusCode.BadRequest, "INVALID_ARGUMENT", _requestId);
        Assert.Equal(0, store.LockCount);
        AssertNothingRan(store);
    }

    /// <summary>
    /// A body with a property the contract doesn't have is refused (400) before anything runs: the server never takes the reward, a
    /// decoration, a completion or claim time, a chapter or a player from the client.
    /// </summary>
    /// <param name="extra">The extra property and its value, as JSON.</param>
    [Theory]
    [InlineData("\"coins\":5000")]
    [InlineData("\"decoration\":\"duke_statue\"")]
    [InlineData("\"completedAt\":0")]
    [InlineData("\"claimedAt\":0")]
    [InlineData("\"chapter\":5")]
    [InlineData("\"playerId\":\"0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a6c\"")]
    [InlineData("\"goalIds\":[\"c1_logs\"]")]
    public async Task Security_PostWithAFieldTheContractDoesNotHave_Is400AndRunsNothing(string extra)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, _claimCottage.Replace("}", "," + extra + "}", StringComparison.Ordinal));

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        AssertNothingRan(store);
    }

    /// <summary>A body that isn't the contract's shape is refused (400) before anything runs: a missing field, a wrong type, broken JSON.</summary>
    /// <param name="body">The body.</param>
    [Theory]
    [InlineData("""{"goalId":"c1_cottage"}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}"}""")]
    [InlineData("""{"requestId":"not-a-uuid","goalId":"c1_cottage"}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","goalId":null}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","goalId":1}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","goalId":["c1_cottage"]}""")]
    [InlineData($$"""{"requestId":"{{_requestId}}","goalId":"c1_cottage" """)]
    public async Task Post_BodyOfTheWrongShape_Is400AndRunsNothing(string body)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        AssertNothingRan(store);
    }

    /// <summary>A body that binds but can't be a command is <c>INVALID_ARGUMENT</c> (400) before anything runs: no body, <c>null</c>, the zero request id.</summary>
    /// <param name="body">The body; <see langword="null"/> sends none.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("null")]
    [InlineData("""{"requestId":"00000000-0000-0000-0000-000000000000","goalId":"c1_cottage"}""")]
    public async Task Post_BodyThatIsNoCommand_Is400InvalidArgument(string? body)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve(_settledAt);
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, _path, _playerId, body);

        AssertProblem(response, HttpStatusCode.BadRequest, "INVALID_ARGUMENT", requestId: null);
        AssertNothingRan(store);
    }

    /// <summary>The OpenAPI document describes the endpoint: the body is <c>ClaimGoalRewardRequest</c> and the 200 body the snapshot.</summary>
    [Fact]
    public async Task OpenApi_ClaimGoalReward_DescribesTheBodyAndTheSnapshot()
    {
        ApiResponse response = await ApiClient.GetAsync(factory, "/openapi/v1.json", playerId: null);

        JsonNode post = response.Json()["paths"]![_path]!["post"]!;
        Assert.Contains("\"#/components/schemas/ClaimGoalRewardRequest\"", post["requestBody"]!["content"]!["application/json"]!["schema"]!.ToJsonString(), StringComparison.Ordinal);
        Assert.EndsWith("/CitySnapshot", (string)post["responses"]!["200"]!["content"]!["application/json"]!["schema"]!["$ref"]!, StringComparison.Ordinal);
    }

    /// <summary>The goal of the snapshot's <c>chronicle</c> block with the id.</summary>
    /// <param name="chronicle">The <c>chronicle</c> block.</param>
    /// <param name="id">The goal id.</param>
    /// <returns>The goal's object.</returns>
    private static JsonNode Goal(JsonNode chronicle, string id) =>
        chronicle["goals"]!.AsArray().Single(goal => (string)goal!["id"]! == id)!;

    /// <summary>A body with a request id and a goal id.</summary>
    /// <param name="requestId">The request id.</param>
    /// <param name="goalId">The goal id, as a JSON string's content.</param>
    /// <returns>The JSON body.</returns>
    private static string Body(string requestId, string goalId) => $$"""{"requestId":"{{requestId}}","goalId":"{{goalId}}"}""";

    /// <summary>A server copy with a store holding <see cref="City"/> and a fixed clock.</summary>
    /// <param name="now">The server time.</param>
    /// <param name="chronicle">Whether the city's Chronicle is open with its two completed goals; false for a city stored before M1-04.</param>
    /// <returns>The store and the server; the caller disposes the server.</returns>
    private (FakeCityStore Store, WebApplicationFactory<Program> Server) Serve(DateTimeOffset now, bool chronicle = true) =>
        Serve(new FakeTimeProvider(now), chronicle);

    /// <summary>A server copy with a store holding <see cref="City"/> and the given clock.</summary>
    /// <param name="clock">The server clock.</param>
    /// <param name="chronicle">Whether the city's Chronicle is open with its two completed goals.</param>
    /// <returns>The store and the server; the caller disposes the server.</returns>
    private (FakeCityStore Store, WebApplicationFactory<Program> Server) Serve(FakeTimeProvider clock, bool chronicle = true)
    {
        var store = new FakeCityStore();
        store.Add(City(ContentOf(factory), chronicle));
        return (store, store.Serve(factory, clock));
    }

    /// <summary>
    /// The city of the tests at clock 0: <see cref="_purse"/> coins and a house at (0,0), standing; with <paramref name="chronicle"/> its
    /// Chronicle in chapter 1 with <c>c1_cottage</c> and <c>c1_first_coins</c> completed at 0, none claimed, else no Chronicle yet.
    /// </summary>
    /// <param name="content">The server's content.</param>
    /// <param name="chronicle">Whether the Chronicle is open.</param>
    /// <returns>The city at state version 0.</returns>
    private static CityAggregate City(GameContent content, bool chronicle)
    {
        ChronicleState? state = chronicle
            ? new ChronicleState(1, [new GoalRecord(new GoalId("c1_cottage"), 0), new GoalRecord(new GoalId("c1_first_coins"), 0)], null, null, 0, 0, false)
            : null;
        var city = new CityState(
            0,
            era: 1,
            nextBuildingId: 2,
            purse: _purse,
            [new Building(1, new BuildingTypeId("house"), 0, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0)],
            [],
            activeResearch: null,
            chronicle: state);
        return new CityAggregate(Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4c4a"), _playerId, city, [], _settledAt.ToUnixTimeSeconds(), 0, content.ContentVersion);
    }

    /// <summary>Asserts that the store saved nothing: the city is the stored one at version 0, the purse untouched, no goal claimed.</summary>
    /// <param name="store">The store.</param>
    private static void AssertNothingRan(FakeCityStore store)
    {
        Assert.Equal(0, store.SaveCount);
        Assert.Empty(store.Ledger);
        CityAggregate city = store.Stored(_playerId);
        Assert.Equal((0L, _purse), (city.StateVersion, city.State.Purse));
        Assert.All(city.State.Chronicle.Goals, goal => Assert.Null(goal.ClaimedAt));
    }
}
