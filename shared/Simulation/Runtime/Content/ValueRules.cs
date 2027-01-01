#nullable enable
using System;
using System.Collections.Generic;

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// The rule phase's checks of single numbers: amounts in recipes, bonuses and caps, labor, durations, the grid and slots are greater than
    /// zero; amounts in costs and the starting inventory are at least zero; permille stays within 1000; M0 has exactly one research slot.
    /// </summary>
    internal static class ValueRules
    {
        /// <summary>
        /// The research slots the M0 engine supports: it holds one active research (<c>core-instructions/04-simulation-model.md</c>,
        /// section 5); more slots are a later minor mechanic.
        /// </summary>
        private const int _supportedResearchSlots = 1;

        /// <summary>The longest town name the server stores (the <c>cities.town_name</c> column, <c>06</c>; M1-06).</summary>
        private const int _mostTownNameLength = 40;

        /// <summary>A route goes somewhere and back: at least 2 stops (<c>04</c> section 19).</summary>
        private const int _leastRouteStops = 2;

        /// <summary>The API's limit on a route's stops (<c>05</c>, OD-13): the content's own limit can't be larger.</summary>
        private const int _apiRouteStops = 16;

        /// <summary>The API's limit on a stop's actions (<c>05</c>, OD-13): the content's own limit can't be larger.</summary>
        private const int _apiStopActions = 8;

        /// <summary>The most delivery lines per courier the content may allow (<c>04</c> section 14 rule 13; the snapshot's list limit).</summary>
        private const int _mostDeliveryLines = 100;

        /// <summary>The most amount presets the content may have (rule 13): the screens show them as one row of buttons.</summary>
        private const int _mostAmountPresets = 8;

        /// <summary>A share of the whole base: 100 percent.</summary>
        private const int _wholePercent = 100;

        /// <summary>Checks the numbers of the global rules, the starting stock, every building type and every research node, duplicates included.</summary>
        public static void Check(ContentDraft draft, ContentErrorList errors)
        {
            CheckRules(draft.Rules, errors);
            CheckTownName(draft.TownName, errors);
            AtLeastZero(draft.StartingCity.Purse, "startingCity.purse", errors);
            CheckAmountPresets(draft, errors);
            foreach (BuildingDefinition building in draft.Buildings)
            {
                CheckBuilding(building, errors);
            }

            foreach (ResearchDefinition node in draft.Research)
            {
                CheckResearch(node, errors);
            }
        }

        /// <summary>
        /// The grid, the slots, the minimum cycle and the base caps are greater than zero; exactly one research slot; the labor
        /// reduction limit is 0 to 1000 permille; the builder queue's length is 0 to 32767 (CR-0013).
        /// </summary>
        private static void CheckRules(GameRules rules, ContentErrorList errors)
        {
            Positive(rules.GridWidth, "rules.gridWidth", errors);
            Positive(rules.GridHeight, "rules.gridHeight", errors);
            AtMostStoredSmallValue(rules.GridWidth, "rules.gridWidth", errors);
            AtMostStoredSmallValue(rules.GridHeight, "rules.gridHeight", errors);
            Positive(rules.BuilderSlots, "rules.builderSlots", errors);
            AtLeastZero(rules.BuilderQueueLength, "rules.builderQueueLength", errors);
            AtMostStoredSmallValue(rules.BuilderQueueLength, "rules.builderQueueLength", errors);
            Positive(rules.ResearchSlots, "rules.researchSlots", errors);
            if (rules.ResearchSlots > _supportedResearchSlots)
            {
                errors.Add(
                    ContentErrorCode.ValueTooLarge,
                    "rules.researchSlots",
                    FormattableString.Invariant($"The engine holds one active research in M0, so researchSlots must be {_supportedResearchSlots}, but is {rules.ResearchSlots}."));
            }

            Positive(rules.MinCycleSeconds, "rules.minCycleSeconds", errors);
            AtLeastZero(rules.MaxLaborReductionPermille, "rules.maxLaborReductionPermille", errors);
            AtMostOneThousand(rules.MaxLaborReductionPermille, "rules.maxLaborReductionPermille", errors);
            Positive(rules.TripCarryLimit, "rules.tripCarryLimit", errors);
            InRange(rules.MaxRouteStops, _leastRouteStops, _apiRouteStops, "rules.maxRouteStops", errors);
            InRange(rules.MaxStopActions, 1, _apiStopActions, "rules.maxStopActions", errors);
            InRange(rules.MaxDeliveryLines, 1, _mostDeliveryLines, "rules.maxDeliveryLines", errors);
            AtLeastZero(rules.DemolishRefundPermille, "rules.demolishRefundPermille", errors);
            AtMostOneThousand(rules.DemolishRefundPermille, "rules.demolishRefundPermille", errors);
            AtLeastZero(rules.CancelResearchRefundPermille, "rules.cancelResearchRefundPermille", errors);
            AtMostOneThousand(rules.CancelResearchRefundPermille, "rules.cancelResearchRefundPermille", errors);
        }

        /// <summary>
        /// The town-name rules (M1-06): the shortest name at least 1 character, the longest at least the shortest and at most
        /// <see cref="_mostTownNameLength"/> (the database column), every denied word in lower case, and (when those hold) the default name passes the rules.
        /// </summary>
        private static void CheckTownName(TownNameDefinition? townName, ContentErrorList errors)
        {
            if (townName is null)
            {
                return;
            }

            int errorsBefore = errors.Count;
            Positive(townName.MinLength, "townName.minLength", errors);
            if (townName.MaxLength < townName.MinLength || townName.MaxLength > _mostTownNameLength)
            {
                errors.Add(
                    ContentErrorCode.InvalidValue,
                    "townName.maxLength",
                    FormattableString.Invariant($"Must be from minLength ({townName.MinLength}) to {_mostTownNameLength}, but is {townName.MaxLength}."));
            }

            for (int index = 0; index < townName.Deny.Count; index++)
            {
                if (!string.Equals(townName.Deny[index], townName.Deny[index].ToLowerInvariant(), StringComparison.Ordinal))
                {
                    errors.Add(
                        ContentErrorCode.InvalidValue,
                        FormattableString.Invariant($"townName.deny[{index}]"),
                        "A denied word is written in lower case: names are compared in lower case.");
                }
            }

            // The default name is checked only against rules that are themselves valid, so one mistake gives one error.
            Rules.TownNameError? defaultError = errors.Count == errorsBefore ? Rules.TownNameRules.Check(townName, townName.DefaultName) : null;
            if (defaultError.HasValue)
            {
                errors.Add(
                    ContentErrorCode.InvalidValue,
                    "townName.defaultName",
                    FormattableString.Invariant($"The default name breaks the town-name rules: {defaultError.Value}."));
            }
        }

        /// <summary>
        /// Rule 13: 1 to <see cref="_mostAmountPresets"/> presets, each a share of 1 to 100 percent (duplicate ids are the reference rules').
        /// </summary>
        private static void CheckAmountPresets(ContentDraft draft, ContentErrorList errors)
        {
            if (draft.AmountPresets.Count < 1 || draft.AmountPresets.Count > _mostAmountPresets)
            {
                errors.Add(
                    ContentErrorCode.InvalidAmountPresets,
                    "amountPresets",
                    FormattableString.Invariant($"The content has 1 to {_mostAmountPresets} amount presets, but has {draft.AmountPresets.Count}."));
            }

            foreach (AmountPresetDefinition preset in draft.AmountPresets)
            {
                string path = ContentPaths.AmountPreset(preset) + ".percent";
                Positive(preset.Percent, path, errors);
                if (preset.Percent > _wholePercent)
                {
                    errors.Add(ContentErrorCode.ValueTooLarge, path, FormattableString.Invariant($"A share is at most {_wholePercent} percent, but is {preset.Percent}."));
                }
            }
        }

        /// <summary>Costs are at least zero; build and upgrade times, recipe amounts, labor and the base max level are greater than zero.</summary>
        private static void CheckBuilding(BuildingDefinition building, ContentErrorList errors)
        {
            string path = ContentPaths.Building(building);
            if (building.ShortageSpeedPermille < 0 || building.ShortageSpeedPermille > IntegerMath.PermilleScale)
            {
                errors.Add(ContentErrorCode.InvalidValue, path + ".shortageSpeedPermille", "A building's shortage speed must be from 0 to 1000 permille.");
            }

            AtLeastZero(building.Cost, path + ".cost", errors);
            Positive(building.BuildSeconds, path + ".buildSeconds", errors);
            Positive(building.BaseMaxLevel, path + ".baseMaxLevel", errors);
            if (building.MaxPerCity.HasValue)
            {
                Positive(building.MaxPerCity.Value, path + ".maxPerCity", errors);
            }
            foreach (BuildingLevelDefinition level in building.Levels)
            {
                string levelPath = ContentPaths.Level(building, level);
                AtMostStoredSmallValue(level.MaxWorkers, levelPath + ".maxWorkers", errors);
                AtMostStoredSmallValue(level.WorkersProvided, levelPath + ".workersProvided", errors);
                Positive(level.Storage, levelPath + ".storage", errors);
                if (level.Level > 1)
                {
                    AtLeastZero(level.UpgradeCost, levelPath + ".upgradeCost", errors);
                    Positive(level.UpgradeSeconds, levelPath + ".upgradeSeconds", errors);
                }

                if (level.Recipe is not null)
                {
                    Positive(level.Recipe.Inputs, levelPath + ".recipe.inputs", errors);
                    Positive(level.Recipe.Outputs, levelPath + ".recipe.outputs", errors);
                    Positive(level.Recipe.Labor, levelPath + ".recipe.labor", errors);
                }
            }
        }

        /// <summary>
        /// The cost is at least zero, the duration greater than zero, a labor reduction and a walk bonus 1 to 1000 permille, a storage, max
        /// level or builder slot bonus greater than zero.
        /// </summary>
        private static void CheckResearch(ResearchDefinition node, ContentErrorList errors)
        {
            string path = ContentPaths.Research(node);
            AtLeastZero(node.Cost, path + ".cost", errors);
            Positive(node.DurationSeconds, path + ".durationSeconds", errors);
            for (int index = 0; index < node.Effects.Count; index++)
            {
                string effectPath = ContentPaths.Effect(node, index);
                switch (node.Effects[index])
                {
                    case LaborReductionEffect reduction:
                        Positive(reduction.Permille, effectPath + ".permille", errors);
                        AtMostOneThousand(reduction.Permille, effectPath + ".permille", errors);
                        break;
                    case StorageCapBonusEffect bonus:
                        Positive(bonus.Amount, effectPath + ".amount", errors);
                        break;
                    case WalkSpeedBonusEffect walk:
                        Positive(walk.Permille, effectPath + ".permille", errors);
                        AtMostOneThousand(walk.Permille, effectPath + ".permille", errors);
                        break;
                    case MaxLevelBonusEffect levels:
                        Positive(levels.Amount, effectPath + ".amount", errors);
                        break;
                    case BuilderSlotBonusEffect slots:
                        Positive(slots.Amount, effectPath + ".amount", errors);
                        break;
                }
            }
        }

        /// <summary>Reports a value of 0 or less (<see cref="ContentErrorCode.NotPositive"/>).</summary>
        private static void Positive(long value, string path, ContentErrorList errors)
        {
            if (value <= 0)
            {
                errors.Add(ContentErrorCode.NotPositive, path, FormattableString.Invariant($"Must be greater than 0, but is {value}."));
            }
        }

        /// <summary>Reports each amount of a list that is 0 or less; the item id is appended to the path.</summary>
        private static void Positive(IReadOnlyList<ItemQuantity> amounts, string path, ContentErrorList errors)
        {
            foreach (ItemQuantity amount in amounts)
            {
                Positive(amount.Quantity, path + "." + amount.Item.Value, errors);
            }
        }

        /// <summary>Reports a negative value (<see cref="ContentErrorCode.Negative"/>).</summary>
        private static void AtLeastZero(long value, string path, ContentErrorList errors)
        {
            if (value < 0)
            {
                errors.Add(ContentErrorCode.Negative, path, FormattableString.Invariant($"Must be 0 or more, but is {value}."));
            }
        }

        /// <summary>Reports each negative amount of a list; the item id is appended to the path.</summary>
        private static void AtLeastZero(IReadOnlyList<ItemQuantity> amounts, string path, ContentErrorList errors)
        {
            foreach (ItemQuantity amount in amounts)
            {
                AtLeastZero(amount.Quantity, path + "." + amount.Item.Value, errors);
            }
        }

        /// <summary>Reports a number below <paramref name="least"/> (<see cref="ContentErrorCode.ValueTooSmall"/>, or not positive below 1) or above <paramref name="most"/>.</summary>
        private static void InRange(int value, int least, int most, string path, ContentErrorList errors)
        {
            if (value < 1)
            {
                Positive(value, path, errors);
            }
            else if (value < least)
            {
                errors.Add(ContentErrorCode.ValueTooSmall, path, FormattableString.Invariant($"Must be at least {least}, but is {value}."));
            }
            else if (value > most)
            {
                errors.Add(ContentErrorCode.ValueTooLarge, path, FormattableString.Invariant($"Must be at most {most}, but is {value}."));
            }
        }

        /// <summary>Reports <see cref="ContentErrorCode.ValueTooLarge"/> for a value above <see cref="GameContentFactory.MaxStoredSmallValue"/>.</summary>
        private static void AtMostStoredSmallValue(int value, string path, ContentErrorList errors)
        {
            if (value > GameContentFactory.MaxStoredSmallValue)
            {
                errors.Add(
                    ContentErrorCode.ValueTooLarge,
                    path,
                    FormattableString.Invariant($"Must be at most {GameContentFactory.MaxStoredSmallValue}, but is {value}."));
            }
        }

        /// <summary>Reports a permille above 1000, which would remove more than all of the labor (<see cref="ContentErrorCode.ValueTooLarge"/>).</summary>
        private static void AtMostOneThousand(int permille, string path, ContentErrorList errors)
        {
            if (permille > IntegerMath.PermilleScale)
            {
                errors.Add(
                    ContentErrorCode.ValueTooLarge,
                    path,
                    FormattableString.Invariant($"A reduction is at most {IntegerMath.PermilleScale} permille (all of the labor), but is {permille}."));
            }
        }
    }
}
