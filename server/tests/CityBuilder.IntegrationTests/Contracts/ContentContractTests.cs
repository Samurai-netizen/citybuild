using System.Net;
using System.Text.Json.Nodes;
using CityBuilder.Application.Content;
using CityBuilder.IntegrationTests.Persistence;
using CityBuilder.Simulation.Content;
using Microsoft.Extensions.DependencyInjection;

namespace CityBuilder.IntegrationTests.Contracts;

/// <summary>
/// <c>GET /api/v1/content</c> against the contract (<c>core-instructions/05-api-contract.md</c>) on the raw JSON, with the server's real
/// content: the names and types of every object, the nulls the contract writes, the sort orders, and that the text never changes between
/// calls. The numbers are checked against frozen content in <see cref="ContentGoldenTests"/>, so a balance change doesn't fail these.
/// In memory, no Docker.
/// </summary>
/// <param name="factory">The in-memory server with the real content.</param>
public sealed class ContentContractTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    /// <summary>A player id for the tokens; the content endpoint reads no city, so no player has to exist.</summary>
    private static readonly Guid _playerId = Guid.Parse("0199a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b");

    /// <summary>With a token the answer is 200 JSON that carries the version of the content the server loaded.</summary>
    [Fact]
    public async Task Get_WithToken_ReturnsTheLoadedContentAsJson()
    {
        ApiResponse response = await ApiClient.GetAsync(factory, "/api/v1/content", _playerId);

        Assert.Equal(HttpStatusCode.OK, response.Status);
        Assert.Equal("application/json; charset=utf-8", response.ContentType);
        Assert.Equal(factory.Services.GetRequiredService<IContentProvider>().Content.ContentVersion, (string?)response.Json()["contentVersion"]);
    }

    /// <summary>Every object of the document has exactly the contract's property names and JSON types; nothing is missing, extra or renamed.</summary>
    [Fact]
    public async Task Get_EveryObject_HasExactlyTheContractNamesAndTypes()
    {
        JsonNode content = (await ApiClient.GetAsync(factory, "/api/v1/content", _playerId)).Json();

        JsonShape.AssertObject(
            content,
            "contentVersion:string rules:object startingCity:object eras:array items:array buildings:array research:array roads:array amountPresets:array map:object bridge:object " +
            "decorations:array chapters:array orders:object townName:object",
            "$");
        JsonShape.AssertObject(content["townName"], "minLength:int maxLength:int deny:array defaultName:string", "$.townName");
        JsonNode orders = content["orders"]!;
        JsonShape.AssertObject(
            orders,
            "building:string slots:int daySeconds:int dayStartSecond:int shapeBudget:int smallOrderSharePermille:int storageReserve:int prices:object merchants:array mixer:string tiers:array caravan:object",
            "$.orders");
        AssertEach(orders["merchants"], "id:string name:string items:array", "$.orders.merchants");
        AssertEach(
            orders["tiers"], "fromChapter:int merchants:array kinds:object amounts:object markupPermille:object refillSeconds:int", "$.orders.tiers");
        JsonShape.AssertObject(
            orders["caravan"],
            "merchant:string kinds:object amountFactor:int markupPermille:int decorationEvery:int decorations:array",
            "$.orders.caravan");
        JsonShape.AssertObject(orders["caravan"]!["kinds"], "min:int max:int", "$.orders.caravan.kinds");
        JsonShape.AssertObject(content["map"], "id:string startArea:string roughTileMillis:int tiles:array areas:array", "$.map");
        JsonShape.AssertObject(content["bridge"], "name:string tileMillis:int cost:object", "$.bridge");
        JsonShape.AssertObject(
            content["rules"],
            "gridWidth:int gridHeight:int builderSlots:int builderQueueLength:int researchSlots:int " +
            "minCycleSeconds:int maxLaborReductionPermille:int groundTileMillis:int crossingSpeedPermille:int minWalkSeconds:int " +
            "maxWalkBonusPermille:int tripCarryLimit:int maxRouteStops:int maxStopActions:int maxDeliveryLines:int routeBuilding:string? demolishRefundPermille:int " +
            "cancelResearchRefundPermille:int timeScale:int buildingTilesUseRoadSpeed:bool",
            "$.rules");
        JsonShape.AssertObject(content["startingCity"], "era:int purse:int", "$.startingCity");
        AssertEach(content["decorations"], "id:string name:string", "$.decorations");
        AssertEach(content["chapters"], "number:int name:string goals:array", "$.chapters");
        JsonArray chapters = content["chapters"]!.AsArray();
        for (int c = 0; c < chapters.Count; c++)
        {
            AssertEach(chapters[c]!["goals"], "id:string advisor:string condition:object coins:int decoration:string?", $"$.chapters[{c}].goals");
            JsonArray goals = chapters[c]!["goals"]!.AsArray();
            for (int g = 0; g < goals.Count; g++)
            {
                JsonShape.AssertObject(
                    goals[g]!["condition"],
                    "kind:string building:string? minLevel:int? count:int? item:string? research:string? road:string?",
                    $"$.chapters[{c}].goals[{g}].condition");
            }
        }

        AssertEach(content["eras"], "number:int id:string name:string", "$.eras");
        AssertEach(content["items"], "id:string name:string era:int currency:bool tradable:bool", "$.items");
        AssertEach(
            content["buildings"],
            "id:string name:string kind:string era:int availableAtStart:bool unlockedBy:string? maxPerCity:int? cost:object buildSeconds:int baseMaxLevel:int site:string? demolishable:bool levels:array",
            "$.buildings");
        AssertEach(
            content["research"],
            "id:string name:string era:int cost:object durationSeconds:int prerequisites:array effects:array",
            "$.research");
        AssertEach(content["roads"], "level:int name:string tileMillis:int cost:object", "$.roads");
        AssertEach(content["amountPresets"], "id:string name:string percent:int", "$.amountPresets");
        foreach ((JsonNode building, int b) in content["buildings"]!.AsArray().Select((node, index) => (node!, index)))
        {
            AssertEach(
                building["levels"],
                "level:int maxWorkers:int workersProvided:int recipe:object? storage:object? carryLimit:int? staminaSeconds:int? " +
                "upgradeCost:object? upgradeSeconds:int?",
                $"$.buildings[{b}].levels");
            foreach ((JsonNode level, int l) in building["levels"]!.AsArray().Select((node, index) => (node!, index)))
            {
                if (level["recipe"] is { } recipe)
                {
                    JsonShape.AssertObject(recipe, "inputs:object outputs:object labor:int", $"$.buildings[{b}].levels[{l}].recipe");
                }
            }
        }

        // A node may have no effect (Era I's Land Survey and Bridge Building, M1-02), so the content as a whole must have effects, and
        // every effect of every node has the contract's shape.
        (JsonNode Effect, string Path)[] effects = content["research"]!.AsArray()
            .SelectMany((research, r) => Assert.IsType<JsonArray>(research!["effects"]).Select((effect, e) => (effect!, $"$.research[{r}].effects[{e}]")))
            .ToArray();
        Assert.NotEmpty(effects);
        foreach ((JsonNode effect, string path) in effects)
        {
            JsonShape.AssertObject(effect, "type:string building:string? item:string? permille:int? amount:int? mode:string? area:string?", path);
        }
    }

    /// <summary>
    /// The contract writes its nulls: only a producer has a recipe, only a producer or a warehouse a store, only a courier station a carry limit
    /// and stamina, level 1 has no upgrade, and an effect leaves the fields of other types null (CR-0008: the five kinds, two new effects); a building that may stand
    /// anywhere has a null site (M1-03).
    /// </summary>
    [Fact]
    public async Task Get_NotApplicableFields_AreNullNotMissing()
    {
        JsonNode content = (await ApiClient.GetAsync(factory, "/api/v1/content", _playerId)).Json();

        foreach (JsonNode building in content["buildings"]!.AsArray().Select(node => node!))
        {
            string kind = (string)building["kind"]!;
            Assert.True(kind is "House" or "Producer" or "Warehouse" or "CourierStation" or "Science", $"Unknown building kind {kind}.");
            foreach (JsonNode level in building["levels"]!.AsArray().Select(node => node!))
            {
                // Only a producer has a recipe; a producer and a warehouse have a store; only a courier station carries and tires.
                Assert.Equal(kind == "Producer", level["recipe"] is not null);
                Assert.Equal(kind is "Producer" or "Warehouse", level["storage"] is not null);
                Assert.Equal(kind == "CourierStation", level["carryLimit"] is not null);
                Assert.Equal(kind == "CourierStation", level["staminaSeconds"] is not null);
                // Level 1 is built, not upgraded to: no cost and no time, not an empty cost and 0 seconds.
                bool isFirst = (int)level["level"]! == 1;
                Assert.Equal(!isFirst, level["upgradeCost"] is not null);
                Assert.Equal(!isFirst, level["upgradeSeconds"] is not null);
            }

            // A building that may stand anywhere has no site (M1-03).
            Assert.True(building["site"] is null || (string)building["site"]! is "nearForest" or "nearRock" or "fertileSoil", $"Unknown site {building["site"]}.");

            // A building that needs no research has no research to name.
            Assert.Equal(!(bool)building["availableAtStart"]!, building["unlockedBy"] is not null);
        }

        foreach (JsonNode effect in content["research"]!.AsArray().SelectMany(research => research!["effects"]!.AsArray()).Select(node => node!))
        {
            (bool building, bool item, bool permille, bool amount, bool mode, bool area) = ((string)effect["type"]!) switch
            {
                "unlockBuilding" => (true, false, false, false, false, false),
                "laborReduction" => (true, false, true, false, false, false),
                "storageCapBonus" => (false, true, false, true, false, false),
                "unlockAmountMode" => (false, false, false, false, true, false),
                "walkSpeedBonus" => (false, false, true, false, false, false),
                "maxLevelBonus" => (true, false, false, true, false, false),
                "builderSlotBonus" => (false, false, false, true, false, false),
                "grantCharter" => (false, false, false, false, false, false),
                "openLand" => (false, false, false, false, false, true),
                "unlockBridge" => (false, false, false, false, false, false),
                var other => throw new InvalidOperationException($"Unknown effect type {other}."),
            };
            Assert.Equal(building, effect["building"] is not null);
            Assert.Equal(item, effect["item"] is not null);
            Assert.Equal(permille, effect["permille"] is not null);
            Assert.Equal(amount, effect["amount"] is not null);
            Assert.Equal(mode, effect["mode"] is not null);
            Assert.Equal(area, effect["area"] is not null);
        }
    }

    /// <summary>The lists and the maps come in a fixed order: eras by number, the rest by id in ordinal order, levels and road levels by level, keys by item id.</summary>
    [Fact]
    public async Task Get_ListsAndMaps_AreSorted()
    {
        JsonNode content = (await ApiClient.GetAsync(factory, "/api/v1/content", _playerId)).Json();

        Assert.Equal(content["eras"]!.AsArray().Select(era => (int)era!["number"]!).Order(), content["eras"]!.AsArray().Select(era => (int)era!["number"]!));
        AssertIdsAreOrdinal(content["items"]!);
        AssertIdsAreOrdinal(content["buildings"]!);
        AssertIdsAreOrdinal(content["research"]!);
        AssertIdsAreOrdinal(content["amountPresets"]!);
        Assert.Equal(Enumerable.Range(1, content["roads"]!.AsArray().Count), content["roads"]!.AsArray().Select(level => (int)level!["level"]!));
        foreach (JsonNode building in content["buildings"]!.AsArray().Select(node => node!))
        {
            AssertKeysAreOrdinal(building["cost"]!);
            Assert.Equal(Enumerable.Range(1, building["levels"]!.AsArray().Count), building["levels"]!.AsArray().Select(level => (int)level!["level"]!));
            foreach (JsonNode level in building["levels"]!.AsArray().Select(node => node!))
            {
                if (level["upgradeCost"] is { } upgradeCost)
                {
                    AssertKeysAreOrdinal(upgradeCost);
                }

                if (level["storage"] is { } storage)
                {
                    AssertKeysAreOrdinal(storage);
                }

                if (level["recipe"] is { } recipe)
                {
                    AssertKeysAreOrdinal(recipe["inputs"]!);
                    AssertKeysAreOrdinal(recipe["outputs"]!);
                }
            }
        }

        foreach (JsonNode research in content["research"]!.AsArray().Select(node => node!))
        {
            AssertKeysAreOrdinal(research["cost"]!);
            string[] prerequisites = research["prerequisites"]!.AsArray().Select(id => (string)id!).ToArray();
            Assert.Equal(prerequisites.Order(StringComparer.Ordinal), prerequisites);
        }
    }

    /// <summary>
    /// The response holds everything the client's validating factory needs (M0-38): rebuilding a <c>GameContent</c> from it and writing that
    /// back as a response gives the same text, so nothing the engine uses is lost on the way.
    /// </summary>
    [Fact]
    public async Task Get_Response_RebuildsTheSameContentThroughTheFactory()
    {
        ApiResponse response = await ApiClient.GetAsync(factory, "/api/v1/content", _playerId);

        Assert.Equal(ContentFromResponse.Normalize(response.Body), ContentFromResponse.ResponseOf(ContentFromResponse.Rebuild(response.Body)));
    }

    /// <summary>
    /// The Chronicle survives the client's way back (M1-04): the content rebuilt from the response has the six chapters, the 9 decorations and
    /// every goal with its condition and reward, and the conditions are written in their content-file form (<c>c1_cottage</c>: a house, any
    /// level from 1; <c>c1_name_town</c>: no fields; <c>c2_roads</c>: 8 tiles of road; <c>c6_every_type_l3</c>: level 3 and the bench).
    /// </summary>
    [Fact]
    public async Task Get_Chronicle_IsTheContentFilesAndRebuildsThroughTheFactory()
    {
        ApiResponse response = await ApiClient.GetAsync(factory, "/api/v1/content", _playerId);

        GameContent rebuilt = ContentFromResponse.Rebuild(response.Body);
        GameContent server = DatabaseCities.ContentOf(factory);
        Assert.Equal(server.Chapters.Select(Chapter), rebuilt.Chapters.Select(Chapter));
        Assert.Equal(9, rebuilt.Decorations.Count);
        JsonArray chapters = response.Json()["chapters"]!.AsArray();
        Assert.Equal(
            """{"id":"c1_cottage","advisor":"builder","condition":{"kind":"buildingCount","building":"house","minLevel":1,"count":1,"item":null,"research":null,"road":null},"coins":50,"decoration":null}""",
            chapters[0]!["goals"]![1]!.ToJsonString());
        Assert.Equal(
            """{"kind":"townNamed","building":null,"minLevel":null,"count":null,"item":null,"research":null,"road":null}""",
            chapters[0]!["goals"]![0]!["condition"]!.ToJsonString());
        Assert.Equal(
            """{"kind":"roadTiles","building":null,"minLevel":null,"count":8,"item":null,"research":null,"road":"road"}""",
            chapters[1]!["goals"]!.AsArray().Single(goal => (string)goal!["id"]! == "c2_roads")!["condition"]!.ToJsonString());
        JsonNode epilogue = chapters[5]!["goals"]!.AsArray().Single(goal => (string)goal!["id"]! == "c6_every_type_l3")!;
        Assert.Equal(
            """{"kind":"everyTypeAtLevel","building":null,"minLevel":3,"count":null,"item":null,"research":null,"road":null}""",
            epilogue["condition"]!.ToJsonString());
        Assert.Equal("bench", (string)epilogue["decoration"]!);
    }

    /// <summary>
    /// The merchant orders survive the client's way back (M1-05): the content rebuilt from the response has the same order building, day,
    /// prices, merchants, tiers and caravan, and they are written in their content-file form (the first merchant, the first tier).
    /// </summary>
    [Fact]
    public async Task Get_Orders_IsTheContentFilesAndRebuildsThroughTheFactory()
    {
        ApiResponse response = await ApiClient.GetAsync(factory, "/api/v1/content", _playerId);

        GameContent rebuilt = ContentFromResponse.Rebuild(response.Body);
        GameContent server = DatabaseCities.ContentOf(factory);
        Assert.NotNull(rebuilt.Orders);
        Assert.Equal(Orders(server.Orders!), Orders(rebuilt.Orders));
        JsonNode orders = response.Json()["orders"]!;
        Assert.Equal(10, (long)orders["storageReserve"]!);
        Assert.Equal(
            """{"id":"woodmonger","name":"Hob the Woodmonger","items":["logs","planks"]}""",
            orders["merchants"]![0]!.ToJsonString());
        Assert.Equal(
            """{"fromChapter":1,"merchants":["woodmonger"],"kinds":{"min":1,"max":1},"amounts":{"logs":{"min":10,"max":30},"planks":{"min":10,"max":30}},"markupPermille":""" +
            """{"min":1300,"max":1500},"refillSeconds":1200}""",
            orders["tiers"]![0]!.ToJsonString());
    }

    /// <summary>The orders as text with every value, so two contents compare by what they hold.</summary>
    /// <param name="orders">The orders.</param>
    /// <returns>Their text.</returns>
    private static string Orders(OrdersDefinition orders) =>
        $"{orders.Building} {orders.Slots} {orders.DaySeconds} {orders.DayStartSecond} {orders.ShapeBudget} reserve {orders.StorageReserve} mixer {orders.Mixer}; prices " +
        string.Join(",", orders.Prices.Select(price => $"{price.Item}={price.Quantity}")) + "; merchants " +
        string.Join(",", orders.Merchants.Select(merchant => $"{merchant.Id} {merchant.Name} [{string.Join(" ", merchant.Items)}]")) + "; tiers " +
        string.Join(",", orders.Tiers.Select(tier =>
            $"{tier.FromChapter} [{string.Join(" ", tier.Merchants)}] {tier.Kinds.Min}-{tier.Kinds.Max} " +
            string.Join(" ", tier.Amounts.Select(amount => $"{amount.Item}={amount.Range.Min}-{amount.Range.Max}")) +
            $" {tier.MarkupPermille.Min}-{tier.MarkupPermille.Max} {tier.RefillSeconds}")) +
        $"; caravan {orders.Caravan.Merchant} {orders.Caravan.Kinds.Min}-{orders.Caravan.Kinds.Max} {orders.Caravan.AmountFactor} " +
        $"{orders.Caravan.MarkupPermille} {orders.Caravan.DecorationEvery} [{string.Join(" ", orders.Caravan.Decorations)}]";

    /// <summary>A chapter as text with every goal, its condition and its reward, so two contents compare by what they hold.</summary>
    /// <param name="chapter">The chapter.</param>
    /// <returns>Its text.</returns>
    private static string Chapter(ChapterDefinition chapter) =>
        $"{chapter.Number} {chapter.Name}: " + string.Join("; ", chapter.Goals.Select(goal =>
            $"{goal.Id} {goal.Advisor} {goal.Condition.Kind} {goal.Condition.Building} {goal.Condition.MinLevel} {goal.Condition.Count} " +
            $"{goal.Condition.Item} {goal.Condition.Research} {goal.Condition.Bridges} {goal.Coins} {goal.Decoration}"));

    /// <summary>The same content gives the same text on every call, to the byte, and the time scale is 1 outside Development.</summary>
    [Fact]
    public async Task Get_Twice_ReturnsTheSameTextWithTimeScaleOne()
    {
        ApiResponse first = await ApiClient.GetAsync(factory, "/api/v1/content", _playerId);
        ApiResponse second = await ApiClient.GetAsync(factory, "/api/v1/content", Guid.NewGuid());

        Assert.Equal(first.Body, second.Body);
        Assert.Equal(1, (int)first.Json()["rules"]!["timeScale"]!);
    }

    /// <summary>Asserts that every element of a JSON array has the shape.</summary>
    /// <param name="array">The array.</param>
    /// <param name="shape">The shape of each element (<see cref="JsonShape.AssertObject"/>).</param>
    /// <param name="path">Where the array is in the document.</param>
    private static void AssertEach(JsonNode? array, string shape, string path)
    {
        JsonArray elements = Assert.IsType<JsonArray>(array);
        Assert.NotEmpty(elements);
        for (int index = 0; index < elements.Count; index++)
        {
            JsonShape.AssertObject(elements[index], shape, $"{path}[{index}]");
        }
    }

    /// <summary>Asserts that the <c>id</c> of each element of an array is in ordinal order (no culture, upper case before lower case).</summary>
    /// <param name="array">An array of objects that have an <c>id</c>.</param>
    private static void AssertIdsAreOrdinal(JsonNode array)
    {
        string[] ids = array.AsArray().Select(element => (string)element!["id"]!).ToArray();
        Assert.Equal(ids.Order(StringComparer.Ordinal), ids);
    }

    /// <summary>Asserts that the property names of a JSON object are in ordinal order.</summary>
    /// <param name="map">An object such as a cost.</param>
    private static void AssertKeysAreOrdinal(JsonNode map)
    {
        string[] keys = map.AsObject().Select(property => property.Key).ToArray();
        Assert.Equal(keys.Order(StringComparer.Ordinal), keys);
    }
}
