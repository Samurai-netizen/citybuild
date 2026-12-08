#nullable enable

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CityBuilder.Client.Net;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using NUnit.Framework;

namespace CityBuilder.Client.Tests.EditMode.Net
{
    /// <summary>
    /// <see cref="ContentService"/> and <see cref="ContentMapper"/> (M0-38): a real <c>GET /content</c> answer (<c>Tests/Fixtures/content.json</c>)
    /// becomes the engine's <see cref="GameContent"/> through the validating factory; a failed request and a refused answer are results.
    /// </summary>
    public sealed class ContentServiceTests
    {
        /// <summary>The fake wire of the current test.</summary>
        private FakeTransport _transport = null!;

        /// <summary>The service under test, over a client that carries a token.</summary>
        private ContentService _service = null!;

        /// <summary>Before each test: a service over a fake wire; the client holds a token as after a login.</summary>
        [SetUp]
        public void CreateService()
        {
            _transport = new FakeTransport();
            var api = new ApiClient("http://localhost:8080", 15, _transport, allowInsecureHttp: true);
            api.SetAccessToken("tok-1");
            _service = new ContentService(api);
        }

        /// <summary>The real answer gives valid content, and the request is an authenticated <c>GET /api/v1/content</c>.</summary>
        [Test]
        public async Task Load_TheRealAnswer_GivesValidContent()
        {
            _transport.Answer(200, Fixtures.Read("content.json"));

            ContentLoadResult result = await _service.LoadAsync(CancellationToken.None);

            Assert.That(result.IsSuccess, Is.True, Describe(result));
            Assert.That(result.ApiError, Is.Null);
            Assert.That(result.IsInvalidContent, Is.False);
            Assert.That(_transport.Requests, Has.Count.EqualTo(1));
            Assert.That(_transport.Requests[0].Method, Is.EqualTo("GET"));
            Assert.That(_transport.Requests[0].Url, Is.EqualTo("http://localhost:8080/api/v1/content"));
            Assert.That(_transport.Requests[0].AccessToken, Is.EqualTo("tok-1"));
        }

        /// <summary>The server clock's speed comes along: it is not content, and the display clock needs it.</summary>
        [Test]
        public async Task Load_TheRealAnswer_CarriesTheTimeScale()
        {
            _transport.Answer(200, Fixtures.Read("content.json").Replace("\"timeScale\":1", "\"timeScale\":60"));

            ContentLoadResult result = await _service.LoadAsync(CancellationToken.None);

            Assert.That(result.IsSuccess, Is.True, Describe(result));
            Assert.That(result.TimeScale, Is.EqualTo(60));
        }

        /// <summary>A time scale the display clock cannot run on is an answer outside the contract.</summary>
        [Test]
        public async Task Load_ATimeScaleBelowOne_IsAnInvalidResponse()
        {
            _transport.Answer(200, Fixtures.Read("content.json").Replace("\"timeScale\":1", "\"timeScale\":0"));

            ContentLoadResult result = await _service.LoadAsync(CancellationToken.None);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ApiError!.Code, Is.EqualTo(ApiErrorCodes.ClientInvalidResponse));
        }

