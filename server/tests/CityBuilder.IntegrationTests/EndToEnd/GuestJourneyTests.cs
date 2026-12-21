using CityBuilder.Infrastructure.Content;
using CityBuilder.IntegrationTests.Postgres;

namespace CityBuilder.IntegrationTests.EndToEnd;

/// <summary>Checks the guest's ten-day itinerary before replaying it on PostgreSQL.</summary>
public sealed class GuestJourneyTests
{
    /// <summary>The same balance snapshot for both the planner and the HTTP host.</summary>
    internal static string ContentPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "content-charter-era1-8.json");

    /// <summary>A guest can cancel and restart research, trade and finish every chapter within ten days.</summary>
    /// <param name="seed">A repeatable order sequence.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(123456789)]
    [InlineData(987654321)]
    public void Play_GuestJourney_ReachesEpilogueWithinTenDays(long seed)
    {
        var content = ContentFileLoader.Load(ContentPath);
        var (steps, end) = new CharterPlayer(content).Play(seed, PostgresApiFactory.Start.ToUnixTimeSeconds(), guest: true);
        string[] commands = [.. steps.SelectMany(step => step.Acts).Select(act => EraOneLoop.Request(act, Guid.Empty).Command)];
        Assert.True(end.Clock <= 864000, $"seed {seed}: {EraOneLoop.Describe(end)}");
        Assert.Equal(6, end.Chronicle.OpenChapter);
        Assert.True(end.Chronicle.Goals.Count == content.Chapters.Sum(chapter => chapter.Goals.Count),
            $"goals {end.Chronicle.Goals.Count}, orders {end.Chronicle.OrdersFulfilled}, caravans {end.Chronicle.CaravansFulfilled}, purse {end.Purse}");
        Assert.Contains(CharterPlayer.Charter, end.CompletedResearch);
        Assert.Contains("cancel-research", commands);
        Assert.Contains("move-building", commands);
        Assert.Contains("demolish-building", commands);
        Assert.Contains("fulfil-order", commands);
    }
}
