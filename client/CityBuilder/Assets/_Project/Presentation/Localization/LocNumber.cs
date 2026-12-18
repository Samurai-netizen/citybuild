#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>
    /// Formats integers and fixed-decimal numbers according to the active <see cref="Language"/> without depending on the OS culture (M1-07).
    /// </summary>
    public static class LocNumber
    {
        /// <summary>Formats an integer for the current language (e.g. non-breaking space grouping in Russian, comma in English for 10 000+).</summary>
        public static string FormatInt(long value)
        {
            throw new NotImplementedException();
        }

        /// <summary>Formats an integer for a specific <paramref name="language"/>.</summary>
        public static string FormatInt(long value, Language language)
        {
            throw new NotImplementedException();
        }

        /// <summary>The decimal separator for <paramref name="language"/> (<c>,</c> in Russian, <c>.</c> in English).</summary>
        public static string DecimalSeparator(Language language)
        {
            throw new NotImplementedException();
        }
    }
}