        /// <summary>The content carries the numbers of the answer: version, rules, the starter city, the era and the items.</summary>
        [Test]
        public async Task Load_TheRealAnswer_CarriesRulesStartingCityEraAndItems()
        {
            _transport.Answer(200, Fixtures.Read("content.json"));

            GameContent content = (await _service.LoadAsync(CancellationToken.None)).Content!;

            Assert.That(content.ContentVersion, Is.EqualTo("era1-5"));
            Assert.That((content.Rules.GridWidth, content.Rules.GridHeight), Is.EqualTo((18, 14)));
            Assert.That(content.Rules.BuilderSlots, Is.EqualTo(2));
            Assert.That(content.Rules.TripCarryLimit, Is.EqualTo(10L));
            Assert.That(content.StartingCity.Era, Is.EqualTo(1));
            Assert.That(content.StartingCity.Purse, Is.EqualTo(1000L));
            Assert.That(content.Currency.Value, Is.EqualTo("coins"));
            Assert.That(content.AmountPresets.Select(preset => preset.Id.Value), Is.EqualTo(new[] { "all", "half", "quarter" }));
            Assert.That(content.TryGetEra(1, out EraDefinition? era), Is.True);
            Assert.That(era!.Name, Is.EqualTo("Early Middle Ages"));
            Assert.That(content.Items.Select(item => item.Id.Value), Is.EqualTo(new[] { "bread", "coins", "cut_stone", "flour", "grain", "logs", "planks", "stone" }));
        }

        /// <summary>Buildings keep their kind, recipe and levels: a house has no recipe, a sawmill has one, and a gated type names its research.</summary>
        [Test]
        public async Task Load_TheRealAnswer_CarriesBuildingsAndResearch()
        {
            _transport.Answer(200, Fixtures.Read("content.json"));
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(Fixtures.Read("content.json"))!;

            GameContent content = (await _service.LoadAsync(CancellationToken.None)).Content!;

            Assert.That(content.Buildings, Has.Count.EqualTo(dto.Buildings.Count));
            Assert.That(content.Research, Has.Count.EqualTo(dto.Research.Count));
            Assert.That(content.TryGetBuilding(new BuildingTypeId("house"), out BuildingDefinition? house), Is.True);
            Assert.That(house!.Kind, Is.EqualTo(BuildingKind.House));
            Assert.That(house.GetLevel(1).Recipe, Is.Null);
            Assert.That(content.TryGetBuilding(new BuildingTypeId("sawmill"), out BuildingDefinition? sawmill), Is.True);
            Assert.That(sawmill!.Kind, Is.EqualTo(BuildingKind.Producer));
            Assert.That(sawmill.GetLevel(1).Recipe!.Labor, Is.EqualTo(180L));
            Assert.That(sawmill.GetLevel(1).Recipe!.Inputs.Single().Quantity, Is.EqualTo(2L));
            Assert.That(sawmill.MaxLevel, Is.GreaterThan(1));
            Assert.That(sawmill.GetLevel(2).UpgradeSeconds, Is.GreaterThan(0L));
            Assert.That(content.TryGetBuilding(new BuildingTypeId("trading_post"), out BuildingDefinition? post), Is.True);
            Assert.That(post!.IsAvailableAtStart, Is.False);
            Assert.That(post.UnlockedByResearch!.Value.Value, Is.EqualTo("trade_charter"));
        }

        /// <summary>A type's base max level survives the mapping (M1-02): the cottage has three levels and reaches two without research.</summary>
        [Test]
        public async Task Load_TheRealAnswer_KeepsTheBaseMaxLevel()
        {
            _transport.Answer(200, Fixtures.Read("content.json"));

            GameContent content = (await _service.LoadAsync(CancellationToken.None)).Content!;

            Assert.That(content.TryGetBuilding(new BuildingTypeId("house"), out BuildingDefinition? house), Is.True);
            Assert.That((house!.MaxLevel, house.BaseMaxLevel), Is.EqualTo((3, 2)));
        }

        /// <summary>Every effect type the answer holds survives the mapping, which the factory proves by accepting the research that uses it.</summary>
        [Test]
        public async Task Load_TheRealAnswer_KeepsEveryEffectOfEveryResearch()
        {
            _transport.Answer(200, Fixtures.Read("content.json"));
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(Fixtures.Read("content.json"))!;

            GameContent content = (await _service.LoadAsync(CancellationToken.None)).Content!;

            foreach (ContentResearchDto research in dto.Research)
            {
                Assert.That(content.TryGetResearch(new ResearchId(research.Id), out ResearchDefinition? definition), Is.True, research.Id);
                Assert.That(definition!.Effects, Has.Count.EqualTo(research.Effects.Count), research.Id);
                Assert.That(definition.Prerequisites.Select(p => p.Value), Is.EqualTo(research.Prerequisites), research.Id);
            }
        }

