using System.Net;
using CityBuilder.Infrastructure.Persistence;
using CityBuilder.Infrastructure.Persistence.Rows;
using CityBuilder.IntegrationTests.Contracts;
using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation;
using CityBuilder.Simulation.State;
using Microsoft.EntityFrameworkCore;
using static CityBuilder.IntegrationTests.Commands.DatabaseCommands;
using static CityBuilder.IntegrationTests.Commands.HandBuiltCities;
using static CityBuilder.IntegrationTests.Concurrency.SoundCity;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Commands;

/// <summary>
/// <c>POST /api/v1/commands/claim-goal-reward</c> (M1-04) over HTTP on PostgreSQL: the stored goal row, the purse, the one
/// <c>REWARD_GOAL</c> ledger row and the receipt; the replay; another player's goal; and the races (two claims, then 50 at once), each
/// ending with the ledger audit and the soundness check (<see cref="Concurrency.SoundCity"/>). The city stands on the Era I content with a house, so its
/// stored Chronicle is in chapter 1 with <c>c1_cottage</c> (50 coins) completed at clock 0 and not claimed.
/// </summary>
/// <param name="server">The run's PostgreSQL server; each test gets a fresh database on it.</param>
[Trait("Category", "Integration")]
public sealed class ClaimGoalRewardDatabaseTests(PostgresServer server) : PostgresTest(server)
{
    /// <summary>The endpoint under test.</summary>
    private const string _path = "/api/v1/commands/claim-goal-reward";

    /// <summary>The coins in the purse before a claim.</summary>
    private const long _purse = 90;

