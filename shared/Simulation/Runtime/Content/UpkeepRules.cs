#nullable enable
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Simulation.Content.Data;

namespace CityBuilder.Simulation.Content
{
    /// <summary>Reads optional upkeep and checks that its hall, two goods and rates form a usable pantry.</summary>
    internal static class UpkeepRules
    {
        /// <summary>Returns validated rules, or null when the catalog omits upkeep or reports an error.</summary>
        internal static UpkeepDefinition? Check(UpkeepData? data, ContentDraft draft, ContentErrorList errors)
        {
            if (data is null)
            {
                return null;
            }

            int before = errors.Count;
            var fields = new FieldReader(errors);
            ItemId? timber = ReadGood(fields, draft, data.Timber, "upkeep.timber", errors);
            ItemId? bread = ReadGood(fields, draft, data.Bread, "upkeep.bread", errors);
            if (timber.HasValue && timber == bread)
            {
                fields.InvalidValue("upkeep.bread", "Bread and timber must be different goods.");
            }

            long timberSeconds = fields.RequireLong(data.TimberResidentSeconds, "upkeep.timberResidentSeconds");
            long breadSeconds = fields.RequireLong(data.BreadResidentSeconds, "upkeep.breadResidentSeconds");
            int selfFed = fields.RequireInt(data.CottageSelfFedResidents, "upkeep.cottageSelfFedResidents");
            long grace = fields.RequireLong(data.FoundingGraceSeconds, "upkeep.foundingGraceSeconds");
            if (data.TimberResidentSeconds.HasValue && timberSeconds <= 0)
            {
                fields.InvalidValue("upkeep.timberResidentSeconds", "Coverage must be a positive number of resident-seconds.");
            }

            if (data.BreadResidentSeconds.HasValue && breadSeconds <= 0)
            {
                fields.InvalidValue("upkeep.breadResidentSeconds", "Coverage must be a positive number of resident-seconds.");
            }

            if (selfFed < 0 || selfFed > GameContentFactory.MaxStoredSmallValue)
            {
                fields.InvalidValue("upkeep.cottageSelfFedResidents", "The household allowance must be a bounded, nonnegative resident count.");
            }

            if (grace < 0)
            {
                fields.InvalidValue("upkeep.foundingGraceSeconds", "The founding allowance cannot be negative.");
            }

            if (draft.Founding is null)
            {
                fields.InvalidValue("upkeep", "Upkeep needs a founding hall and cottage definition.");
            }

            List<long> capacities = ReadCapacities(data.HallCapacities, draft.Founding?.CottageLimits.Count, fields);
            return errors.Count == before && timber.HasValue && bread.HasValue
                ? new UpkeepDefinition(timber.Value, bread.Value, timberSeconds, breadSeconds, selfFed, grace, capacities)
                : null;
        }

        /// <summary>Reads one required supply identifier. Only a defined, noncurrency good can go into the pantry.</summary>
        private static ItemId? ReadGood(FieldReader fields, ContentDraft draft, string? value, string path, ContentErrorList errors)
        {
            ItemId? id = fields.RequireId(value, path, text => new ItemId(text));
            if (id.HasValue)
            {
                if (!draft.ItemsById.TryGetValue(id.Value, out ItemDefinition item))
                {
                    errors.Add(ContentErrorCode.UnknownReference, path, "The pantry names an unknown good.");
                }
                else if (item.IsCurrency)
                {
                    fields.InvalidValue(path, "The pantry cannot hold the currency.");
                }
            }

            return id;
        }

        /// <summary>Checks that the graded pantry capacity is positive and can never fall after a hall upgrade.</summary>
        private static List<long> ReadCapacities(List<long?>? data, int? hallLevels, FieldReader fields)
        {
            const string capacitiesPath = "upkeep.hallCapacities";
            var capacities = new List<long>();
            if (data is null)
            {
                fields.Missing(capacitiesPath);
                return capacities;
            }

            if (hallLevels.HasValue && data.Count != hallLevels.Value)
            {
                fields.InvalidValue(capacitiesPath, "Provide one pantry capacity per hall level.");
            }

            long previous = 1;
            for (int index = 0; index < data.Count; index++)
            {
                string path = capacitiesPath + "[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                long capacity = fields.RequireLong(data[index], path);
                if (data[index].HasValue && (capacity < 1 || capacity < previous))
                {
                    fields.InvalidValue(path, "Pantry capacities must be positive and nondecreasing.");
                }

                capacities.Add(capacity);
                previous = capacity;
            }

            return capacities;
        }
    }
}