        /// <summary>
        /// The Chronicle survives the mapping (M1-04): the engine's content has the six chapters with every goal, each goal its chapter, its
        /// condition, its coins and its decoration, and the nine decorations by id.
        /// </summary>
        [Test]
        public async Task Load_TheRealAnswer_KeepsTheChronicle()
        {
            _transport.Answer(200, Fixtures.Read("content.json"));
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(Fixtures.Read("content.json"))!;

            GameContent content = (await _service.LoadAsync(CancellationToken.None)).Content!;

            Assert.That(content.Chapters.Select(chapter => chapter.Number), Is.EqualTo(new[] { 1, 2, 3, 4, 5, 6 }));
            Assert.That(content.Chapters.Sum(chapter => chapter.Goals.Count), Is.EqualTo(dto.Chapters!.Sum(chapter => chapter.Goals.Count)));
            Assert.That(content.TryGetGoal(new GoalId("c2_woodcutter_l2"), out GoalDefinition? level), Is.True);
            Assert.That(
                (level!.Chapter, level.Advisor, level.Condition.Kind, level.Condition.Building!.Value.Value, level.Condition.MinLevel, level.Coins),
                Is.EqualTo((2, "builder", GoalConditionKind.BuildingCount, "woodcutter", 2, 150L)));
            Assert.That(content.TryGetGoal(new GoalId("c3_bridge"), out GoalDefinition? bridge), Is.True);
            Assert.That((bridge!.Condition.Kind, bridge.Condition.Bridges, bridge.Decoration!.Value.Value), Is.EqualTo((GoalConditionKind.RoadTiles, true, "market_cross")));
            Assert.That(content.Decorations.Select(decoration => decoration.Id.Value), Is.EquivalentTo(dto.Decorations!.Select(decoration => decoration.Id)));
        }

        /// <summary>
        /// The map survives the mapping (M1-03): the engine's content has the 18 × 14 map with the river on column 12 and the start area A,
        /// the bridge, the raw producers' sites, and the research that opens area B and allows bridges.
        /// </summary>
        [Test]
        public async Task Load_TheRealAnswer_KeepsTheMapTheBridgeAndTheSites()
        {
            _transport.Answer(200, Fixtures.Read("content.json"));

            GameContent content = (await _service.LoadAsync(CancellationToken.None)).Content!;

            MapDefinition map = content.Map!;
            Assert.That((map.Id, map.Width, map.Height, map.StartArea, map.RoughTileMillis), Is.EqualTo(("crossing", 18, 14, 'A', 10000L)));
            Assert.That((map.TerrainAt(12, 5), map.TerrainAt(0, 0), map.TerrainAt(8, 0), map.TerrainAt(13, 3)),
                Is.EqualTo((Terrain.Water, Terrain.Forest, Terrain.Rock, Terrain.Soil)));
            Assert.That((map.AreaAt(5, 5), map.AreaAt(0, 0), map.AreaAt(17, 0)), Is.EqualTo(('A', 'B', 'C')));
            Assert.That((content.Bridge!.Name, content.Bridge.TileMillis), Is.EqualTo(("Bridge", 1500L)));
            Assert.That(content.TryGetBuilding(new BuildingTypeId("woodcutter"), out BuildingDefinition? woodcutter), Is.True);
            Assert.That(woodcutter!.Site, Is.EqualTo(BuildingSite.NearForest));
            Assert.That(content.TryGetResearch(new ResearchId("land_survey"), out ResearchDefinition? survey), Is.True);
            Assert.That(survey!.Effects.OfType<OpenLandEffect>().Single().Area, Is.EqualTo('B'));
            Assert.That(content.TryGetResearch(new ResearchId("bridge_building"), out ResearchDefinition? bridges), Is.True);
            Assert.That(bridges!.Effects.Single(), Is.TypeOf<UnlockBridgeEffect>());
        }

