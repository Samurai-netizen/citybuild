#nullable enable
using System.Globalization;
using System.Linq;

namespace CityBuilder.Simulation.Content
{
    /// <summary>Checks that a founding camp can open an empty city and that its cottage limits cover every upgrade.</summary>
    internal static class FoundingRules
    {
        /// <summary>Validates an opted-in definition while allowing old content to omit it.</summary>
        public static void Check(ContentDraft draft, ContentErrorList errors)
        {
            FoundingDefinition? founding = draft.Founding;
            if (founding is null)
            {
                return;
            }

            if (founding.Founders < 1 || founding.Founders > GameContentFactory.MaxStoredSmallValue)
            {
                errors.Add(ContentErrorCode.InvalidValue, "founding.founders", "The founder count must be a positive worker count.");
            }

            CheckHall(draft, founding, errors);
            if (!draft.BuildingsById.TryGetValue(founding.Cottage, out BuildingDefinition cottage))
            {
                errors.Add(ContentErrorCode.UnknownReference, "founding.cottage", "The founding rules name an unknown cottage.");
            }
            else if (cottage.Kind != BuildingKind.House)
            {
                errors.Add(ContentErrorCode.InvalidValue, "founding.cottage", "The designated cottage must provide housing.");
            }

            int previous = 1;
            for (int index = 0; index < founding.CottageLimits.Count; index++)
            {
                int limit = founding.CottageLimits[index];
                if (limit < previous || limit > GameContentFactory.MaxStoredSmallValue)
                {
                    string path = "founding.cottageLimits[" + index.ToString(CultureInfo.InvariantCulture) + "]";
                    errors.Add(ContentErrorCode.InvalidValue, path, "Cottage limits must be positive, bounded and nondecreasing.");
                }

                previous = limit;
            }
        }

        /// <summary>Checks that the first building fits the starting era and that its levels match the cottage limit table.</summary>
        private static void CheckHall(ContentDraft draft, FoundingDefinition founding, ContentErrorList errors)
        {
            if (!draft.BuildingsById.TryGetValue(founding.Hall, out BuildingDefinition hall))
            {
                errors.Add(ContentErrorCode.UnknownReference, "founding.hall", "The founding rules name an unknown hall.");
                return;
            }

            if (hall.Kind != BuildingKind.Warehouse || hall.Site != BuildingSite.Any || !hall.IsAvailableAtStart
                || hall.Era != draft.StartingCity.Era || hall.MaxPerCity != 1 || hall.Demolishable || hall.Cost.Any(cost => cost.Quantity > 0))
            {
                errors.Add(ContentErrorCode.InvalidValue, "founding.hall",
                    "The founding hall must be a free, unique, permanent warehouse available in the starting era on any building tile.");
            }

            if (hall.MaxLevel != founding.CottageLimits.Count)
            {
                errors.Add(ContentErrorCode.InvalidValue, "founding.cottageLimits", "Provide exactly one cottage limit per hall level.");
            }
        }
    }
}
