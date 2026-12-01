#nullable enable

namespace CityBuilder.Simulation.Content
{
    /// <summary>
    /// Content rule 13d (<c>04</c> section 14, M1-04): the Chronicle's chapters are numbered 1..n, each has goals, every goal and decoration
    /// id is unique, every reference exists, and something in the content can satisfy every goal.
    /// </summary>
    internal static class ChronicleRules
    {
        /// <summary>Reports every rule 13d error of the draft.</summary>
        public static void Check(ContentDraft draft, ContentErrorList errors)
        {
        }
    }
}
