using CityBuilder.IntegrationTests.Postgres;
using CityBuilder.Simulation.Settlement;
using CityBuilder.Simulation.State;

namespace CityBuilder.IntegrationTests.EndToEnd;

/// <summary>
/// The Era I charter player (<see cref="CharterPlayer"/>, M1-02; the Chronicle's chapters 1 to 5 since M1-06) on the engine alone, without a server or a database: on the server's Era I
/// content it reaches the last research, and its script replays to the same city, so a failure of <see cref="CharterHttpTests"/> points at
/// the server, not at the player.
/// </summary>
public sealed class CharterPlayerScriptTests
{
    /// <summary>
    /// The player completes the Town Charter, and with it every research of the era, within its limit of 14 days, on the map (M1-03): its
    /// Farm stands on the east bank, reached over the bridge it built.
    /// </summary>
    [Fact]
    public void Play_Era1Content_CompletesTheTownCharterAndTheWholeTree()
    {
        CityState end = CharterPlayer.End;

        Assert.True(end.CompletedResearch.Contains(CharterPlayer.Charter), EraOneLoop.Describe(end) + "\n" + string.Join("\n", CharterPlayer.Script.TakeLast(5)
            .Select(step => $"{step.Time}: {string.Join(", ", step.Acts.Select(act => act.ToString()))}")));
        Assert.Equal(CharterPlayer.Content.Research.Select(node => node.Id).Order(), end.CompletedResearch.Order());
        Assert.True(end.Clock <= CharterPlayer.LimitSeconds);
        Assert.True(end.TryGetRoad(20, 13, out RoadTile bridge) && bridge.IsBridge);
        Assert.Contains(end.Buildings, building => building.TypeId.Value == "farm" && building.X > 20 && building.IsBuilt && end.Survey.Contains(building.X, building.Y));
    }

    /// <summary>
    /// The M1-06 acceptance on the engine (moved from M1-04): the player finishes every goal of chapters 1 to 5 of the Chronicle, its town
    /// named, so the epilogue, chapter 6, is the open one.
    /// </summary>
    [Fact]
    public void Play_Era1Content_FinishesChaptersOneToFive()
    {
        ChronicleState chronicle = CharterPlayer.End.Chronicle;

        Assert.Equal(
            [],
            CharterPlayer.Content.Chapters.Take(5).SelectMany(chapter => chapter.Goals).Where(goal => !chronicle.TryGetGoal(goal.Id, out _))
                .Select(goal => goal.Id.Value));
        Assert.Equal(6, chronicle.OpenChapter);
        Assert.True(chronicle.TownNamed);
    }

    /// <summary>
    /// The server's cities have order seeds from their ids, so the HTTP run's cards are any seed's: on several seeds, with the tests' server
    /// clock origin, the player still finishes chapters 1 to 5 within its limit (M1-06).
    /// </summary>
    /// <param name="orderSeed">The order seed.</param>
    [Theory]
    [InlineData(1L)]
    [InlineData(-7_046_029_254_386_353_131L)]
    [InlineData(4_611_686_018_427_387_904L)]
    [InlineData(123_456_789L)]
    public void Play_AnyOrderSeed_FinishesChaptersOneToFive(long orderSeed)
    {
        CityState end = CharterPlayer.PlayFor(orderSeed, PostgresApiFactory.Start.ToUnixTimeSeconds()).End;

        Assert.True(end.Chronicle.OpenChapter == CharterPlayer.Content.Chapters.Count, $"seed {orderSeed}\n{EraOneLoop.Describe(end)}");
    }

    /// <summary>Replaying the kept acts alone, as the server would receive them, gives the city the player ended with.</summary>
    [Fact]
    public void Replay_WholeScript_GivesThePlayersCity()
    {
        CityState replayed = CharterPlayer.Replay(CharterPlayer.Script[^1].Time);
        Simulator.Advance(replayed, CharterPlayer.Content, CharterPlayer.End.Clock - replayed.Clock, CharterPlayer.Script[^1].Time + CharterPlayer.GraceSeconds);

        Assert.Equal(EraOneLoop.Describe(CharterPlayer.End), EraOneLoop.Describe(replayed));
    }
}
