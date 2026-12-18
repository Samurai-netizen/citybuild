#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>The languages the client supports (M1-07: Russian first, English second).</summary>
    public enum Language
    {
        /// <summary>Russian (<c>ru</c>), the primary language of the game.</summary>
        Ru = 0,

        /// <summary>English (<c>en</c>).</summary>
        En = 1,
    }

    /// <summary>Converts between <see cref="Language"/> values and their two-letter ISO codes (<c>ru</c>, <c>en</c>).</summary>
    public static class LanguageCode
    {
        /// <summary>The two-letter lowercase code used in resource names and saved settings.</summary>
        public static string ToCode(Language language)
        {
            return language == Language.Ru ? "ru" : "en";
        }

        /// <summary>Parses a saved language code; returns false for null, empty or unknown values.</summary>
        public static bool TryParse(string? code, out Language language)
        {
            if (string.Equals(code, "ru", StringComparison.OrdinalIgnoreCase))
            {
                language = Language.Ru;
                return true;
            }

            if (string.Equals(code, "en", StringComparison.OrdinalIgnoreCase))
            {
                language = Language.En;
                return true;
            }

            language = Language.Ru;
            return false;
        }
    }
}
