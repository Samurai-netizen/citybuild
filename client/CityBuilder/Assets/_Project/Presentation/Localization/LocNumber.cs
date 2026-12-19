#nullable enable

using System.Globalization;
using System.Text;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>
    /// Formats integers and fixed-decimal numbers according to the active <see cref="Language"/> without depending on the OS culture (M1-07).
    /// </summary>
    public static class LocNumber
    {
        /// <summary>Non-breaking space used as thousands separator in Russian.</summary>
        private const string RussianGroupSeparator = "\u00A0";

        /// <summary>Comma used as thousands separator in English.</summary>
        private const string EnglishGroupSeparator = ",";

        /// <summary>Formats an integer for the current language.</summary>
        public static string FormatInt(long value)
        {
            return FormatInt(value, Loc.CurrentLanguage);
        }

        /// <summary>Formats an integer for a specific <paramref name="language"/> with thousands grouping.</summary>
        public static string FormatInt(long value, Language language)
        {
            bool negative = value < 0;
            string digits = (negative ? -value : value).ToString(CultureInfo.InvariantCulture);
            if (digits.Length <= 3)
            {
                return negative ? "−" + digits : digits;
            }

            string sep = language == Language.Ru ? RussianGroupSeparator : EnglishGroupSeparator;
            var sb = new StringBuilder(digits.Length + digits.Length / 3 + 1);
            if (negative)
            {
                sb.Append('−');
            }

            int firstGroup = digits.Length % 3;
            if (firstGroup == 0)
            {
                firstGroup = 3;
            }

            sb.Append(digits, 0, firstGroup);
            for (int i = firstGroup; i < digits.Length; i += 3)
            {
                sb.Append(sep);
                sb.Append(digits, i, 3);
            }

            return sb.ToString();
        }

        /// <summary>The decimal separator for <paramref name="language"/> (<c>,</c> in Russian, <c>.</c> in English).</summary>
        public static string DecimalSeparator(Language language)
        {
            return language == Language.Ru ? "," : ".";
        }
    }
}
