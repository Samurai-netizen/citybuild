using System.Net;
using CityBuilder.Application.Cities;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>HTTP refusals that need unlocked land, disconnected stores or a full return store.</summary>
/// <param name="factory">The API host with Era I content.</param>
public sealed class EraOneRefusalTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>Each rejected intent must return its own rule code without saving or spending anything.</summary>
    /// <param name="command">City command path segment.</param>
    /// <param name="fields">Intent fields after the request id.</param>
    /// <param name="code">Expected Problem Details code.</param>
    [Theory]
    [InlineData("place-building", "\"buildingTypeId\":\"woodcutter\",\"x\":5,\"y\":5", "NEEDS_FOREST")]
    [InlineData("place-building", "\"buildingTypeId\":\"quarry\",\"x\":5,\"y\":5", "NEEDS_ROCK")]
    [InlineData("place-building", "\"buildingTypeId\":\"farm\",\"x\":14,\"y\":11", "NEEDS_FERTILE_SOIL")]
    [InlineData("start-trip", "\"sourceId\":2,\"targetId\":3,\"itemId\":\"logs\",\"amount\":\"all\"", "NO_PATH")]
    [InlineData("assign-workers", "\"buildingId\":4,\"workers\":0", "COURIER_BUSY")]
    public async Task Post_UnusableSiteOrDelivery_ReturnsRuleAndSavesNothing(string command, string fields, string code)
    {
        const string requestId = "0199a1b2-c3d4-7e5f-8a9b-00000000000a";
        var clock = new FakeTimeProvider();
        GameContent content = ContentOf(factory);
        CityAggregate city = Town(content, clock.GetUtcNow(), command == "assign-workers");
        var store = new FakeCityStore();
        store.Add(ChronicleOpened(city, content));
        await using WebApplicationFactory<Program> server = store.Serve(factory, clock);

        ApiResponse response = await ApiClient.PostAsync(server, "/api/v1/commands/" + command, city.PlayerId,
            $$"""{"requestId":"{{requestId}}",{{fields}}}""");

        AssertProblem(response, HttpStatusCode.UnprocessableEntity, code, requestId);
        Assert.Equal(0, store.SaveCount);
        Assert.Empty(store.Ledger);
    }

    /// <summary>Creates a town with both banks open and no bridge.</summary>
    /// <param name="content">The server content.</param>
    /// <param name="now">The settlement instant.</param>
    /// <param name="loaded">Whether a courier is holding logs from a now full store.</param>
    /// <returns>The initial city.</returns>
    private static CityAggregate Town(GameContent content, DateTimeOffset now, bool loaded) => throw new NotImplementedException();
}
