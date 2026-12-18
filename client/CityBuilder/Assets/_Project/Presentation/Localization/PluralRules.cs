#nullable enable

using System;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>CLDR-style plural categories used by Russian and English string keys (<c>.one</c>, <c>.few</c>, <c>.many</c>).</summary>
    public enum PluralCategory
    {
        /// <summary>Singular form (e.g. 1, 21, 101 in Russian; 1 in English).</summary>
        One = 0,

        /// <summary>Paucal form (e.g. 2–4, 22–24 in Russian).</summary>
        Few = 1,

        /// <summary>Plural / default form (e.g. 0, 5–20, 25, 111 in Russian; 0, 2+ in English).</summary>
        Many = 2,
    }

    /// <summary>Selects the plural category of an integer count for a given language (M1-07).</summary>
    public static class PluralRules
    {
        /// <summary>Returns the Russian plural category for <paramref name="count"/>.</summary>
        public static PluralCategory ForRussian(long count)
        {
            throw new NotImplementedException();
        }

        /// <summary>Returns the English plural category for <paramref name="count"/>.</summary>
        public static PluralCategory ForEnglish(long count)
        {
            throw new NotImplementedException();
        }

        /// <summary>Returns the plural category for <paramref name="count"/> in <paramref name="language"/>.</summary>
        public static PluralCategory For(Language language, long count)
        {
            throw new NotImplementedException();
        }

        /// <summary>The key suffix (<c>one</c>, <c>few</c>, <c>many</c>) for a plural category.</summary>
        public static string Suffix(PluralCategory category)
        {
            throw new NotImplementedException();
        }
    }
}