        /// <summary>
        /// The merchant orders survive the mapping (M1-05): the engine's content has the Trading Post's three slots, the woodmonger's goods,
        /// the first tier's wait and band, the price of a good, and the caravan's merchant, factor and the decorations of the third and sixth caravans.
        /// </summary>
        [Test]
        public async Task Load_TheRealAnswer_KeepsTheOrders()
        {
            _transport.Answer(200, Fixtures.Read("content.json"));

            GameContent content = (await _service.LoadAsync(CancellationToken.None)).Content!;

            OrdersDefinition orders = content.Orders!;
            Assert.That((orders.Building.Value, orders.Slots, orders.DayStartSecond, orders.Mixer.Value), Is.EqualTo(("trading_post", 3, 18_000L, "quartermaster")));
            Assert.That(orders.TryGetMerchant(new MerchantId("woodmonger"), out MerchantDefinition? woodmonger), Is.True);
            Assert.That(woodmonger!.Items.Select(item => item.Value), Is.EqualTo(new[] { "logs", "planks" }));
            OrderTierDefinition first = orders.TierFor(1);
            Assert.That((first.RefillSeconds, first.MarkupPermille.Min, first.MarkupPermille.Max), Is.EqualTo((1200L, 1300L, 1500L)));
            Assert.That(orders.PriceOf(new ItemId("planks")), Is.EqualTo(5L));
            Assert.That(
                (orders.Caravan.Merchant.Value, orders.Caravan.AmountFactor, orders.Caravan.MarkupPermille, orders.Caravan.DecorationOf(3)!.Value.Value, orders.Caravan.DecorationOf(6)!.Value.Value),
                Is.EqualTo(("river_trader", 3L, 2000, "bench", "flower_bed")));
        }

        /// <summary>The mapper writes the content file's spelling of a kind (<c>house</c>, <c>courierStation</c>), not the response's.</summary>
        [Test]
        public void Mapper_WritesTheContentFilesKindSpelling()
        {
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(Fixtures.Read("content.json"))!;

            var data = ContentMapper.ToData(dto);

            Assert.That(
                data.Buildings!.Select(b => b!.Kind).Distinct().OrderBy(k => k, StringComparer.Ordinal),
                Is.EqualTo(new[] { "courierStation", "house", "producer", "science", "warehouse" }));
            Assert.That(data.Buildings!.First(b => b!.Id == "house")!.Levels![0]!.Recipe, Is.Null);
            Assert.That(data.Buildings!.First(b => b!.Id == "sawmill")!.Levels![0]!.UpgradeCost, Is.Null);
        }

