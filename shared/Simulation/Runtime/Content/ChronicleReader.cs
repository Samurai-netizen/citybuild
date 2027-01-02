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
            "everyTypeAtLevel",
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
            long coins = data.Coins ?? 0;
            return id.HasValue && advisor is not null && condition is not null
                ? new GoalDefinition(id.Value, chapter, advisor, condition, coins, decoration)
                : null;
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
            bool hasBuilding = kind == GoalConditionKind.BuildingCount;
            bool hasLevel = kind == GoalConditionKind.BuildingCount || kind == GoalConditionKind.EveryTypeAtLevel;
            bool hasCount = kind != GoalConditionKind.TownNamed && kind != GoalConditionKind.ResearchDone && kind != GoalConditionKind.EveryTypeAtLevel;
            string reason = $"A condition of kind '{data.Kind}' has no such value.";
            _fields.Unexpected(!hasBuilding && data.Building is not null, path + ".building", reason);
            _fields.Unexpected(!hasLevel && data.MinLevel is not null, path + ".minLevel", reason);
            _fields.Unexpected(!hasCount && data.Count is not null, path + ".count", reason);
            _fields.Unexpected(kind != GoalConditionKind.Produced && data.Item is not null, path + ".item", reason);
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
            switch (kind)
            {
                case GoalConditionKind.Produced:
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
                case GoalConditionKind.BuildingCount:
                    if (data.Building is not null && !building.HasValue)
                    {
                        return null;
                    }

                    break;
            }

            return new GoalCondition(kind, building, minLevel, count, item, research, bridges);
        }
    }
}
