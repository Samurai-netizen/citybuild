#nullable enable
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// The shape phase of the Chronicle's content (M1-04, <c>04</c> section 20): reads the decorations and the chapters with their goals,
    /// reporting missing, malformed and unexpected values. Whether the goals can be reached is <see cref="ChronicleRules"/>' job.
    /// </summary>
    internal sealed class ChronicleReader
    {
        /// <summary>The JSON names of the condition kinds, in the order of <see cref="GoalConditionKind"/>.</summary>
        private static readonly string[] _kindNames =
        {
            "townNamed", "buildingCount", "produced", "researchDone", "roadTiles", "routesSet", "ordersFulfilled", "caravansFulfilled",
            "everyTypeAtLevel", "suppliesDelivered", "upkeepConsumed", "tilesDiscovered",
        };

        /// <summary>The JSON name of a road kind of <c>roadTiles</c> that counts roads on land.</summary>
        private const string _roadKindRoad = "road";

        /// <summary>The JSON name of a road kind of <c>roadTiles</c> that counts bridges.</summary>
        private const string _roadKindBridge = "bridge";

        /// <summary>Where the errors go.</summary>
        private readonly ContentErrorList _errors;

        /// <summary>The shared value readers.</summary>
        private readonly FieldReader _fields;

        /// <summary>Creates a reader that reports into <paramref name="errors"/> through <paramref name="fields"/>.</summary>
        public ChronicleReader(ContentErrorList errors, FieldReader fields)
        {
            _errors = errors;
            _fields = fields;
        }

        /// <summary>Reads the decorations, in file order; an empty list when the content has none.</summary>
        public List<DecorationDefinition> ReadDecorations(List<DecorationData?>? data) =>
            _fields.ReadList(data, "decorations", false, decoration => decoration.Id, ReadDecoration);

        /// <summary>Reads the chapters, in file order; an empty list for content without a Chronicle.</summary>
        public List<ChapterDefinition> ReadChapters(List<ChapterData?>? data) =>
            _fields.ReadList(data, "chapters", false, chapter => chapter.Number?.ToString(CultureInfo.InvariantCulture), ReadChapter);

        /// <summary>Reads one decoration; null when its id is missing or malformed (reported).</summary>
        private DecorationDefinition? ReadDecoration(DecorationData data, string path)
        {
            DecorationId? id = _fields.RequireId(data.Id, path + ".id", text => new DecorationId(text));
            string name = _fields.RequireText(data.Name, path + ".name");
            return id.HasValue ? new DecorationDefinition(id.Value, name) : null;
        }

        /// <summary>Reads one chapter and its goals, in file order; a missing goal list is reported and reads as empty.</summary>
        private ChapterDefinition ReadChapter(ChapterData data, string path)
        {
            int number = _fields.RequireInt(data.Number, path + ".number");
            string name = _fields.RequireText(data.Name, path + ".name");
            List<GoalDefinition> goals = _fields.ReadList(data.Goals, path + ".goals", true, goal => goal.Id, (goal, goalPath) => ReadGoal(goal, goalPath, number));
            return new ChapterDefinition(number, name, ReadOnlyLists.From(goals), data.OpensWithCharter);
        }

        /// <summary>Reads one goal; null when its id, advisor or condition can't be read (reported).</summary>
        private GoalDefinition? ReadGoal(GoalData data, string path, int chapter)
        {
            GoalId? id = _fields.RequireId(data.Id, path + ".id", text => new GoalId(text));
            string? advisor = ReadAdvisor(data.Advisor, path + ".advisor");
            GoalCondition? condition = data.Condition is null ? Missing(path + ".condition") : ReadCondition(data.Condition, path + ".condition");
            DecorationId? decoration = data.Decoration is null ? (DecorationId?)null
                : _fields.RequireId(data.Decoration, path + ".decoration", text => new DecorationId(text));
            List<GoalCondition> conditions = _fields.ReadList(data.AdditionalConditions, path + ".additionalConditions", false,
                _ => null, ReadCondition);
            if (!id.HasValue || advisor is null || condition is null)
            {
                return null;
            }

            conditions.Insert(0, condition);
            return new GoalDefinition(id.Value, chapter, advisor, ReadOnlyLists.From(conditions), data.Coins ?? 0, decoration);
        }

        /// <summary>Reads an advisor id, which has the form of a content id; null when it is missing or malformed (reported).</summary>
        private string? ReadAdvisor(string? text, string path)
        {
            if (text is null)
            {
                _fields.Missing(path);
                return null;
            }

            if (!ContentIds.IsValid(text))
            {
                _errors.Add(ContentErrorCode.InvalidId, path, $"'{text}' is not a valid id: {ContentIds.FormatDescription}.");
                return null;
            }

            return text;
        }

        /// <summary>Reports a missing condition and returns null for it.</summary>
        private GoalCondition? Missing(string path)
        {
            _fields.Missing(path);
            return null;
        }

        /// <summary>
        /// Reads a condition by its <c>kind</c>: each kind has its own values, and a value of another kind is reported, never ignored. Null when
        /// the kind is missing or unknown or a referenced id is missing or malformed (reported); a missing number is reported and reads as 0.
        /// </summary>
        private GoalCondition? ReadCondition(GoalConditionData data, string path)
        {
            if (data.Kind is null)
            {
                _fields.Missing(path + ".kind");
                return null;
            }

            int kindIndex = System.Array.IndexOf(_kindNames, data.Kind);
            if (kindIndex < 0)
            {
                _fields.InvalidValue(path + ".kind", $"'{data.Kind}' is not a condition kind: use one of '{string.Join("', '", _kindNames)}'.");
                return null;
            }

            var kind = (GoalConditionKind)kindIndex;
            GoalCounterScope? scope = ReadScope(kind, data.Scope, path + ".scope");
            bool hasItem = kind == GoalConditionKind.Produced || kind == GoalConditionKind.SuppliesDelivered || kind == GoalConditionKind.UpkeepConsumed;
            bool hasBuilding = kind == GoalConditionKind.BuildingCount;
            bool hasLevel = kind == GoalConditionKind.BuildingCount || kind == GoalConditionKind.EveryTypeAtLevel;
            bool hasCount = kind != GoalConditionKind.TownNamed && kind != GoalConditionKind.ResearchDone && kind != GoalConditionKind.EveryTypeAtLevel;
            string reason = $"A condition of kind '{data.Kind}' has no such value.";
            _fields.Unexpected(!hasBuilding && data.Building is not null, path + ".building", reason);
            _fields.Unexpected(!hasLevel && data.MinLevel is not null, path + ".minLevel", reason);
            _fields.Unexpected(!hasCount && data.Count is not null, path + ".count", reason);
            _fields.Unexpected(!hasItem && data.Item is not null, path + ".item", reason);
            _fields.Unexpected(kind != GoalConditionKind.TilesDiscovered && data.Area is not null, path + ".area", reason);
            _fields.Unexpected(kind != GoalConditionKind.ResearchDone && data.Research is not null, path + ".research", reason);
            _fields.Unexpected(kind != GoalConditionKind.RoadTiles && data.Road is not null, path + ".road", reason);

            BuildingTypeId? building = hasBuilding && data.Building is not null
                ? _fields.RequireId(data.Building, path + ".building", text => new BuildingTypeId(text))
                : null;
            int minLevel = kind == GoalConditionKind.BuildingCount ? data.MinLevel ?? 1
                : kind == GoalConditionKind.EveryTypeAtLevel ? _fields.RequireInt(data.MinLevel, path + ".minLevel") : 0;
            long count = hasCount ? _fields.RequireLong(data.Count, path + ".count") : 1;
            ItemId? item = null;
            ResearchId? research = null;
            bool bridges = false;
            char? area = null;
            switch (kind)
            {
                case GoalConditionKind.Produced:
                case GoalConditionKind.SuppliesDelivered:
                case GoalConditionKind.UpkeepConsumed:
                    item = _fields.RequireId(data.Item, path + ".item", text => new ItemId(text));
                    if (!item.HasValue)
                    {
                        return null;
                    }

                    break;
                case GoalConditionKind.ResearchDone:
                    research = _fields.RequireId(data.Research, path + ".research", text => new ResearchId(text));
                    if (!research.HasValue)
                    {
                        return null;
                    }

                    break;
                case GoalConditionKind.RoadTiles:
                    if (data.Road is null)
                    {
                        _fields.Missing(path + ".road");
                        return null;
                    }

                    if (data.Road != _roadKindRoad && data.Road != _roadKindBridge)
                    {
                        _fields.InvalidValue(path + ".road", $"'{data.Road}' is not a road kind: use '{_roadKindRoad}' or '{_roadKindBridge}'.");
                        return null;
                    }

                    bridges = data.Road == _roadKindBridge;
                    break;
                case GoalConditionKind.TilesDiscovered:
                    if (data.Area is null)
                    {
                        _fields.Missing(path + ".area");
                        return null;
                    }

                    if (data.Area.Length != 1 || data.Area[0] < 'A' || data.Area[0] > 'Z')
                    {
                        _fields.InvalidValue(path + ".area", "The map area must be a single capital letter.");
                        return null;
                    }

                    area = data.Area[0];
                    break;
                case GoalConditionKind.BuildingCount:
                    if (data.Building is not null && !building.HasValue)
                    {
                        return null;
                    }

                    break;
            }

            return scope.HasValue ? new GoalCondition(kind, building, minLevel, count, item, research, bridges, scope.Value, area) : null;
        }

        /// <summary>Preserves the default scope and checks where an explicit counter scope can apply.</summary>
        private GoalCounterScope? ReadScope(GoalConditionKind kind, string? text, string path)
        {
            if (text is null)
            {
                return kind == GoalConditionKind.Produced ? GoalCounterScope.Chapter : GoalCounterScope.City;
            }

            bool canCountAfterCharter = kind == GoalConditionKind.OrdersFulfilled || kind == GoalConditionKind.UpkeepConsumed
                || kind == GoalConditionKind.TilesDiscovered;
            switch (text)
            {
                case "chapter" when kind == GoalConditionKind.Produced:
                    return GoalCounterScope.Chapter;
                case "city" when canCountAfterCharter || kind == GoalConditionKind.Produced || kind == GoalConditionKind.SuppliesDelivered:
                    return GoalCounterScope.City;
                case "charter" when canCountAfterCharter:
                    return GoalCounterScope.Charter;
                default:
                    _fields.InvalidValue(path, $"The counter scope '{text}' does not apply to this condition kind.");
                    return null;
            }
        }
    }
}
