using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Cities;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Time.Testing;
using static CityBuilder.IntegrationTests.Contracts.ProblemAssert;
using static CityBuilder.IntegrationTests.Persistence.DatabaseCities;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>
/// The town-management commands over HTTP (M1-06; <c>core-instructions/05-api-contract.md</c>): <c>rename-city</c>, <c>move-building</c>,
/// <c>demolish-building</c>, <c>place-decoration</c>, <c>put-away-decoration</c> and <c>cancel-research</c>, on the raw JSON over a small
/// city in a <see cref="FakeCityStore"/> on the server's content: the real endpoints, pipeline, engine and serializer, no database. It
/// covers the snapshot's <c>townName</c> and <c>placedDecorations</c>, each rule's refusals, and the bodies no city could take (OD-13),
/// which are refused before the lock. In memory, no Docker.
/// </summary>
/// <param name="factory">The in-memory server; each test derives a copy with its city and clock.</param>
public sealed class TownManagementContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>The request id of the first command.</summary>
    private const string _requestId = "0199a1b2-c3d4-7e5f-8a9b-000000000061";

    /// <summary>The request id of a second command.</summary>
    private const string _secondRequestId = "0199a1b2-c3d4-7e5f-8a9b-000000000062";

    /// <summary>The server second the city was last settled at.</summary>
    private static readonly DateTimeOffset _settledAt = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);

    /// <summary>The player of the city.</summary>
    private static readonly Guid _playerId = Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a61");

    /// <summary>Restart requires confirmation and retries return the same fresh city without granting twice.</summary>
    [Fact]
    public async Task Restart_RequiresConfirmationAndReplaysOneFreshCity()
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;
        const string path = "/api/v1/commands/restart-city";
        string decline = $$"""{"requestId":"{{_requestId}}","confirm":false}""";
        string confirm = $$"""{"requestId":"{{_requestId}}","confirm":true}""";

        Assert.Equal(HttpStatusCode.BadRequest, (await ApiClient.PostAsync(server, path, _playerId, decline)).Status);
        Assert.Equal(0, store.LockCount);
        ApiResponse first = await ApiClient.PostAsync(server, path, _playerId, confirm);
        ApiResponse replay = await ApiClient.PostAsync(server, path, _playerId, confirm);

        Assert.Equal(HttpStatusCode.OK, first.Status);
        Assert.Equal(first.Json().ToJsonString(), replay.Json().ToJsonString());
        Assert.Empty((JsonArray)first.Json()["city"]!["buildings"]!);
        Assert.Equal("Newford", (string?)first.Json()["city"]!["townName"]);
        Assert.Equal(1, store.SaveCount);
        Assert.Equal(900, store.Ledger.Where(row => row.Item.Value == "coins").Sum(row => row.Delta));
    }

    /// <summary>A fresh city shows the content's default name and no placed decorations.</summary>
    [Fact]
    public async Task GetCity_Fresh_ShowsTheDefaultNameAndNoPlacedDecorations()
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        JsonNode city = (await ApiClient.GetAsync(server, "/api/v1/city", _playerId)).Json()["city"]!;

        Assert.Equal("Newford", (string?)city["townName"]);
        Assert.Equal("[]", city["placedDecorations"]!.ToJsonString());
    }

    /// <summary>
    /// The content answer names which building types can be demolished (M1-06): every Era I type but the Town Hall, so the client can say
    /// so before the player asks.
    /// </summary>
    [Fact]
    public async Task GetContent_NamesWhichTypesCanBeDemolished()
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        JsonArray buildings = (JsonArray)(await ApiClient.GetAsync(server, "/api/v1/content", _playerId)).Json()["buildings"]!;

        Assert.All(buildings, building => Assert.Equal((string?)building!["id"] != "town_hall", (bool)building!["demolishable"]!));
    }

    /// <summary>Renaming: the snapshot and a later <c>GET /city</c> show the new name.</summary>
    [Fact]
    public async Task Post_RenameCity_ShowsTheNewName()
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, "/api/v1/commands/rename-city", _playerId, Rename(_requestId, "Ashby on Lea"));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("Ashby on Lea", (string?)response.Json()["city"]!["townName"]);
        Assert.Equal("Ashby on Lea", (string?)(await ApiClient.GetAsync(server, "/api/v1/city", _playerId)).Json()["city"]!["townName"]);
    }

    /// <summary>
    /// A name that can never be valid on the server's content is <c>INVALID_ARGUMENT</c> before the lock, with nothing saved: too short, too
    /// long (25, and past the column's 40), a character outside the rule, a space at the end, a denied word in any case, empty, or no text.
    /// </summary>
    /// <param name="name">The name sent, as JSON.</param>
    [Theory]
    [InlineData("\"Ab\"")]
    [InlineData("\"Abcdefghijklmnopqrstuvwxy\"")]
    [InlineData("\"Abcdefghijklmnopqrstuvwxyzabcdefghijklmnopqrstuvwxyz\"")]
    [InlineData("\"Град--Юг\"")]
    [InlineData("\"O''Brien\"")]
    [InlineData("\"New -Town\"")]
    [InlineData("\"А\\u0000Б\"")]
    [InlineData("\"А\\u202eБ\"")]
    [InlineData("\"Ash<script>\"")]
    [InlineData("\"Ashby \"")]
    [InlineData("\"New ADMIN Town\"")]
    [InlineData("\"\"")]
    [InlineData("null")]
    [InlineData("42")]
    public async Task Security_RenameCity_NameThatCanNeverBeValid_IsRefusedBeforeTheLock(string name)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(
            server, "/api/v1/commands/rename-city", _playerId, $$"""{"requestId":"{{_requestId}}","name":{{name}}}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal("INVALID_ARGUMENT", (string)response.Json()["code"]!);
        Assert.Equal(0, store.LockCount);
        Assert.Equal(0, store.SaveCount);
    }

    /// <summary>Moving the warehouse to open grass: it stands there in the snapshot, nothing is paid.</summary>
    [Fact]
    public async Task Post_MoveBuilding_StandsOnTheNewTile()
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, "/api/v1/commands/move-building", _playerId, Move(_requestId, 3, 7, 8));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        JsonNode city = response.Json()["city"]!;
        Assert.Equal((7, 8), ((int)city["buildings"]![2]!["x"]!, (int)city["buildings"]![2]!["y"]!));
        Assert.Equal(100L, (long)city["purse"]!);
    }

    /// <summary>The move rule's refusals: water, land under mist, a taken tile, a building the city doesn't have.</summary>
    /// <param name="buildingId">The building sent.</param>
    /// <param name="x">The tile's column.</param>
    /// <param name="y">The tile's row.</param>
    /// <param name="status">The expected status.</param>
    /// <param name="code">The expected code.</param>
    [Theory]
    [InlineData(3, 12, 5, 422, "TERRAIN_BLOCKED")]
    [InlineData(3, 4, 1, 422, "LAND_CLOSED")]
    [InlineData(3, 4, 4, 409, "TILE_OCCUPIED")]
    [InlineData(9, 7, 8, 404, "BUILDING_NOT_FOUND")]
    public async Task Post_MoveBuildingRefused_IsProblemWithTheRulesCode(int buildingId, int x, int y, int status, string code)
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, "/api/v1/commands/move-building", _playerId, Move(_requestId, buildingId, x, y));

        AssertProblem(response, (HttpStatusCode)status, code, _requestId);
    }

    /// <summary>
    /// Demolishing the woodcutter with 30 logs inside is <c>GOODS_INSIDE</c> until confirmed; confirmed, it is gone and half its 80 coins come
    /// back. The Town Hall is <c>NOT_DEMOLISHABLE</c>.
    /// </summary>
    [Fact]
    public async Task Post_DemolishBuilding_NeedsTheLossConfirmedAndRefundsHalf()
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;
        const string path = "/api/v1/commands/demolish-building";

        AssertProblem(await ApiClient.PostAsync(server, path, _playerId, Demolish(_requestId, 2, confirm: false)), HttpStatusCode.Conflict, "GOODS_INSIDE", _requestId);
        AssertProblem(
            await ApiClient.PostAsync(server, path, _playerId, Demolish("0199a1b2-c3d4-7e5f-8a9b-000000000063", 7, confirm: true)),
            HttpStatusCode.UnprocessableEntity,
            "NOT_DEMOLISHABLE",
            "0199a1b2-c3d4-7e5f-8a9b-000000000063");
        ApiResponse response = await ApiClient.PostAsync(server, path, _playerId, Demolish(_secondRequestId, 2, confirm: true));

        Assert.Equal(HttpStatusCode.OK, response.Status);
        JsonNode city = response.Json()["city"]!;
        Assert.DoesNotContain(city["buildings"]!.AsArray(), building => (int)building!["id"]! == 2);
        Assert.Equal(140L, (long)city["purse"]!);
        Assert.Equal(0L, (long)city["totals"]!["logs"]!);
    }

    /// <summary>
    /// The one well the city owns is placed (it leaves <c>decorations</c> and shows in <c>placedDecorations</c>); a second is
    /// <c>DECORATION_NOT_OWNED</c>; putting it away gives it back; an empty tile is <c>DECORATION_NOT_FOUND</c>.
    /// </summary>
    [Fact]
    public async Task Post_PlaceAndPutAwayDecoration_NeverPlacesMoreThanOwned()
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse placed = await ApiClient.PostAsync(server, "/api/v1/commands/place-decoration", _playerId, Place(_requestId, "well", 7, 8));
        ApiResponse second = await ApiClient.PostAsync(server, "/api/v1/commands/place-decoration", _playerId, Place(_secondRequestId, "well", 8, 8));
        ApiResponse putAway = await ApiClient.PostAsync(
            server, "/api/v1/commands/put-away-decoration", _playerId, $$"""{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000064","x":7,"y":8}""");
        ApiResponse empty = await ApiClient.PostAsync(
            server, "/api/v1/commands/put-away-decoration", _playerId, $$"""{"requestId":"0199a1b2-c3d4-7e5f-8a9b-000000000065","x":7,"y":8}""");

        Assert.Equal(HttpStatusCode.OK, placed.Status);
        Assert.Equal("""[{"id":"well","x":7,"y":8}]""", placed.Json()["city"]!["placedDecorations"]!.ToJsonString());
        Assert.Equal("{}", placed.Json()["city"]!["decorations"]!.ToJsonString());
        AssertProblem(second, HttpStatusCode.UnprocessableEntity, "DECORATION_NOT_OWNED", _secondRequestId);
        Assert.Equal(HttpStatusCode.OK, putAway.Status);
        Assert.Equal("""{"well":1}""", putAway.Json()["city"]!["decorations"]!.ToJsonString());
        AssertProblem(empty, HttpStatusCode.NotFound, "DECORATION_NOT_FOUND", "0199a1b2-c3d4-7e5f-8a9b-000000000065");
    }

    /// <summary>A decoration the content doesn't have is <c>UNKNOWN_DECORATION</c>.</summary>
    [Fact]
    public async Task Post_PlaceUnknownDecoration_IsUnknownDecoration()
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, "/api/v1/commands/place-decoration", _playerId, Place(_requestId, "golden_statue", 7, 8));

        AssertProblem(response, HttpStatusCode.UnprocessableEntity, "UNKNOWN_DECORATION", _requestId);
    }

    /// <summary>
    /// Cancelling the running Trade Charter frees the slot and pays half its 150 coins back; cancelling a research that isn't running is
    /// <c>RESEARCH_NOT_RUNNING</c>.
    /// </summary>
    [Fact]
    public async Task Post_CancelResearch_FreesTheSlotAndRefundsHalf()
    {
        (FakeCityStore _, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;
        const string path = "/api/v1/commands/cancel-research";

        ApiResponse wrong = await ApiClient.PostAsync(server, path, _playerId, Cancel(_requestId, "sharp_axes"));
        ApiResponse response = await ApiClient.PostAsync(server, path, _playerId, Cancel(_secondRequestId, "trade_charter"));

        AssertProblem(wrong, HttpStatusCode.Conflict, "RESEARCH_NOT_RUNNING", _requestId);
        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Null(response.Json()["city"]!["research"]!["activeId"]);
        Assert.Equal(175L, (long)response.Json()["city"]!["purse"]!);
    }

    /// <summary>
    /// A body no city could take is <c>INVALID_ARGUMENT</c> (400) before the city is locked (OD-13), for each endpoint: a property the contract
    /// doesn't have (a cost, a refund, a count, a player), a missing field, an id below 1, a negative or off-map tile, text that is no id.
    /// </summary>
    /// <param name="path">The endpoint's last segment.</param>
    /// <param name="fields">The body's fields after the request id.</param>
    [Theory]
    [InlineData("rename-city", "\"name\":\"Ashby\",\"playerId\":\"0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a61\"")]
    [InlineData("rename-city", "\"townName\":\"Ashby\"")]
    [InlineData("move-building", "\"buildingId\":3,\"x\":7,\"y\":8,\"cost\":0")]
    [InlineData("move-building", "\"buildingId\":0,\"x\":7,\"y\":8")]
    [InlineData("move-building", "\"buildingId\":3,\"x\":-1,\"y\":8")]
    [InlineData("move-building", "\"buildingId\":3,\"x\":36,\"y\":8")]
    [InlineData("move-building", "\"buildingId\":3,\"x\":7")]
    [InlineData("demolish-building", "\"buildingId\":2,\"confirmLoss\":true,\"refund\":80")]
    [InlineData("demolish-building", "\"buildingId\":2")]
    [InlineData("demolish-building", "\"buildingId\":2,\"confirmLoss\":\"true\"")]
    [InlineData("place-decoration", "\"decorationId\":\"well\",\"x\":7,\"y\":8,\"count\":5")]
    [InlineData("place-decoration", "\"decorationId\":\"Well!\",\"x\":7,\"y\":8")]
    [InlineData("place-decoration", "\"decorationId\":\"well\",\"x\":7,\"y\":28")]
    [InlineData("put-away-decoration", "\"x\":7")]
    [InlineData("put-away-decoration", "\"x\":7,\"y\":-2")]
    [InlineData("cancel-research", "\"researchId\":\"trade_charter\",\"refund\":150")]
    [InlineData("cancel-research", "\"researchId\":\"Trade Charter\"")]
    public async Task Security_TownCommands_ShapeNoCityCouldTake_IsInvalidArgumentBeforeTheLock(string path, string fields)
    {
        (FakeCityStore store, WebApplicationFactory<Program> server) = Serve();
        await using WebApplicationFactory<Program> _ = server;

        ApiResponse response = await ApiClient.PostAsync(server, "/api/v1/commands/" + path, _playerId, $$"""{"requestId":"{{_requestId}}",{{fields}}}""");

        Assert.Equal(HttpStatusCode.BadRequest, response.Status);
        Assert.Equal("INVALID_ARGUMENT", (string)response.Json()["code"]!);
        Assert.Equal(0, store.SaveCount);
    }

    /// <summary>The JSON body of a rename-city.</summary>
    /// <param name="requestId">The request id.</param>
    /// <param name="name">The name.</param>
    /// <returns>The body.</returns>
    private static string Rename(string requestId, string name) => $$"""{"requestId":"{{requestId}}","name":"{{name}}"}""";

    /// <summary>The JSON body of a move-building.</summary>
    /// <param name="requestId">The request id.</param>
    /// <param name="buildingId">The building id.</param>
    /// <param name="x">The tile's column.</param>
    /// <param name="y">The tile's row.</param>
    /// <returns>The body.</returns>
    private static string Move(string requestId, int buildingId, int x, int y) =>
        $$"""{"requestId":"{{requestId}}","buildingId":{{buildingId}},"x":{{x}},"y":{{y}}}""";

    /// <summary>The JSON body of a demolish-building.</summary>
    /// <param name="requestId">The request id.</param>
    /// <param name="buildingId">The building id.</param>
    /// <param name="confirm">Whether the loss is confirmed.</param>
    /// <returns>The body.</returns>
    private static string Demolish(string requestId, int buildingId, bool confirm) =>
        $$"""{"requestId":"{{requestId}}","buildingId":{{buildingId}},"confirmLoss":{{(confirm ? "true" : "false")}}}""";

    /// <summary>The JSON body of a place-decoration.</summary>
    /// <param name="requestId">The request id.</param>
    /// <param name="decorationId">The decoration id.</param>
    /// <param name="x">The tile's column.</param>
    /// <param name="y">The tile's row.</param>
    /// <returns>The body.</returns>
    private static string Place(string requestId, string decorationId, int x, int y) =>
        $$"""{"requestId":"{{requestId}}","decorationId":"{{decorationId}}","x":{{x}},"y":{{y}}}""";

    /// <summary>The JSON body of a cancel-research.</summary>
    /// <param name="requestId">The request id.</param>
    /// <param name="researchId">The research id.</param>
    /// <returns>The body.</returns>
    private static string Cancel(string requestId, string researchId) => $$"""{"requestId":"{{requestId}}","researchId":"{{researchId}}"}""";

    /// <summary>A server copy with a store holding <see cref="City"/>, settled at <see cref="_settledAt"/>, its clock there.</summary>
    /// <returns>The store and the server; the caller disposes the server.</returns>
    private (FakeCityStore Store, WebApplicationFactory<Program> Server) Serve()
    {
        var store = new FakeCityStore();
        store.Add(City(ContentOf(factory)));
        return (store, store.Serve(factory, new FakeTimeProvider(_settledAt)));
    }

    /// <summary>
    /// The city of the tests at clock 0, on open grass of the map's start area: 100 coins; house 1 at (4,4); woodcutter 2 at (6,4) with 30
    /// logs; warehouse 3 at (6,6); Scriptorium 5 at (9,9) running Trade Charter (150 coins, paid) until 100 000; the Town Hall 7 at (3,9);
    /// one well owned, not placed.
    /// </summary>
    /// <param name="content">The server's content.</param>
    /// <returns>The city at state version 0.</returns>
    private static CityAggregate City(GameContent content)
    {
        Building[] buildings =
        [
            new(1, new BuildingTypeId("house"), 4, 4, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(2, new BuildingTypeId("woodcutter"), 6, 4, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0, [new(new ItemId("logs"), 30)]),
            new(3, new BuildingTypeId("warehouse"), 6, 6, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(5, new BuildingTypeId("scriptorium"), 9, 9, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            new(7, new BuildingTypeId("town_hall"), 3, 9, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
        ];
        var state = new CityState(
            0, era: 1, nextBuildingId: 8, purse: 100, buildings, [], new ActiveResearch(new ResearchId("trade_charter"), 0, 100_000),
            ownedDecorations: [KeyValuePair.Create(new DecorationId("well"), 1L)]);
        return new CityAggregate(
            Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4c61"), _playerId, state, [], _settledAt.ToUnixTimeSeconds(), 0, content.ContentVersion);
    }
}
