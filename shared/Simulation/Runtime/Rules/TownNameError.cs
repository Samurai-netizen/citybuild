#nullable enable

namespace CityBuilder.Simulation.Rules
{
    /// <summary>Why a town name is refused (M1-06, <see cref="TownNameRules.Check(Content.GameContent, string)"/>); the server refuses each before the lock as <c>INVALID_ARGUMENT</c>, the reason in the detail.</summary>
    public enum TownNameError
    {
        /// <summary>Fewer characters than the content's <c>townName.minLength</c>.</summary>
        TooShort,

        /// <summary>More characters than the content's <c>townName.maxLength</c>.</summary>
        TooLong,

        /// <summary>
        /// A character other than a letter, a digit, a space, a hyphen or an apostrophe; or a space, hyphen or apostrophe first or last; or two
        /// spaces in a row.
        /// </summary>
        InvalidCharacter,

        /// <summary>The name contains a word of the content's deny list, in any case.</summary>
        Denied,

        /// <summary>The content has no town-name rules: no town can be named.</summary>
        Unavailable,
    }
}