    /// <summary>
    /// A claim stores the goal's claim second in <c>city_goals</c>, the purse 50 coins up, one <c>REWARD_GOAL</c> row (+50, balance 140, the
    /// request id as reference) and the receipt; the audit is clean.
    /// </summary>
    [Fact]
    public async Task Post_CompletedGoal_StoresTheClaimTheRewardRowAndTheReceipt()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));
        Guid requestId = Guid.CreateVersion7();

        ApiResponse response = await ClaimAsync(player, requestId, "c1_cottage");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        CityGoalRow goal = await GoalAsync(city, "c1_cottage");
        Assert.Equal((0L, (long?)0), (goal.CompletedAt, goal.ClaimedAt));
        LedgerEntryRow reward = Assert.Single(await LedgerAsync(Database, city), row => row.Reason == "REWARD_GOAL");
        Assert.Equal(("coins", 50L, _purse + 50, "command", requestId.ToString()), (reward.ItemId, reward.Delta, reward.BalanceAfter, reward.RefType, reward.RefId));
        Assert.Equal(_purse + 50, (await LoadAsync(Factory, player)).State.Purse);
        Assert.Single(await ReceiptsAsync(Database, player));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>The Chronicle and the owned decorations come back from the database as they were saved (M1-04 tables).</summary>
    [Fact]
    public async Task Post_GoalWithDecoration_StoresTheDecorationRow()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));
        await using (CityBuilderDbContext db = Database.CreateContext())
        {
            // c1_first_coins (the well) as completed at 0: the test can't make 20 coins in a settle.
            db.CityGoals.Add(new CityGoalRow { CityId = city, GoalId = "c1_first_coins", CompletedAt = 0 });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        ApiResponse response = await ClaimAsync(player, Guid.CreateVersion7(), "c1_first_coins");

        Assert.Equal(HttpStatusCode.OK, response.Status);
        await using CityBuilderDbContext check = Database.CreateContext();
        CityDecorationRow well = await check.CityDecorations.SingleAsync(row => row.CityId == city, TestContext.Current.CancellationToken);
        Assert.Equal(("well", 1L), (well.DecorationId, well.Count));
        Assert.Equal([("well", 1L)], (await LoadAsync(Factory, player)).State.OwnedDecorations.Select(pair => (pair.Key.Value, pair.Value)));
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>The same request again answers the stored response and pays once: one <c>REWARD_GOAL</c> row, the purse up 50 once.</summary>
    [Fact]
    public async Task Post_SameRequestAgain_PaysOnce()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));
        Guid requestId = Guid.CreateVersion7();
        ApiResponse first = await ClaimAsync(player, requestId, "c1_cottage");

        ApiResponse retry = await ClaimAsync(player, requestId, "c1_cottage");

        Assert.Equal((HttpStatusCode.OK, first.Body), (retry.Status, retry.Body));
        Assert.Single(await LedgerAsync(Database, city), row => row.Reason == "REWARD_GOAL");
        Assert.Equal(_purse + 50, (await LoadAsync(Factory, player)).State.Purse);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// A player can't claim another player's goal: the token picks the city, so a player without a house who names <c>c1_cottage</c>, which
    /// the other player completed, is refused <c>GOAL_NOT_COMPLETED</c> in their own city, and the other city's goal stays unclaimed and its
    /// purse untouched.
    /// </summary>
    [Fact]
    public async Task Security_AnotherPlayersCompletedGoal_IsNotTheirsToClaim()
    {
        (Guid owner, Guid ownerCity) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));
        (Guid other, _) = await StoreCityAsync(Factory, "other", _purse);

        ApiResponse response = await ClaimAsync(other, Guid.CreateVersion7(), "c1_cottage");

        Assert.Equal(((HttpStatusCode)422, "GOAL_NOT_COMPLETED"), (response.Status, (string)response.Json()["code"]!));
        Assert.Null((await GoalAsync(ownerCity, "c1_cottage")).ClaimedAt);
        Assert.Equal(_purse, (await LoadAsync(Factory, owner)).State.Purse);
        Assert.DoesNotContain(await LedgerAsync(Database, ownerCity), row => row.Reason == "REWARD_GOAL");
    }

    /// <summary>
    /// Two claims of the goal at once under two request ids: the city's row lock puts them one after the other, so exactly one is paid and
    /// the other is <c>GOAL_ALREADY_CLAIMED</c>; one <c>REWARD_GOAL</c> row; the city is sound.
    /// </summary>
    [Fact]
    public async Task Security_TwoClaimsRacing_PayExactlyOne()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));

        ApiResponse[] responses = await Task.WhenAll(
            ClaimAsync(player, Guid.CreateVersion7(), "c1_cottage"), ClaimAsync(player, Guid.CreateVersion7(), "c1_cottage"));

        Assert.Equal(["GOAL_ALREADY_CLAIMED", "OK"], Outcomes(responses));
        Assert.Single(await LedgerAsync(Database, city), row => row.Reason == "REWARD_GOAL");
        Assert.Equal(_purse + 50, (await LoadAsync(Factory, player)).State.Purse);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>
    /// 50 claims of the goal at once, each with its own request id (the spec's acceptance): exactly one is paid; every other is
    /// <c>GOAL_ALREADY_CLAIMED</c>, or <c>CONCURRENCY_CONFLICT</c> where it gave up waiting for the lock (retryable; a retry is then refused
    /// as already claimed). One <c>REWARD_GOAL</c> row, the purse up 50 once, one receipt per answered claim, and the audit is clean.
    /// </summary>
    [Fact]
    public async Task Security_FiftyClaimsAtOnce_PayExactlyOne()
    {
        (Guid player, Guid city) = await StoreAuditedCityAsync(Factory, Database, _purse, House(1));

        ApiResponse[] responses = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => ClaimAsync(player, Guid.CreateVersion7(), "c1_cottage")));

        string[] outcomes = Outcomes(responses);
        Assert.Single(outcomes, outcome => outcome == "OK");
        Assert.All(outcomes.Where(outcome => outcome != "OK"), outcome => Assert.Contains(outcome, (string[])["GOAL_ALREADY_CLAIMED", "CONCURRENCY_CONFLICT"]));
        Assert.Single(await LedgerAsync(Database, city), row => row.Reason == "REWARD_GOAL");
        Assert.Equal(_purse + 50, (await LoadAsync(Factory, player)).State.Purse);
        await AssertSoundAsync(Factory, Database, player, city);
    }

    /// <summary>Claims a goal with the request id.</summary>
    /// <param name="player">The player.</param>
    /// <param name="requestId">The request id.</param>
    /// <param name="goalId">The goal id.</param>
    /// <returns>The answer.</returns>
    private Task<ApiResponse> ClaimAsync(Guid player, Guid requestId, string goalId) =>
        ApiClient.PostAsync(Factory, _path, player, $$"""{"requestId":"{{requestId}}","goalId":"{{goalId}}"}""");

    /// <summary>The stored <c>city_goals</c> row of the goal.</summary>
    /// <param name="city">The city.</param>
    /// <param name="goalId">The goal id.</param>
    /// <returns>The row.</returns>
    private async Task<CityGoalRow> GoalAsync(Guid city, string goalId)
    {
        await using CityBuilderDbContext db = Database.CreateContext();
        return await db.CityGoals.AsNoTracking().SingleAsync(row => row.CityId == city && row.GoalId == goalId, TestContext.Current.CancellationToken);
    }

    /// <summary>The answers as their codes in ordinal order, <c>OK</c> for a 200.</summary>
    /// <param name="responses">The answers.</param>
    /// <returns>The sorted outcomes.</returns>
    private static string[] Outcomes(ApiResponse[] responses) =>
        [.. responses.Select(response => response.Status == HttpStatusCode.OK ? "OK" : (string)response.Json()["code"]!).Order(StringComparer.Ordinal)];
}
