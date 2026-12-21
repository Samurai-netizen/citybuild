using CityBuilder.IntegrationTests.Postgres;

namespace CityBuilder.IntegrationTests.EndToEnd;

/// <summary>Checks the guest's ten-day itinerary before replaying it on PostgreSQL.</summary>
public sealed class GuestJourneyTests
{
    /// <summary>A guest can cancel and restart research, trade and finish every chapter within ten days.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(123456789)]
    [InlineData(987654321)]
    public void Play_GuestJourney_ReachesEpilogueWithinTenDays(long seed)
    {
        var (steps, end) = CharterPlayer.PlayFor(seed, PostgresApiFactory.Start.ToUnixTimeSeconds());
        string[] commands = [.. steps.SelectMany(step => step.Acts).Select(act => EraOneLoop.Request(act, Guid.Empty).Command)];
        Assert.True(end.Clock <= 864000, $"Finished at {end.Clock} seconds");
        Assert.Equal(6, end.Chronicle.OpenChapter);
        Assert.Contains(CharterPlayer.Charter, end.CompletedResearch);
        Assert.Contains("cancel-research", commands);
        Assert.Contains("move-building", commands);
        Assert.Contains("demolish-building", commands);
        Assert.Contains("fulfil-order", commands);
    }
}
