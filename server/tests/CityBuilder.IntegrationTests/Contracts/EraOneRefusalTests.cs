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
    [InlineData("place-building", "\"buildingTypeId\":\"woodcutter\",\"x\":5,\"y\":5", "INVALID_ARGUMENT")]
    [InlineData("move-building", "\"buildingId\":2,\"x\":5,\"y\":5", "NEEDS_FOREST")]
    [InlineData("place-building", "\"buildingTypeId\":\"quarry\",\"x\":5,\"y\":5", "INVALID_ARGUMENT")]
    [InlineData("move-building", "\"buildingId\":5,\"x\":5,\"y\":5", "NEEDS_ROCK")]
    [InlineData("place-building", "\"buildingTypeId\":\"farm\",\"x\":14,\"y\":11", "INVALID_ARGUMENT")]
    [InlineData("move-building", "\"buildingId\":6,\"x\":14,\"y\":11", "NEEDS_FERTILE_SOIL")]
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

        if (command == "place-building")
        {
            AssertProblem(response, HttpStatusCode.BadRequest, code, requestId);
            Assert.Equal(0, store.LockCount);
        }
        else
        {
            AssertProblem(response, HttpStatusCode.UnprocessableEntity, code, requestId);
            Assert.Equal(1, store.LockCount);
        }

        Assert.Equal(0, store.SaveCount);
        Assert.Empty(store.Ledger);
    }

    /// <summary>Creates a town with both banks open and no bridge.</summary>
    /// <param name="content">The server content.</param>
    /// <param name="now">The settlement instant.</param>
    /// <param name="loaded">Whether a courier is holding logs from a now full store.</param>
    /// <returns>The initial city.</returns>
    private static CityAggregate Town(GameContent content, DateTimeOffset now, bool loaded)
    {
        var logs = new ItemId("logs");
        Building[] buildings =
        [
            new(1, new BuildingTypeId("house"), 4, 4, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(2, new BuildingTypeId("woodcutter"), 7, 9, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, [new(logs, 40)]),
            new(3, new BuildingTypeId("warehouse"), 14, 3, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(4, new BuildingTypeId("courier_station"), 4, 6, 1, loaded ? 1 : 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(5, new BuildingTypeId("quarry"), 8, 3, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(6, new BuildingTypeId("farm"), 13, 3, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
        ];
        Courier[] couriers = loaded ? [new Courier(4, 1, CourierState.Resting, 0, null, null, 0, [new CourierLoad(logs, 2, 4)])] : [];
        var state = new CityState(0, 1, 7, 1000, buildings,
            [new("bridge_building"), new("open_fields"), new("stone_cutting"), new("trade_charter")], activeResearch: null, couriers: couriers);
        return new CityAggregate(Guid.NewGuid(), Guid.NewGuid(), state, state.CompletedResearch.ToDictionary(id => id, _ => 0L),
            now.ToUnixTimeSeconds(), 0, content.ContentVersion);
    }
}
