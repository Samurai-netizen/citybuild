using CityBuilder.Application.Cities;
using CityBuilder.Simulation.Settlement;
using Microsoft.Extensions.Time.Testing;
using CityBuilder.Simulation.State;
using static CityBuilder.Application.Tests.Cities.SettleFixture;

namespace CityBuilder.Application.Tests.Cities;

/// <summary>Checks that an offline skip integrates with regular city settlement and command receipts.</summary>
public sealed class OfflineTimeSkipTests
{
    /// <summary>A skip advances through the engine, writes once and leaves the next real settlement anchored at real time.</summary>
    [Fact]
    public async Task Skip_PersistsSettlementAndReplaysWithoutAdvancing()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        InMemoryCityRepository repository = SawmillRepository();
        FakeTimeProvider clock = ClockAtLastSettled();
        var useCase = new OfflineTimeSkip(new RunnerPerRequest(repository), repository, new FixedContent(SettleFixture.Content), clock, Presence);
        Guid requestId = Guid.NewGuid();
        clock.Advance(TimeSpan.FromSeconds(15));

        long result = await useCase.ExecuteAsync(PlayerId, requestId, 3600, token);

        CityState expected = SawmillState();
        Simulator.Advance(expected, SettleFixture.Content, 15, expected.Clock + Presence.GraceSeconds);
        Simulator.Advance(expected, SettleFixture.Content, 3600, expected.Clock);
        Assert.Equal(expected.Clock, result);
        Assert.NotEmpty(repository.LastLedger!);
        Assert.Equal(requestId, repository.LastReceipt?.RequestId);
        Assert.Equal(1, repository.SaveCount);

        clock.Advance(TimeSpan.FromSeconds(30));
        Assert.Equal(result, await useCase.ExecuteAsync(PlayerId, requestId, 3600, token));
        Assert.Equal(1, repository.SaveCount);
        SettleCityResult settled = await UseCase(repository, clock).ExecuteAsync(PlayerId, token);
        Assert.Equal(30, settled.Settlement.ElapsedSeconds);
        Assert.Equal(result + 30, settled.City.State.Clock);
        Assert.Equal(2, settled.City.StateVersion);
    }

    /// <summary>The skipped interval starts offline even if the player is still inside their presence grace.</summary>
    [Fact]
    public async Task Skip_SpendsCourierStaminaAndDoesNotMarkPlayerPresent()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        CityState initial = SettleCityPresenceTests.RoutedCity();
        InMemoryCityRepository repository = RepositoryWith(initial);
        FakeTimeProvider clock = ClockAtLastSettled();
        var useCase = new OfflineTimeSkip(new RunnerPerRequest(repository), repository, new FixedContent(SettleFixture.Content), clock, Presence);
        clock.Advance(TimeSpan.FromSeconds(15));

        await useCase.ExecuteAsync(PlayerId, Guid.NewGuid(), 3600, token);

        CityState expected = SettleCityPresenceTests.RoutedCity();
        Simulator.Advance(expected, SettleFixture.Content, 15, expected.Clock + Presence.GraceSeconds);
        Simulator.Advance(expected, SettleFixture.Content, 3600, expected.Clock);
        CityAggregate stored = repository.Stored(PlayerId);
        Assert.Equal(LastSettled.ToUnixTimeSeconds(), stored.LastSeenUnixSec);
        Assert.Equal(clock.GetUtcNow().ToUnixTimeSeconds(), stored.LastSettledUnixSec);
        Assert.Equal(expected.Couriers.Single().Stamina, stored.State.Couriers.Single().Stamina);
        Assert.True(stored.State.Couriers.Single().Stamina < 14_400);
    }
}