        /// <summary>Content the factory refuses is a result that lists every error with its path, not an exception and not a half-built content.</summary>
        [Test]
        public async Task Load_ContentWithRuleErrors_ListsEveryErrorAndHasNoContent()
        {
            // Two rules the map does not depend on (M1-03: a broken grid also breaks every map row).
            string text = Fixtures.Read("content.json");
            Assert.That(text, Does.Contain("\"builderSlots\":2,").And.Contain("\"minCycleSeconds\":10,"), "the fixture changed: update this test");
            string broken = text.Replace("\"builderSlots\":2,", "\"builderSlots\":0,").Replace("\"minCycleSeconds\":10,", "\"minCycleSeconds\":-1,");
            _transport.Answer(200, broken);

            ContentLoadResult result = await _service.LoadAsync(CancellationToken.None);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Content, Is.Null);
            Assert.That(result.ApiError, Is.Null);
            Assert.That(result.IsInvalidContent, Is.True);
            Assert.That(result.ContentErrors.Select(error => error.Path), Is.EquivalentTo(new[] { "rules.builderSlots", "rules.minCycleSeconds" }));
        }

        /// <summary>A building that points at an item the answer does not define is refused with a reference error naming where.</summary>
        [Test]
        public async Task Load_ContentWithAnUnknownItem_IsInvalid()
        {
            string broken = Fixtures.Read("content.json").Replace("\"cost\":{\"coins\":150,\"logs\":10}", "\"cost\":{\"coins\":150,\"gold\":10}");
            _transport.Answer(200, broken);

            ContentLoadResult result = await _service.LoadAsync(CancellationToken.None);

            Assert.That(result.IsInvalidContent, Is.True);
            Assert.That(result.ContentErrors.Any(error => error.Path.Contains("sawmill")), Is.True, string.Join("; ", result.ContentErrors));
        }

        /// <summary>A refusal by the server is a failed request with its code; the token being refused is how an expired login shows up.</summary>
        [Test]
        public async Task Load_Refused_IsAFailedRequest_WithTheServersCode()
        {
            _transport.Answer(401, Fixtures.Read("error-401-AUTHENTICATION_REQUIRED.json"));

            ContentLoadResult result = await _service.LoadAsync(CancellationToken.None);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.IsInvalidContent, Is.False);
            Assert.That(result.ApiError!.Code, Is.EqualTo(ApiErrorCodes.AuthenticationRequired));
        }

        /// <summary>A lost connection and a proxy's HTML page are failed requests with the client codes.</summary>
        [Test]
        public async Task Load_WithoutAConnectionOrWithAProxyPage_IsAFailedRequest()
        {
            _transport.Fail("down").Answer(502, "<html>Bad Gateway</html>");

            ContentLoadResult lost = await _service.LoadAsync(CancellationToken.None);
            ContentLoadResult proxy = await _service.LoadAsync(CancellationToken.None);

            Assert.That(lost.ApiError!.Code, Is.EqualTo(ApiErrorCodes.ClientNetworkError));
            Assert.That(proxy.ApiError!.Code, Is.EqualTo(ApiErrorCodes.ClientInvalidResponse));
        }

        /// <summary>A 200 answer that lacks required members is not content: it fails as an invalid response before the factory sees it.</summary>
        [Test]
        public async Task Load_AnAnswerWithoutRules_IsAnInvalidResponse()
        {
            _transport.Answer(200, "{\"contentVersion\":\"x\"}");

            ContentLoadResult result = await _service.LoadAsync(CancellationToken.None);

            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.ApiError!.Code, Is.EqualTo(ApiErrorCodes.ClientInvalidResponse));
        }

        /// <summary>A cancelled load throws, as every call of the client does.</summary>
        [Test]
        public void Load_Cancelled_Throws()
        {
            _transport.NeverAnswer();
            using (var cancel = new CancellationTokenSource())
            {
                Task<ContentLoadResult> load = _service.LoadAsync(cancel.Token);
                cancel.Cancel();

                Assert.That(async () => await load, Throws.InstanceOf<System.OperationCanceledException>());
            }
        }

        /// <summary>A failed request is neither a success nor invalid content, and carries no content errors.</summary>
        [Test]
        public void Result_RequestFailed_IsNeitherSuccessNorInvalidContent()
        {
            var error = new ApiError(ApiErrorCodes.ClientTimeout, 0, "late", null, null, null);

            ContentLoadResult failed = ContentLoadResult.RequestFailed(error);

            Assert.That(failed.IsSuccess, Is.False);
            Assert.That(failed.IsInvalidContent, Is.False);
            Assert.That(failed.ContentErrors, Is.Empty);
        }

        /// <summary>The errors of a result as text, for an assertion message.</summary>
        private static string Describe(ContentLoadResult result)
        {
            return result.ApiError != null ? result.ApiError.ToString() : string.Join("; ", result.ContentErrors.Select(error => error.ToString()));
        }
    }
}
