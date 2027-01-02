#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// All game definitions, validated: the only form in which the engine accepts content. It can't be changed after it is made, and only
    /// <see cref="GameContentFactory.Create"/> makes it. Lists are sorted (items, building types and research by id in ordinal order, eras
    /// by number), so iterating them is deterministic; lookups by id never depend on dictionary order.
    /// </summary>
    public sealed class GameContent
    {
        /// <summary>Every era by its number, for <see cref="TryGetEra"/>; filled once in the constructor and never changed.</summary>
        private readonly Dictionary<int, EraDefinition> _erasByNumber = new Dictionary<int, EraDefinition>();
        /// <summary>Every item by its id, for <see cref="TryGetItem"/>. Only looked up, never iterated, so its order can't leak into results.</summary>
        private readonly Dictionary<ItemId, ItemDefinition> _itemsById = new Dictionary<ItemId, ItemDefinition>();
        /// <summary>Every building type by its id, for <see cref="TryGetBuilding"/>; only looked up, never iterated.</summary>
        private readonly Dictionary<BuildingTypeId, BuildingDefinition> _buildingsById = new Dictionary<BuildingTypeId, BuildingDefinition>();
        /// <summary>Every research node by its id, for <see cref="TryGetResearch"/>; only looked up, never iterated.</summary>
        private readonly Dictionary<ResearchId, ResearchDefinition> _researchById = new Dictionary<ResearchId, ResearchDefinition>();
        /// <summary>Every goal by its id, for <see cref="TryGetGoal"/>; only looked up, never iterated.</summary>
        private readonly Dictionary<GoalId, GoalDefinition> _goalsById = new Dictionary<GoalId, GoalDefinition>();
        /// <summary>Every decoration by its id, for <see cref="TryGetDecoration"/>; only looked up, never iterated.</summary>
        private readonly Dictionary<DecorationId, DecorationDefinition> _decorationsById = new Dictionary<DecorationId, DecorationDefinition>();

        /// <summary>
        /// Freezes validated definitions: sorts the lists (eras by number, the rest by id in ordinal order) and builds the lookups. Only
        /// <see cref="ContentDraft.ToContent"/> calls it, after every content rule passed; a duplicate key here would be a bug in the factory.
        /// </summary>
        internal GameContent(
            string contentVersion,
            GameRules rules,
            StartingCityDefinition startingCity,
            IEnumerable<EraDefinition> eras,
            IEnumerable<ItemDefinition> items,
            IEnumerable<BuildingDefinition> buildings,
            IEnumerable<ResearchDefinition> research,
            IEnumerable<RoadLevelDefinition> roadLevels,
            IEnumerable<AmountPresetDefinition> amountPresets,
            MapDefinition? map = null,
            BridgeDefinition? bridge = null,
            IEnumerable<DecorationDefinition>? decorations = null,
            IEnumerable<ChapterDefinition>? chapters = null,
            OrdersDefinition? orders = null,
            TownNameDefinition? townName = null,
            FoundingDefinition? founding = null,
            ConstructionCrewDefinition? constructionCrews = null,
            UpkeepDefinition? upkeep = null)
        {
            Founding = founding;
            ConstructionCrews = constructionCrews;
            Upkeep = upkeep;
            TownName = townName;
            Orders = orders;
            Decorations = ReadOnlyLists.Sorted(decorations ?? Array.Empty<DecorationDefinition>(), (left, right) => left.Id.CompareTo(right.Id));
            Chapters = ReadOnlyLists.Sorted(chapters ?? Array.Empty<ChapterDefinition>(), (left, right) => left.Number.CompareTo(right.Number));
            Map = map;
            Bridge = bridge;
            ContentVersion = contentVersion ?? throw new ArgumentNullException(nameof(contentVersion));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            StartingCity = startingCity ?? throw new ArgumentNullException(nameof(startingCity));
            Eras = ReadOnlyLists.Sorted(eras, (left, right) => left.Number.CompareTo(right.Number));
            Items = ReadOnlyLists.Sorted(items, (left, right) => left.Id.CompareTo(right.Id));
            Buildings = ReadOnlyLists.Sorted(buildings, (left, right) => left.Id.CompareTo(right.Id));
            Research = ReadOnlyLists.Sorted(research, (left, right) => left.Id.CompareTo(right.Id));
            RoadLevels = ReadOnlyLists.Sorted(roadLevels, (left, right) => left.Level.CompareTo(right.Level));
            AmountPresets = ReadOnlyLists.Sorted(amountPresets, (left, right) => left.Id.CompareTo(right.Id));

            // Add throws on a duplicate key: validation rejects duplicates first, so a throw here is a bug in the factory, not bad data.
            foreach (EraDefinition era in Eras)
            {
                _erasByNumber.Add(era.Number, era);
            }

            foreach (ItemDefinition item in Items)
            {
                _itemsById.Add(item.Id, item);
                if (item.IsCurrency)
                {
                    Currency = item.Id;
                }
            }

            foreach (BuildingDefinition building in Buildings)
            {
                _buildingsById.Add(building.Id, building);
            }

            foreach (ResearchDefinition node in Research)
            {
                _researchById.Add(node.Id, node);
            }

            foreach (DecorationDefinition decoration in Decorations)
            {
                _decorationsById.Add(decoration.Id, decoration);
            }

            foreach (ChapterDefinition chapter in Chapters)
            {
                foreach (GoalDefinition goal in chapter.Goals)
                {
                    _goalsById.Add(goal.Id, goal);
                }
            }
        }

        /// <summary>
        /// The merchant orders and the daily caravan (M1-05, <c>04</c> section 21), or <see langword="null"/> for content without them: then
        /// the board never opens.
        /// </summary>
        public OrdersDefinition? Orders { get; }

        /// <summary>The rules a town's name must pass (M1-06), or null for content in which no town can be named.</summary>
        public TownNameDefinition? TownName { get; }

        /// <summary>The founding and cottage limit rules, or null for a catalog with the original opening.</summary>
        public FoundingDefinition? Founding { get; }

        /// <summary>The construction crew definition, or null when the catalog uses citywide builder slots.</summary>
        public ConstructionCrewDefinition? ConstructionCrews { get; }

        /// <summary>The founding hall pantry and consumption settings when the catalog enables upkeep.</summary>
        public UpkeepDefinition? Upkeep { get; }

        /// <summary>The map (M1-03), or <see langword="null"/> for content without one: then every tile is grass and open.</summary>
        public MapDefinition? Map { get; }

        /// <summary>The bridge (M1-03), or <see langword="null"/> when the content has none.</summary>
        public BridgeDefinition? Bridge { get; }

        /// <summary>The decorations, by id (M1-04); empty for content without any.</summary>
        public IReadOnlyList<DecorationDefinition> Decorations { get; }

        /// <summary>
        /// The Chronicle's chapters, by number: <c>Chapters[0]</c> is chapter 1, without gaps (M1-04, <c>04</c> section 20); empty for content
        /// without a Chronicle.
        /// </summary>
        public IReadOnlyList<ChapterDefinition> Chapters { get; }

        /// <summary>The final chapter that opens with the Charter, if the catalog defines one.</summary>
        internal ChapterDefinition? CharterChapter =>
            Chapters.Count > 0 && Chapters[Chapters.Count - 1].OpensWithCharter ? Chapters[Chapters.Count - 1] : null;

        /// <summary>Looks up a Chronicle goal by its id.</summary>
        /// <param name="id">The goal id.</param>
        /// <param name="goal">The goal, when it exists.</param>
        /// <returns>True when the content defines the goal.</returns>
        public bool TryGetGoal(GoalId id, [NotNullWhen(true)] out GoalDefinition? goal) => _goalsById.TryGetValue(id, out goal);

        /// <summary>Looks up a decoration by its id.</summary>
        /// <param name="id">The decoration id.</param>
        /// <param name="decoration">The decoration, when it exists.</param>
        /// <returns>True when the content defines the decoration.</returns>
        public bool TryGetDecoration(DecorationId id, [NotNullWhen(true)] out DecorationDefinition? decoration) =>
            _decorationsById.TryGetValue(id, out decoration);

        /// <summary>The terrain of a tile of the grid: the map's, or grass for content without a map.</summary>
        public Terrain TerrainAt(int x, int y) => Map?.TerrainAt(x, y) ?? Terrain.Grass;

        /// <summary>The content's version, for example <c>mvp-1</c>. Snapshots carry it, so a client knows when to fetch the content again.</summary>
        public string ContentVersion { get; }

        /// <summary>The global rules.</summary>
        public GameRules Rules { get; }

        /// <summary>What a new city starts with.</summary>
        public StartingCityDefinition StartingCity { get; }

        /// <summary>The eras, by number: <c>Eras[0]</c> is era 1.</summary>
        public IReadOnlyList<EraDefinition> Eras { get; }

        /// <summary>The items, by id.</summary>
        public IReadOnlyList<ItemDefinition> Items { get; }

        /// <summary>The building types, by id.</summary>
        public IReadOnlyList<BuildingDefinition> Buildings { get; }

        /// <summary>The research nodes of every era, by id.</summary>
        public IReadOnlyList<ResearchDefinition> Research { get; }

        /// <summary>The road levels, by number: <c>RoadLevels[0]</c> is level 1, the one a road is placed at; there is at least one.</summary>
        public IReadOnlyList<RoadLevelDefinition> RoadLevels { get; }

        /// <summary>The highest level a road tile can reach.</summary>
        public int MaxRoadLevel => RoadLevels.Count;

        /// <summary>The amount presets, sorted by id (ordinal): the shares of a base every city may use without research (<c>04</c> section 19).</summary>
        public IReadOnlyList<AmountPresetDefinition> AmountPresets { get; }

        /// <summary>The currency: the one item that lives in the purse (content rule 4, <c>04</c> section 14).</summary>
        public ItemId Currency { get; }

        /// <summary>The definition of one road level.</summary>
        /// <param name="level">The level number, from 1 to <see cref="MaxRoadLevel"/>.</param>
        /// <returns>The level's definition.</returns>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="level"/> is below 1 or above <see cref="MaxRoadLevel"/>: a programmer error, since a road's level always comes from
        /// this content and an upgrade checks <see cref="MaxRoadLevel"/> first.
        /// </exception>
        public RoadLevelDefinition GetRoadLevel(int level)
        {
            if (level < 1 || level > MaxRoadLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"The road level must be between 1 and {MaxRoadLevel}.");
            }

            return RoadLevels[level - 1];
        }

        /// <summary>Looks up an era by its number.</summary>
        /// <param name="number">The era number, 1 for the first era.</param>
        /// <param name="era">The era, when it exists.</param>
        /// <returns>True when the content has an era with that number.</returns>
        public bool TryGetEra(int number, [NotNullWhen(true)] out EraDefinition? era) => _erasByNumber.TryGetValue(number, out era);

        /// <summary>Looks up an item by its id.</summary>
        /// <param name="id">The item id.</param>
        /// <param name="item">The item, when it exists.</param>
        /// <returns>True when the content defines the item.</returns>
        public bool TryGetItem(ItemId id, [NotNullWhen(true)] out ItemDefinition? item) => _itemsById.TryGetValue(id, out item);

        /// <summary>Looks up a building type by its id.</summary>
        /// <param name="id">The building type id.</param>
        /// <param name="building">The building type, when it exists.</param>
        /// <returns>True when the content defines the building type.</returns>
        public bool TryGetBuilding(BuildingTypeId id, [NotNullWhen(true)] out BuildingDefinition? building) =>
            _buildingsById.TryGetValue(id, out building);

        /// <summary>Looks up a research node by its id.</summary>
        /// <param name="id">The research id.</param>
        /// <param name="research">The research node, when it exists.</param>
        /// <returns>True when the content defines the research node.</returns>
        public bool TryGetResearch(ResearchId id, [NotNullWhen(true)] out ResearchDefinition? research) =>
            _researchById.TryGetValue(id, out research);

        /// <summary>Looks up an amount preset by its id.</summary>
        /// <param name="id">The preset's id.</param>
        /// <param name="preset">The preset, when the content has it.</param>
        /// <returns>True when the content has a preset with the id.</returns>
        public bool TryGetAmountPreset(AmountPresetId id, [NotNullWhen(true)] out AmountPresetDefinition? preset)
        {
            for (int index = 0; index < AmountPresets.Count; index++)
            {
                if (AmountPresets[index].Id == id)
                {
                    preset = AmountPresets[index];
                    return true;
                }
            }

            preset = null;
            return false;
        }
    }
}
