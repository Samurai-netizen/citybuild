#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// Content rule 17 (<c>04</c> section 14, M1-04): the Chronicle's chapters are numbered 1..n, each has goals, every goal and decoration
    /// id is unique, every reference exists, every number is in range, and something in the content can satisfy every goal. A goal counting
    /// fulfilled orders or caravans needs merchant orders in the content (M1-05; owner, 2026-12-01). A town name is not checked yet: M1-06
    /// adds what satisfies it, and its check (owner, M1-04 decision 7).
    /// </summary>
    internal static class ChronicleRules
    {
        /// <summary>Reports every rule 17 error of the draft.</summary>
        public static void Check(ContentDraft draft, UpkeepDefinition? upkeep, ContentErrorList errors)
        {
            CheckDecorations(draft, errors);
            CheckNumbering(draft, errors);
            var seen = new HashSet<GoalId>();
            foreach (ChapterDefinition chapter in draft.Chapters)
            {
                string chapterPath = ChapterPath(chapter.Number);
                CheckCharterChapter(draft, chapter, chapterPath, errors);
                if (chapter.Goals.Count == 0)
                {
                    errors.Add(ContentErrorCode.ValueTooSmall, chapterPath + ".goals", "A chapter needs at least one goal.");
                }

                foreach (GoalDefinition goal in chapter.Goals)
                {
                    string path = chapterPath + ".goals[" + goal.Id.Value + "]";
                    if (!seen.Add(goal.Id))
                    {
                        errors.Add(ContentErrorCode.DuplicateId, path, $"Another goal has the id '{goal.Id}'.");
                        continue;
                    }

                    CheckReward(draft, goal, path, errors);
                    for (int index = 0; index < goal.Conditions.Count; index++)
                    {
                        string conditionPath = index == 0 ? path + ".condition"
                            : path + ".additionalConditions[#" + (index - 1).ToString(CultureInfo.InvariantCulture) + "]";
                        CheckCondition(draft, upkeep, chapter, goal.Conditions[index], conditionPath, errors);
                    }
                }
            }
        }

        /// <summary>Only the final chapter can opt into a Charter milestone reachable in a founding city.</summary>
        private static void CheckCharterChapter(ContentDraft draft, ChapterDefinition chapter, string path, ContentErrorList errors)
        {
            if (!chapter.OpensWithCharter)
            {
                return;
            }

            if (chapter.Number < 2 || chapter.Number != draft.Chapters.Count)
            {
                errors.Add(ContentErrorCode.InvalidValue, path + ".opensWithCharter", "The Charter chapter must follow all regular chapters.");
            }
            else if (draft.Founding is null || !draft.Research.Any(node =>
                node.Era == draft.StartingCity.Era && node.Effects.Any(effect => effect is GrantCharterEffect)))
            {
                errors.Add(ContentErrorCode.GoalUnreachable, path + ".opensWithCharter", "The Charter chapter needs founding rules and a Charter in the starting era.");
            }
        }

        /// <summary>The path of a chapter in error messages, named by its number.</summary>
        private static string ChapterPath(int number) => "chapters[" + number.ToString(CultureInfo.InvariantCulture) + "]";

        /// <summary>Every decoration id once.</summary>
        private static void CheckDecorations(ContentDraft draft, ContentErrorList errors)
        {
            var seen = new HashSet<DecorationId>();
            foreach (DecorationDefinition decoration in draft.Decorations)
            {
                if (!seen.Add(decoration.Id))
                {
                    errors.Add(ContentErrorCode.DuplicateId, "decorations[" + decoration.Id.Value + "]", $"Another decoration has the id '{decoration.Id}'.");
                }
            }
        }

        /// <summary>The chapter numbers, sorted, are exactly 1..n: the first that isn't is reported.</summary>
        private static void CheckNumbering(ContentDraft draft, ContentErrorList errors)
        {
            var numbers = new List<int>(draft.Chapters.Count);
            foreach (ChapterDefinition chapter in draft.Chapters)
            {
                numbers.Add(chapter.Number);
            }

            numbers.Sort();
            for (int index = 0; index < numbers.Count; index++)
            {
                if (numbers[index] != index + 1)
                {
                    errors.Add(
                        ContentErrorCode.ChaptersNotContiguous,
                        ChapterPath(numbers[index]),
                        FormattableString.Invariant($"Chapters are numbered 1, 2, … without gaps or repeats; expected {index + 1} here."));
                    return;
                }
            }
        }

        /// <summary>The coins are 0..<see cref="GameContentFactory.MaxQuantity"/> and a decoration exists.</summary>
        private static void CheckReward(ContentDraft draft, GoalDefinition goal, string path, ContentErrorList errors)
        {
            if (goal.Coins < 0)
            {
                errors.Add(ContentErrorCode.Negative, path + ".coins", FormattableString.Invariant($"Must not be below 0, but is {goal.Coins}."));
            }
            else if (goal.Coins > GameContentFactory.MaxQuantity)
            {
                errors.Add(ContentErrorCode.ValueTooLarge, path + ".coins", FormattableString.Invariant($"Must be at most {GameContentFactory.MaxQuantity}."));
            }

            if (goal.Decoration.HasValue && !ContainsDecoration(draft, goal.Decoration.Value))
            {
                errors.Add(ContentErrorCode.UnknownReference, path + ".decoration", $"No decoration has the id '{goal.Decoration.Value}'.");
            }
        }

        /// <summary>Whether the draft has a decoration with the id.</summary>
        private static bool ContainsDecoration(ContentDraft draft, DecorationId id)
        {
            foreach (DecorationDefinition decoration in draft.Decorations)
            {
                if (decoration.Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A condition's numbers are in range, its references exist, and the content can satisfy it.</summary>
        private static void CheckCondition(ContentDraft draft, UpkeepDefinition? upkeep, ChapterDefinition chapter,
            GoalCondition condition, string path, ContentErrorList errors)
        {
            if ((condition.Scope == GoalCounterScope.Charter && !chapter.OpensWithCharter)
                || (condition.Scope == GoalCounterScope.Chapter && chapter.OpensWithCharter))
            {
                errors.Add(ContentErrorCode.InvalidValue, path + ".scope", "A Charter counter needs the Charter chapter, and a chapter counter needs a regular chapter.");
            }

            if (condition.Count < 1)
            {
                errors.Add(ContentErrorCode.NotPositive, path + ".count", FormattableString.Invariant($"Must be above 0, but is {condition.Count}."));
                return;
            }

            if (condition.Count > GameContentFactory.MaxQuantity)
            {
                errors.Add(ContentErrorCode.ValueTooLarge, path + ".count", FormattableString.Invariant($"Must be at most {GameContentFactory.MaxQuantity}."));
                return;
            }

            bool usesLevel = condition.Kind == GoalConditionKind.BuildingCount || condition.Kind == GoalConditionKind.EveryTypeAtLevel;
            if (usesLevel && condition.MinLevel < 1)
            {
                errors.Add(ContentErrorCode.NotPositive, path + ".minLevel", FormattableString.Invariant($"Must be above 0, but is {condition.MinLevel}."));
                return;
            }

            switch (condition.Kind)
            {
                case GoalConditionKind.BuildingCount:
                    CheckBuildingCount(draft, condition, path, errors);
                    break;
                case GoalConditionKind.EveryTypeAtLevel:
                    if (!AnyTypeReaches(draft, condition.MinLevel))
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path + ".minLevel", FormattableString.Invariant($"No building type has level {condition.MinLevel}."));
                    }

                    break;
                case GoalConditionKind.Produced:
                    ItemId item = condition.Item!.Value;
                    if (!draft.ItemsById.ContainsKey(item))
                    {
                        errors.Add(ContentErrorCode.UnknownReference, path + ".item", $"No item has the id '{item}'.");
                    }
                    else if (!IsRecipeOutput(draft, item))
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path + ".item", $"No recipe makes '{item}'.");
                    }

                    break;
                case GoalConditionKind.SuppliesDelivered:
                case GoalConditionKind.UpkeepConsumed:
                    if (upkeep is null || (condition.Item != upkeep.Timber && condition.Item != upkeep.Bread))
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path + ".item", "The item must be one of the catalog's pantry supply goods.");
                    }

                    break;
                case GoalConditionKind.TilesDiscovered:
                    // The shape pass supplies an area for every discovery condition.
                    int surveyable = draft.Map?.SurveyableTilesIn(condition.Area!.Value) ?? 0;
                    if (surveyable == 0)
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path + ".area", "The area must contain surveyable land outside the starting area.");
                    }
                    else if (condition.Scope == GoalCounterScope.City && condition.Count > surveyable)
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path + ".count", "The area has fewer surveyable tiles than the condition asks for.");
                    }

                    break;
                case GoalConditionKind.ResearchDone:
                    if (!draft.ResearchById.ContainsKey(condition.Research!.Value))
                    {
                        errors.Add(ContentErrorCode.UnknownReference, path + ".research", $"No research node has the id '{condition.Research.Value}'.");
                    }

                    break;
                case GoalConditionKind.RoadTiles:
                    if (condition.Bridges && draft.Bridge is null)
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path + ".road", "The content has no bridge.");
                    }

                    break;
                case GoalConditionKind.OrdersFulfilled:
                case GoalConditionKind.CaravansFulfilled:
                    if (draft.Orders is null)
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path, "The content has no merchant orders, so none is ever fulfilled.");
                    }

                    break;
                case GoalConditionKind.TownNamed:
                    if (draft.TownName is null)
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path, "The content has no townName rules, so no town can be named (M1-06).");
                    }

                    break;
                case GoalConditionKind.RoutesSet:
                    if (!HasCourierStation(draft))
                    {
                        errors.Add(ContentErrorCode.GoalUnreachable, path, "No building type is a courier station, so no route can be set.");
                    }

                    break;
            }
        }

        /// <summary>The type exists, can reach the level and can stand that many times; without a type, some type can reach the level.</summary>
        private static void CheckBuildingCount(ContentDraft draft, GoalCondition condition, string path, ContentErrorList errors)
        {
            if (!condition.Building.HasValue)
            {
                if (!AnyTypeReaches(draft, condition.MinLevel))
                {
                    errors.Add(ContentErrorCode.GoalUnreachable, path + ".minLevel", FormattableString.Invariant($"No building type has level {condition.MinLevel}."));
                }

                return;
            }

            if (!draft.BuildingsById.TryGetValue(condition.Building.Value, out BuildingDefinition? type))
            {
                errors.Add(ContentErrorCode.UnknownReference, path + ".building", $"No building type has the id '{condition.Building.Value}'.");
            }
            else if (condition.MinLevel > type.MaxLevel)
            {
                errors.Add(ContentErrorCode.GoalUnreachable, path + ".minLevel", FormattableString.Invariant($"'{type.Id}' has only {type.MaxLevel} levels."));
            }
            else if (type.MaxPerCity.HasValue && condition.Count > type.MaxPerCity.Value)
            {
                errors.Add(ContentErrorCode.GoalUnreachable, path + ".count", FormattableString.Invariant($"A city has at most {type.MaxPerCity.Value} of '{type.Id}'."));
            }
        }

        /// <summary>Whether some building type has the level.</summary>
        private static bool AnyTypeReaches(ContentDraft draft, int level)
        {
            foreach (BuildingDefinition type in draft.Buildings)
            {
                if (type.MaxLevel >= level)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether some level of some building type has a recipe with the item as an output.</summary>
        private static bool IsRecipeOutput(ContentDraft draft, ItemId item)
        {
            foreach (BuildingDefinition type in draft.Buildings)
            {
                foreach (BuildingLevelDefinition level in type.Levels)
                {
                    if (level.Recipe is null)
                    {
                        continue;
                    }

                    foreach (ItemQuantity output in level.Recipe.Outputs)
                    {
                        if (output.Item == item)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>Whether some building type is a courier station.</summary>
        private static bool HasCourierStation(ContentDraft draft)
        {
            foreach (BuildingDefinition type in draft.Buildings)
            {
                if (type.Kind == BuildingKind.CourierStation)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
