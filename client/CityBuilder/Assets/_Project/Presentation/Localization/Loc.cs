#nullable enable

using System;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Client.Presentation.Localization
{
    /// <summary>
    /// Central localization lookup for UI strings and content names (M1-07). Loads plain JSON tables from
    /// <c>Resources/Localization/</c>, formats plurals, and notifies screens via <see cref="LanguageChanged"/> so language switches
    /// take effect without a restart.
    /// </summary>
    public static class Loc
    {
        /// <summary>The default language for a new player session (Russian first, M1-07).</summary>
        public const Language DefaultGameLanguage = Language.Ru;

        /// <summary>Raised whenever the active language changes.</summary>
        public static event Action<Language>? LanguageChanged;

        /// <summary>The currently active language.</summary>
        public static Language CurrentLanguage => throw new NotImplementedException();

        /// <summary>Switches the active language, loading its string and content tables and raising <see cref="LanguageChanged"/>.</summary>
        public static void SetLanguage(Language language)
        {
            throw new NotImplementedException();
        }

        /// <summary>Installs custom tables and logger for deterministic EditMode testing.</summary>
        public static void ConfigureForTests(Language language, StringTable uiTable, StringTable contentTable, Action<string>? warnLogger = null)
        {
            throw new NotImplementedException();
        }

        /// <summary>Resets tables and missing-key log cache back to the default Resources loader.</summary>
        public static void ResetToResources(Language language = Language.En)
        {
            throw new NotImplementedException();
        }

        /// <summary>Returns the localized UI string for <paramref name="key"/>, or <paramref name="key"/> (logging once) when missing.</summary>
        public static string Get(string key)
        {
            throw new NotImplementedException();
        }

        /// <summary>Formats a localized UI string with positional arguments.</summary>
        public static string Format(string key, params object[] args)
        {
            throw new NotImplementedException();
        }

        /// <summary>Formats a pluralized UI string (<c>keyBase.one</c> / <c>.few</c> / <c>.many</c>) with <paramref name="count"/> as <c>{0}</c>.</summary>
        public static string Plural(string keyBase, long count, params object[] extraArgs)
        {
            throw new NotImplementedException();
        }

        /// <summary>Looks up a localized content name (<c>category.id</c>), falling back to <paramref name="fallback"/> when absent.</summary>
        public static string Content(string category, string id, string fallback)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for an item.</summary>
        public static string ItemName(GameContent content, ItemId id)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for a building type.</summary>
        public static string BuildingName(GameContent content, BuildingTypeId id)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for a research node.</summary>
        public static string ResearchName(GameContent content, ResearchId id)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for a decoration.</summary>
        public static string DecorationName(GameContent content, DecorationId id)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for a road level (1 = dirt path, 2 = log road).</summary>
        public static string RoadName(int level, string fallback)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for a terrain tile.</summary>
        public static string TerrainName(Terrain terrain)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for a research branch.</summary>
        public static string BranchName(string branchId)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for a merchant.</summary>
        public static string MerchantName(string merchantId, string fallback)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized title for a Chronicle chapter.</summary>
        public static string ChapterTitle(int number, string fallback)
        {
            throw new NotImplementedException();
        }

        /// <summary>Localized display name for an advisor.</summary>
        public static string AdvisorName(string advisorId)
        {
            throw new NotImplementedException();
        }

        /// <summary>Clears unused event reference warning while stubbed.</summary>
        internal static void RaiseLanguageChanged(Language language)
        {
            LanguageChanged?.Invoke(language);
        }
    }
}
