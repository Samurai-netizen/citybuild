#nullable enable
using System;
using System.Collections.Generic;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Content
{
    /// <summary>Validates crew limits and builds exact work rates through the highest limit obtainable from research.</summary>
    internal static class ConstructionCrewRules
    {
        /// <summary>The greatest scale at which any supported construction duration still fits in signed work units.</summary>
        private const long _maxWorkScale = long.MaxValue / GameContentFactory.MaxQuantity;

        /// <summary>Builds a validated crew definition when opted in and checks that research uses the matching builder effect.</summary>
        public static ConstructionCrewDefinition? Check(
            ConstructionCrewData? data, IReadOnlyList<ResearchDefinition> research, ContentErrorList errors)
        {
            int before = errors.Count;
            long bonuses = CheckBonuses(research, data is not null, errors);
            if (data is null)
            {
                return null;
            }

            var fields = new FieldReader(errors);
            int baseLimit = fields.RequireInt(data.BaseLimit, "constructionCrews.baseLimit");
            long scale = fields.RequireLong(data.WorkUnitsPerWorkerSecond, "constructionCrews.workUnitsPerWorkerSecond");
            int numerator = fields.RequireInt(data.ContributionNumerator, "constructionCrews.contributionNumerator");
            int denominator = fields.RequireInt(data.ContributionDenominator, "constructionCrews.contributionDenominator");
            int shortage = fields.RequireInt(data.ShortageSpeedPermille, "constructionCrews.shortageSpeedPermille");
            if (errors.Count != before)
            {
                return null;
            }

            long maxLimit = checked(baseLimit + bonuses);
            if (baseLimit < 1 || maxLimit > GameContentFactory.MaxStoredSmallValue)
            {
                fields.InvalidValue("constructionCrews.baseLimit", "The base and fully researched crew limits must be positive worker counts.");
            }

            if (scale < 1 || scale > _maxWorkScale)
            {
                fields.InvalidValue("constructionCrews.workUnitsPerWorkerSecond", "Scaled construction labor must fit in a signed 64-bit integer.");
            }

            if (denominator < 1)
            {
                fields.InvalidValue("constructionCrews.contributionDenominator", "The contribution denominator must be positive.");
            }
            else if (numerator < 1 || numerator > denominator)
            {
                fields.InvalidValue("constructionCrews.contributionNumerator", "The contribution multiplier must be positive and at most one.");
            }

            if (shortage < 1 || shortage > IntegerMath.PermilleScale)
            {
                fields.InvalidValue("constructionCrews.shortageSpeedPermille", "Construction must retain positive speed of at most 1000 permille.");
            }

            return errors.Count == before ? BuildRates(baseLimit, (int)maxLimit, scale, numerator, denominator, shortage, fields) : null;
        }

        /// <summary>Checks builder effects and sums crew bonuses, capping at the first unrepresentable worker count.</summary>
        private static long CheckBonuses(IReadOnlyList<ResearchDefinition> research, bool hasCrews, ContentErrorList errors)
        {
            const long aboveWorkerLimit = GameContentFactory.MaxStoredSmallValue + 1L;
            long bonuses = 0;
            foreach (ResearchDefinition node in research)
            {
                for (int index = 0; index < node.Effects.Count; index++)
                {
                    ResearchEffect effect = node.Effects[index];
                    if (effect is ConstructionCrewLimitBonusEffect bonus)
                    {
                        if (!hasCrews)
                        {
                            errors.Add(ContentErrorCode.InvalidEffectTarget, ContentPaths.Effect(node, index) + ".type",
                                "A construction crew limit bonus requires constructionCrews.");
                        }
                        else if (bonus.Amount <= 0)
                        {
                            errors.Add(ContentErrorCode.NotPositive, ContentPaths.Effect(node, index) + ".amount",
                                "The crew limit bonus must be positive.");
                        }
                        else
                        {
                            bonuses = Math.Min(aboveWorkerLimit, checked(bonuses + bonus.Amount));
                        }
                    }
                    else if (hasCrews && effect is BuilderSlotBonusEffect)
                    {
                        errors.Add(ContentErrorCode.InvalidEffectTarget, ContentPaths.Effect(node, index) + ".type",
                            "A crew-based catalog uses crew limit bonuses for construction capacity.");
                    }
                }
            }

            return bonuses;
        }

        /// <summary>Builds work rates once and rejects any contribution or shortage speed that would lose a fraction.</summary>
        private static ConstructionCrewDefinition? BuildRates(
            int baseLimit, int maxLimit, long scale, int numerator, int denominator, int shortage, FieldReader fields)
        {
            var fullRates = new long[maxLimit + 1];
            var shortageRates = new long[maxLimit + 1];
            long contribution = scale;
            for (int workers = 1; workers <= maxLimit; workers++)
            {
                if (workers > 1)
                {
                    contribution = Math.DivRem(checked(contribution * numerator), denominator, out long contributionRemainder);
                    if (contributionRemainder != 0)
                    {
                        fields.InvalidValue("constructionCrews.workUnitsPerWorkerSecond", "Every builder contribution must be exact in work units.");
                        return null;
                    }
                }

                long rate = checked(fullRates[workers - 1] + contribution);
                fullRates[workers] = rate;
                shortageRates[workers] = Math.DivRem(checked(rate * shortage), IntegerMath.PermilleScale, out long shortageRemainder);
                if (shortageRemainder != 0)
                {
                    fields.InvalidValue("constructionCrews.shortageSpeedPermille", "Every crew's shortage rate must be exact in work units.");
                    return null;
                }
            }

            return new ConstructionCrewDefinition(baseLimit, scale, fullRates, shortageRates);
        }
    }
}
