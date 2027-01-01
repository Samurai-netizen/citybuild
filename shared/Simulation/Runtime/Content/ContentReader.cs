#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// The shape phase of <see cref="GameContentFactory.Create"/>: turns the data into definitions and reports every value that is missing,
    /// malformed or not allowed where it is. Rules about the values themselves (signs, references, levels, the research graph) come after.
    /// </summary>
    internal sealed class ContentReader
    {
        /// <summary>The JSON value of <c>kind</c> for a house, which provides workers (<see cref="BuildingKind.House"/>).</summary>
        private const string _kindHouse = "house";
        /// <summary>The JSON value of <c>kind</c> for a producer, which runs a recipe (<see cref="BuildingKind.Producer"/>).</summary>
        private const string _kindProducer = "producer";

        /// <summary>The JSON name of <see cref="BuildingKind.Warehouse"/>.</summary>
        private const string _kindWarehouse = "warehouse";

        /// <summary>The JSON name of <see cref="BuildingKind.CourierStation"/>.</summary>
        private const string _kindCourierStation = "courierStation";

        /// <summary>The JSON name of <see cref="BuildingKind.Science"/>.</summary>
        private const string _kindScience = "science";
        /// <summary>The JSON value of an effect's <c>type</c> that unlocks a building type (<see cref="UnlockBuildingEffect"/>).</summary>
        private const string _effectUnlockBuilding = "unlockBuilding";
        /// <summary>The JSON value of an effect's <c>type</c> that reduces a producer's labor (<see cref="LaborReductionEffect"/>).</summary>
        private const string _effectLaborReduction = "laborReduction";
        /// <summary>The JSON value of an effect's <c>type</c> that raises an item's storage cap (<see cref="StorageCapBonusEffect"/>).</summary>
        private const string _effectStorageCapBonus = "storageCapBonus";

        /// <summary>The JSON name of <see cref="UnlockAmountModeEffect"/>.</summary>
        private const string _effectUnlockAmountMode = "unlockAmountMode";

        /// <summary>The JSON name of <see cref="WalkSpeedBonusEffect"/>.</summary>
        private const string _effectWalkSpeedBonus = "walkSpeedBonus";

        /// <summary>The JSON name of <see cref="MaxLevelBonusEffect"/>.</summary>
        private const string _effectMaxLevelBonus = "maxLevelBonus";

        /// <summary>The JSON name of <see cref="BuilderSlotBonusEffect"/>.</summary>
        private const string _effectBuilderSlotBonus = "builderSlotBonus";

        /// <summary>The JSON name of <see cref="ConstructionCrewLimitBonusEffect"/>.</summary>
        private const string _effectConstructionCrewLimitBonus = "constructionCrewLimitBonus";

        /// <summary>The JSON name of <see cref="GrantCharterEffect"/>.</summary>
        private const string _effectGrantCharter = "grantCharter";

        /// <summary>The JSON name of <see cref="OpenLandEffect"/>.</summary>
        private const string _effectOpenLand = "openLand";

        /// <summary>The JSON name of <see cref="UnlockBridgeEffect"/>.</summary>
        private const string _effectUnlockBridge = "unlockBridge";

        /// <summary>The JSON name of <see cref="AmountMode.Percent"/>.</summary>
        private const string _modePercent = "percent";

        /// <summary>The JSON name of <see cref="AmountMode.Exact"/>.</summary>
        private const string _modeExact = "exact";

        /// <summary>Where every shape error goes; shared with the rule phase that follows.</summary>
        private readonly ContentErrorList _errors;
        /// <summary>Reads the single values and reports their shape errors into <see cref="_errors"/>.</summary>
        private readonly FieldReader _fields;

        /// <summary>Reads the map, the bridge and the sites (M1-03).</summary>
        private readonly MapReader _map;

        /// <summary>Reads the decorations and the Chronicle (M1-04).</summary>
        private readonly ChronicleReader _chronicle;

        /// <summary>The shape phase of the merchant orders (M1-05).</summary>
        private readonly OrderReader _orders;

        /// <summary>Creates a reader that reports into the factory's error list.</summary>
        public ContentReader(ContentErrorList errors)
        {
            _errors = errors;
            _fields = new FieldReader(errors);
            _map = new MapReader(errors, _fields);
            _chronicle = new ChronicleReader(errors, _fields);
            _orders = new OrderReader(_fields);
        }

        /// <summary>The draft, or null when the data had shape errors (all of them are in the error list).</summary>
        public ContentDraft? Read(GameContentData data)
        {
            string version = _fields.RequireText(data.ContentVersion, "contentVersion");
            GameRules? rules = data.Rules is null ? MissingObject<GameRules>("rules") : ReadRules(data.Rules, "rules");
            StartingCityDefinition? startingCity = data.StartingCity is null
                ? MissingObject<StartingCityDefinition>("startingCity")
                : ReadStartingCity(data.StartingCity, "startingCity");
            List<EraDefinition> eras = _fields.ReadList(data.Eras, "eras", true, era => era.Id, ReadEra);
            List<ItemDefinition> items = _fields.ReadList(data.Items, "items", true, item => item.Id, ReadItem);
            List<ResearchDefinition> research = _fields.ReadList(data.Research, "research", true, node => node.Id, ReadResearch);
            Dictionary<BuildingTypeId, ResearchId> unlocks = FirstUnlockingResearch(research);
            List<BuildingDefinition> buildings = _fields.ReadList(
                data.Buildings, "buildings", true, building => building.Id, (building, path) => ReadBuilding(building, path, unlocks));
            List<RoadLevelDefinition> roadLevels = _fields.ReadList(
                data.Roads, "roads", true, level => level.Level?.ToString(CultureInfo.InvariantCulture), ReadRoadLevel);
            List<AmountPresetDefinition> amountPresets = _fields.ReadList(
                data.AmountPresets, "amountPresets", true, preset => preset.Id, ReadAmountPreset);

            MapDefinition? map = _map.ReadMap(data.Map, rules);
            BridgeDefinition? bridge = _map.ReadBridge(data.Bridge);
            List<DecorationDefinition> decorations = _chronicle.ReadDecorations(data.Decorations);
            List<ChapterDefinition> chapters = _chronicle.ReadChapters(data.Chapters);
            OrdersDefinition? orders = _orders.Read(data.Orders);
            TownNameDefinition? townName = data.TownName is null ? null : ReadTownName(data.TownName, "townName");
            FoundingDefinition? founding = data.Founding is null ? null : ReadFounding(data.Founding);
            if (_errors.Count > 0 || rules is null || startingCity is null)
            {
                return null;
            }

            return new ContentDraft(
                version, rules, startingCity, eras, items, buildings, research, roadLevels, amountPresets, map, bridge, decorations, chapters, orders, townName, founding);
        }

        /// <summary>Reads the founding building references, starting residents and limits by hall level.</summary>
        private FoundingDefinition? ReadFounding(FoundingData data)
        {
            int founders = _fields.RequireInt(data.Founders, "founding.founders");
            BuildingTypeId? hall = _fields.RequireId(data.Hall, "founding.hall", value => new BuildingTypeId(value));
            BuildingTypeId? cottage = _fields.RequireId(data.Cottage, "founding.cottage", value => new BuildingTypeId(value));
            var cottageLimits = new List<int>();
            if (data.CottageLimits is null)
            {
                _fields.Missing("founding.cottageLimits");
            }
            else
            {
                for (int index = 0; index < data.CottageLimits.Count; index++)
                {
                    string path = "founding.cottageLimits[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                    cottageLimits.Add(_fields.RequireInt(data.CottageLimits[index], path));
                }
            }

            return hall.HasValue && cottage.HasValue ? new FoundingDefinition(founders, hall.Value, cottage.Value, cottageLimits) : null;
        }

        /// <summary>Reads the town-name rules (M1-06): both lengths, the deny list and the default name are required; a missing or empty word is reported.</summary>
        private TownNameDefinition ReadTownName(TownNameData data, string path)
        {
            int minLength = _fields.RequireInt(data.MinLength, path + ".minLength");
            int maxLength = _fields.RequireInt(data.MaxLength, path + ".maxLength");
            var deny = new List<string>();
            if (data.Deny is null)
            {
                _fields.Missing(path + ".deny");
            }
            else
            {
                for (int index = 0; index < data.Deny.Count; index++)
                {
                    deny.Add(_fields.RequireText(data.Deny[index], path + ".deny[" + index.ToString(CultureInfo.InvariantCulture) + "]"));
                }
            }

            string defaultName = _fields.RequireText(data.DefaultName, path + ".defaultName");
            return new TownNameDefinition(minLength, maxLength, deny.AsReadOnly(), defaultName);
        }

        /// <summary>Reports a missing required object (such as <c>rules</c>) and returns null for it.</summary>
        private T? MissingObject<T>(string path)
            where T : class
        {
            _fields.Missing(path);
            return null;
        }

        /// <summary>
        /// Reads the global rules; every value is required but the route building, the builder queue's length and the two refund shares (0
        /// when left out).
        /// </summary>
        private GameRules ReadRules(GameRulesData data, string path) =>
            new GameRules(
                _fields.RequireInt(data.GridWidth, path + ".gridWidth"),
                _fields.RequireInt(data.GridHeight, path + ".gridHeight"),
                _fields.RequireInt(data.BuilderSlots, path + ".builderSlots"),
                _fields.RequireInt(data.ResearchSlots, path + ".researchSlots"),
                _fields.RequireLong(data.MinCycleSeconds, path + ".minCycleSeconds"),
                _fields.RequireInt(data.MaxLaborReductionPermille, path + ".maxLaborReductionPermille"),
                _fields.RequireLong(data.GroundTileMillis, path + ".groundTileMillis"),
                _fields.RequireInt(data.CrossingSpeedPermille, path + ".crossingSpeedPermille"),
                _fields.RequireLong(data.MinWalkSeconds, path + ".minWalkSeconds"),
                _fields.RequireInt(data.MaxWalkBonusPermille, path + ".maxWalkBonusPermille"),
                _fields.RequireLong(data.TripCarryLimit, path + ".tripCarryLimit"),
                _fields.RequireInt(data.MaxRouteStops, path + ".maxRouteStops"),
                _fields.RequireInt(data.MaxStopActions, path + ".maxStopActions"),
                _fields.RequireInt(data.MaxDeliveryLines, path + ".maxDeliveryLines"),
                data.RouteBuilding is null ? (BuildingTypeId?)null
                    : _fields.RequireId(data.RouteBuilding, path + ".routeBuilding", text => new BuildingTypeId(text)),
                data.BuilderQueueLength ?? 0,
                data.DemolishRefundPermille ?? 0,
                data.CancelResearchRefundPermille ?? 0,
                data.BuildingTilesUseRoadSpeed ?? false,
                data.ResearchBaselineWorkers ?? 0);

        /// <summary>Reads the starting city: its era number and stock (the map may be empty).</summary>
        private StartingCityDefinition ReadStartingCity(StartingCityData data, string path) =>
            new StartingCityDefinition(
                _fields.RequireInt(data.Era, path + ".era"),
                _fields.RequireLong(data.Purse, path + ".purse"));

        /// <summary>Reads one era; null when its id is missing or malformed (reported), since it can't be named then.</summary>
        private EraDefinition? ReadEra(EraData data, string path)
        {
            int number = _fields.RequireInt(data.Number, path + ".number");
            EraId? id = _fields.RequireId(data.Id, path + ".id", text => new EraId(text));
            string name = _fields.RequireText(data.Name, path + ".name");
            return id.HasValue ? new EraDefinition(number, id.Value, name) : null;
        }

        /// <summary>Reads one item; null when its id is missing or malformed (reported).</summary>
        private ItemDefinition? ReadItem(ItemData data, string path)
        {
            ItemId? id = _fields.RequireId(data.Id, path + ".id", text => new ItemId(text));
            string name = _fields.RequireText(data.Name, path + ".name");
            int era = _fields.RequireInt(data.Era, path + ".era");
            bool currency = _fields.RequireBool(data.Currency, path + ".currency");
            bool tradable = _fields.RequireBool(data.Tradable, path + ".tradable");
            return id.HasValue ? new ItemDefinition(id.Value, name, era, currency, tradable) : null;
        }

        /// <summary>
        /// Reads one research node; null when its id is missing or malformed (reported). Prerequisites are sorted by id, so equal content
        /// compares equal whatever order the file lists them in; effects keep the file's order.
        /// </summary>
        private ResearchDefinition? ReadResearch(ResearchData data, string path)
        {
            ResearchId? id = _fields.RequireId(data.Id, path + ".id", text => new ResearchId(text));
            string name = _fields.RequireText(data.Name, path + ".name");
            int era = _fields.RequireInt(data.Era, path + ".era");
            IReadOnlyList<ItemQuantity> cost = _fields.ReadItemAmounts(data.Cost, path + ".cost", true);
            long duration = _fields.RequireLong(data.DurationSeconds, path + ".durationSeconds");
            List<ResearchId> prerequisites = ReadPrerequisites(data.Prerequisites, path + ".prerequisites");
            List<ResearchEffect> effects = _fields.ReadList(data.Effects, path + ".effects", false, _ => null, ReadEffect);
            if (!id.HasValue)
            {
                return null;
            }

            IReadOnlyList<ResearchId> sortedPrerequisites = ReadOnlyLists.Sorted(prerequisites, (left, right) => left.CompareTo(right));
            return new ResearchDefinition(id.Value, name, era, cost, duration, sortedPrerequisites, ReadOnlyLists.From(effects));
        }

        /// <summary>Reads the prerequisite ids in file order, named by position (<c>prerequisites[#0]</c>); a malformed one is reported and left out.</summary>
        private List<ResearchId> ReadPrerequisites(List<string?>? texts, string path)
        {
            var prerequisites = new List<ResearchId>();
            for (int index = 0; texts is not null && index < texts.Count; index++)
            {
                ResearchId? prerequisite = _fields.RequireId(texts[index], path + "[#" + index.ToString(CultureInfo.InvariantCulture) + "]", text => new ResearchId(text));
                if (prerequisite.HasValue)
                {
                    prerequisites.Add(prerequisite.Value);
                }
            }

            return prerequisites;
        }

        /// <summary>
        /// Reads one effect by its <c>type</c>: each type has its own values, and a value of another type is an error. Null when the type is
        /// missing or unknown, or when its building or item id is missing or malformed (all reported); a missing number is reported and reads
        /// as 0, which the value rules then report too.
        /// </summary>
        private ResearchEffect? ReadEffect(ResearchEffectData data, string path)
        {
            switch (data.Type)
            {
                case null:
                    _fields.Missing(path + ".type");
                    return null;
                case _effectUnlockBuilding:
                    AllowOnlyEffectFields(data, path, building: true, item: false, permille: false, amount: false, mode: false);
                    BuildingTypeId? unlocked = _fields.RequireId(data.Building, path + ".building", text => new BuildingTypeId(text));
                    return unlocked.HasValue ? new UnlockBuildingEffect(unlocked.Value) : null;
                case _effectLaborReduction:
                    AllowOnlyEffectFields(data, path, building: true, item: false, permille: true, amount: false, mode: false);
                    BuildingTypeId? reduced = _fields.RequireId(data.Building, path + ".building", text => new BuildingTypeId(text));
                    int permille = _fields.RequireInt(data.Permille, path + ".permille");
                    return reduced.HasValue ? new LaborReductionEffect(reduced.Value, permille) : null;
                case _effectStorageCapBonus:
                    AllowOnlyEffectFields(data, path, building: false, item: true, permille: false, amount: true, mode: false);
                    ItemId? item = _fields.RequireId(data.Item, path + ".item", text => new ItemId(text));
                    long amount = _fields.RequireLong(data.Amount, path + ".amount");
                    return item.HasValue ? new StorageCapBonusEffect(item.Value, amount) : null;
                case _effectUnlockAmountMode:
                    AllowOnlyEffectFields(data, path, building: false, item: false, permille: false, amount: false, mode: true);
                    AmountMode? mode = ReadMode(data.Mode, path + ".mode");
                    return mode.HasValue ? new UnlockAmountModeEffect(mode.Value) : null;
                case _effectWalkSpeedBonus:
                    AllowOnlyEffectFields(data, path, building: false, item: false, permille: true, amount: false, mode: false);
                    return new WalkSpeedBonusEffect(_fields.RequireInt(data.Permille, path + ".permille"));
                case _effectMaxLevelBonus:
                    AllowOnlyEffectFields(data, path, building: true, item: false, permille: false, amount: true, mode: false);
                    BuildingTypeId? raised = _fields.RequireId(data.Building, path + ".building", text => new BuildingTypeId(text));
                    long levels = _fields.RequireLong(data.Amount, path + ".amount");
                    return raised.HasValue ? new MaxLevelBonusEffect(raised.Value, levels) : null;
                case _effectBuilderSlotBonus:
                    AllowOnlyEffectFields(data, path, building: false, item: false, permille: false, amount: true, mode: false);
                    return new BuilderSlotBonusEffect(_fields.RequireLong(data.Amount, path + ".amount"));
                case _effectConstructionCrewLimitBonus:
                    AllowOnlyEffectFields(data, path, building: false, item: false, permille: false, amount: true, mode: false);
                    return new ConstructionCrewLimitBonusEffect(_fields.RequireLong(data.Amount, path + ".amount"));
                case _effectGrantCharter:
                    AllowOnlyEffectFields(data, path, building: false, item: false, permille: false, amount: false, mode: false);
                    return new GrantCharterEffect();
                case _effectOpenLand:
                    AllowOnlyEffectFields(data, path, building: false, item: false, permille: false, amount: false, mode: false, area: true);
                    char? area = _map.ReadLetter(data.Area, path + ".area");
                    return area.HasValue ? new OpenLandEffect(area.Value) : null;
                case _effectUnlockBridge:
                    AllowOnlyEffectFields(data, path, building: false, item: false, permille: false, amount: false, mode: false);
                    return new UnlockBridgeEffect();
                default:
                    _fields.InvalidValue(
                        path + ".type",
                        $"'{data.Type}' is not an effect type: use '{_effectUnlockBuilding}', '{_effectLaborReduction}', '{_effectStorageCapBonus}', "
                        + $"'{_effectUnlockAmountMode}', '{_effectWalkSpeedBonus}', '{_effectMaxLevelBonus}', '{_effectBuilderSlotBonus}', "
                        + $"'{_effectConstructionCrewLimitBonus}', '{_effectGrantCharter}', '{_effectOpenLand}' or '{_effectUnlockBridge}'.");
                    return null;
            }
        }

        /// <summary>
        /// Reports every value an effect of this type doesn't have: each effect type has its own values, and a value of another type is a
        /// mistake (a typo, or a half-changed effect), never silently ignored. The flags say which values the type has.
        /// </summary>
        private void AllowOnlyEffectFields(
            ResearchEffectData data, string path, bool building, bool item, bool permille, bool amount, bool mode, bool area = false)
        {
            string reason = $"An effect of type '{data.Type}' has no such value.";
            _fields.Unexpected(!building && data.Building is not null, path + ".building", reason);
            _fields.Unexpected(!item && data.Item is not null, path + ".item", reason);
            _fields.Unexpected(!permille && data.Permille is not null, path + ".permille", reason);
            _fields.Unexpected(!amount && data.Amount is not null, path + ".amount", reason);
            _fields.Unexpected(!mode && data.Mode is not null, path + ".mode", reason);
            _fields.Unexpected(!area && data.Area is not null, path + ".area", reason);
        }

        /// <summary>The amount mode an <c>unlockAmountMode</c> effect names: <c>percent</c> or <c>exact</c> (a preset needs no research).</summary>
        /// <param name="text">The JSON text.</param>
        /// <param name="path">The JSON path, for errors.</param>
        /// <returns>The mode, or null after reporting a missing or unknown one.</returns>
        private AmountMode? ReadMode(string? text, string path)
        {
            switch (text)
            {
                case null:
                    _fields.Missing(path);
                    return null;
                case _modePercent:
                    return AmountMode.Percent;
                case _modeExact:
                    return AmountMode.Exact;
                default:
                    _fields.InvalidValue(path, $"'{text}' is not an amount mode that research unlocks: use '{_modePercent}' or '{_modeExact}'.");
                    return null;
            }
        }

        /// <summary>
        /// Reads one building type; null when its id is missing or malformed (reported). Its levels are sorted by number, and
        /// <see cref="BuildingDefinition.UnlockedByResearch"/> comes from <paramref name="unlocks"/> when the type isn't available at the start.
        /// </summary>
        private BuildingDefinition? ReadBuilding(BuildingData data, string path, Dictionary<BuildingTypeId, ResearchId> unlocks)
        {
            BuildingTypeId? id = _fields.RequireId(data.Id, path + ".id", text => new BuildingTypeId(text));
            string name = _fields.RequireText(data.Name, path + ".name");
            BuildingKind kind = ReadKind(data.Kind, path + ".kind");
            int era = _fields.RequireInt(data.Era, path + ".era");
            bool availableAtStart = _fields.RequireBool(data.AvailableAtStart, path + ".availableAtStart");
            int? maxPerCity = data.MaxPerCity;
            IReadOnlyList<ItemQuantity> cost = _fields.ReadItemAmounts(data.Cost, path + ".cost", true);
            long buildSeconds = _fields.RequireLong(data.BuildSeconds, path + ".buildSeconds");
            List<BuildingLevelDefinition> levels = _fields.ReadList(
                data.Levels, path + ".levels", true, level => level.Level?.ToString(CultureInfo.InvariantCulture), ReadLevel);
            if (!id.HasValue)
            {
                return null;
            }

            ResearchId? unlockedBy = !availableAtStart && unlocks.TryGetValue(id.Value, out ResearchId research) ? research : (ResearchId?)null;
            IReadOnlyList<BuildingLevelDefinition> sortedLevels = ReadOnlyLists.From(levels.OrderBy(level => level.Level));
            int baseMaxLevel = data.BaseMaxLevel ?? sortedLevels.Count;
            BuildingSite site = _map.ReadSite(data.Site, path + ".site");
            return new BuildingDefinition(
                id.Value, name, kind, era, cost, buildSeconds, availableAtStart, maxPerCity, unlockedBy, sortedLevels, baseMaxLevel, site,
                data.Demolishable ?? true, data.ShortageSpeedPermille ?? IntegerMath.PermilleScale);
        }

        /// <summary>Reads <c>kind</c>: <c>house</c> or <c>producer</c>. A missing or unknown value is reported, and the stand-in is <see cref="BuildingKind.House"/>.</summary>
        private BuildingKind ReadKind(string? text, string path)
        {
            switch (text)
            {
                case null:
                    _fields.Missing(path);
                    return BuildingKind.House;
                case _kindHouse:
                    return BuildingKind.House;
                case _kindProducer:
                    return BuildingKind.Producer;
                case _kindWarehouse:
                    return BuildingKind.Warehouse;
                case _kindCourierStation:
                    return BuildingKind.CourierStation;
                case "surveyStation":
                    return BuildingKind.SurveyStation;
                case _kindScience:
                    return BuildingKind.Science;
                default:
                    _fields.InvalidValue(
                        path,
                        $"'{text}' is not a building kind: use '{_kindHouse}', '{_kindProducer}', '{_kindWarehouse}', '{_kindCourierStation}', 'surveyStation' or '{_kindScience}'.");
                    return BuildingKind.House;
            }
        }

        /// <summary>
        /// Reads one level. Level 1 is built, not upgraded to, so an upgrade cost or time there is an error; levels 2 and up need both. A
        /// missing <c>maxWorkers</c>, <c>workersProvided</c>, <c>carryLimit</c> or <c>staminaSeconds</c> reads as 0 and a missing <c>storage</c> as
        /// none here, and <see cref="BuildingRules"/> decides whether that kind needs it.
        /// </summary>
        private BuildingLevelDefinition ReadLevel(BuildingLevelData data, string path)
        {
            int level = _fields.RequireInt(data.Level, path + ".level");
            RecipeDefinition? recipe = data.Recipe is null ? null : ReadRecipe(data.Recipe, path + ".recipe");
            IReadOnlyList<ItemQuantity> storage = _fields.ReadItemAmounts(data.Storage, path + ".storage", false);
            IReadOnlyList<ItemQuantity> upgradeCost = ReadOnlyLists.From(Array.Empty<ItemQuantity>());
            long upgradeSeconds = 0;
            if (data.Level == 1)
            {
                const string reason = "Level 1 is built, not upgraded to, so it has no upgrade cost or time; the building's cost and buildSeconds apply.";
                _fields.Unexpected(data.UpgradeCost is not null, path + ".upgradeCost", reason);
                _fields.Unexpected(data.UpgradeSeconds is not null, path + ".upgradeSeconds", reason);
            }
            else if (data.Level > 1)
            {
                upgradeCost = _fields.ReadItemAmounts(data.UpgradeCost, path + ".upgradeCost", true);
                upgradeSeconds = _fields.RequireLong(data.UpgradeSeconds, path + ".upgradeSeconds");
            }

            return new BuildingLevelDefinition(
                level,
                data.MaxWorkers ?? 0,
                data.WorkersProvided ?? 0,
                recipe,
                storage,
                data.CarryLimit ?? 0,
                data.StaminaSeconds ?? 0,
                upgradeCost,
                upgradeSeconds);
        }

        /// <summary>Reads one road level: its number, name, tile time and cost, all required (the cost map may be empty).</summary>
        private RoadLevelDefinition ReadRoadLevel(RoadLevelData data, string path) =>
            new RoadLevelDefinition(
                _fields.RequireInt(data.Level, path + ".level"),
                _fields.RequireText(data.Name, path + ".name"),
                _fields.RequireLong(data.TileMillis, path + ".tileMillis"),
                _fields.ReadItemAmounts(data.Cost, path + ".cost", true));

        /// <summary>Reads one amount preset: its id, name and percentage (the rules check the percentage afterwards).</summary>
        /// <param name="data">The preset as read.</param>
        /// <param name="path">The JSON path, for errors.</param>
        /// <returns>The preset, or null when its id is missing or bad.</returns>
        private AmountPresetDefinition? ReadAmountPreset(AmountPresetData data, string path)
        {
            AmountPresetId? id = _fields.RequireId(data.Id, path + ".id", text => new AmountPresetId(text));
            string name = _fields.RequireText(data.Name, path + ".name");
            int percent = _fields.RequireInt(data.Percent, path + ".percent");
            return id.HasValue ? new AmountPresetDefinition(id.Value, name, percent) : null;
        }

        /// <summary>Reads a recipe: inputs (optional, empty for a raw producer), outputs and labor (both required).</summary>
        private RecipeDefinition ReadRecipe(RecipeData data, string path) =>
            new RecipeDefinition(
                _fields.ReadItemAmounts(data.Inputs, path + ".inputs", false),
                _fields.ReadItemAmounts(data.Outputs, path + ".outputs", true),
                _fields.RequireLong(data.Labor, path + ".labor"));

        /// <summary>
        /// The research node that unlocks each building type, from the research effects, the only place an unlock is stated; this fills
        /// <see cref="BuildingDefinition.UnlockedByResearch"/>. The first node in file order wins; when more than one unlocks a type, the rule
        /// phase reports it and the content never becomes valid.
        /// </summary>
        private static Dictionary<BuildingTypeId, ResearchId> FirstUnlockingResearch(List<ResearchDefinition> research)
        {
            var unlocks = new Dictionary<BuildingTypeId, ResearchId>();
            foreach (ResearchDefinition node in research)
            {
                foreach (UnlockBuildingEffect unlock in node.Effects.OfType<UnlockBuildingEffect>())
                {
                    unlocks.TryAdd(unlock.Building, node.Id);
                }
            }

            return unlocks;
        }
    }
}
