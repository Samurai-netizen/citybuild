#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using CityBuilder.Client.Core;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using UnityEngine;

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

        /// <summary>The active language (defaults to English in isolated tests until GameRoot or a test sets Russian).</summary>
        private static Language _currentLanguage = Language.En;

        /// <summary>Whether tables have been loaded for <see cref="_currentLanguage"/>.</summary>
        private static bool _loaded;

        /// <summary>Current UI string table.</summary>
        private static StringTable _uiTable = StringTable.Empty;

        /// <summary>Current content name table.</summary>
        private static StringTable _contentTable = StringTable.Empty;

        /// <summary>Keys already warned about so an unknown key logs only once.</summary>
        private static readonly HashSet<string> LoggedMissingKeys = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Logger invoked once per missing key (overridable in tests).</summary>
        private static Action<string> _warnLogger = DefaultWarn;

        /// <summary>The currently active language.</summary>
        public static Language CurrentLanguage => _currentLanguage;

        /// <summary>Switches the active language, loading its string and content tables and raising <see cref="LanguageChanged"/>.</summary>
        public static void SetLanguage(Language language)
        {
            bool changed = !_loaded || _currentLanguage != language;
            _currentLanguage = language;
            LoadFromResources(language);
            _loaded = true;
            if (changed)
            {
                LanguageChanged?.Invoke(language);
            }
        }

        /// <summary>Installs custom tables and logger for deterministic EditMode testing.</summary>
        public static void ConfigureForTests(Language language, StringTable uiTable, StringTable contentTable, Action<string>? warnLogger = null)
        {
            _currentLanguage = language;
            _uiTable = uiTable ?? StringTable.Empty;
            _contentTable = contentTable ?? StringTable.Empty;
            _warnLogger = warnLogger ?? DefaultWarn;
            LoggedMissingKeys.Clear();
            _loaded = true;
        }

        /// <summary>Resets tables and missing-key log cache back to the default Resources loader.</summary>
        public static void ResetToResources(Language language = Language.En)
        {
            _warnLogger = DefaultWarn;
            LoggedMissingKeys.Clear();
            _currentLanguage = language;
            LoadFromResources(language);
            _loaded = true;
        }

        /// <summary>Returns the localized UI string for <paramref name="key"/>, or <paramref name="key"/> (logging once) when missing.</summary>
        public static string Get(string key)
        {
            EnsureLoaded();
            if (_uiTable.TryGet(key, out string value))
            {
                return value;
            }

            WarnMissingOnce(key);
            return key;
        }

        /// <summary>Returns true if <paramref name="key"/> exists in the current UI string table.</summary>
        public static bool TryGet(string key, out string value)
        {
            EnsureLoaded();
            return _uiTable.TryGet(key, out value);
        }

        /// <summary>Formats a localized UI string with positional arguments.</summary>
        public static string Format(string key, params object[] args)
        {
            EnsureLoaded();
            if (!_uiTable.TryGet(key, out string template))
            {
                WarnMissingOnce(key);
                return key;
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, args);
            }
            catch (FormatException)
            {
                WarnMissingOnce(key + "#format");
                return template;
            }
        }

        /// <summary>Formats a pluralized UI string (<c>keyBase.one</c> / <c>.few</c> / <c>.many</c>) with <paramref name="count"/> as <c>{0}</c>.</summary>
        public static string Plural(string keyBase, long count, params object[] extraArgs)
        {
            EnsureLoaded();
            PluralCategory category = PluralRules.For(_currentLanguage, count);
            string key = keyBase + "." + PluralRules.Suffix(category);
            if (!_uiTable.TryGet(key, out string template))
            {
                string fallbackKey = keyBase + ".many";
                if (!_uiTable.TryGet(fallbackKey, out template))
                {
                    WarnMissingOnce(key);
                    return key;
                }
            }

            object[] allArgs;
            if (extraArgs == null || extraArgs.Length == 0)
            {
                allArgs = new object[] { count };
            }
            else
            {
                allArgs = new object[extraArgs.Length + 1];
                allArgs[0] = count;
                Array.Copy(extraArgs, 0, allArgs, 1, extraArgs.Length);
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, template, allArgs);
            }
            catch (FormatException)
            {
                WarnMissingOnce(key + "#format");
                return template;
            }
        }

        /// <summary>Looks up a localized content name (<c>category.id</c>), falling back to <paramref name="fallback"/> when absent.</summary>
        public static string Content(string category, string id, string fallback)
        {
            EnsureLoaded();
            string key = category + "." + id;
            if (_contentTable.TryGet(key, out string value))
            {
                return value;
            }

            if (!string.IsNullOrEmpty(fallback))
            {
                return fallback;
            }

            WarnMissingOnce(key);
            return key;
        }

        /// <summary>Localized display name for an item.</summary>
        public static string ItemName(GameContent content, ItemId id)
        {
            string fallback = content.TryGetItem(id, out ItemDefinition? def) ? def.Name : id.Value;
            return Content("item", id.Value, fallback);
        }

        /// <summary>Localized display name for a building type.</summary>
        public static string BuildingName(GameContent content, BuildingTypeId id)
        {
            string fallback = content.TryGetBuilding(id, out BuildingDefinition? def) ? def.Name : id.Value;
            return Content("building", id.Value, fallback);
        }

        /// <summary>Localized display name for a research node.</summary>
        public static string ResearchName(GameContent content, ResearchId id)
        {
            string fallback = content.TryGetResearch(id, out ResearchDefinition? def) ? def.Name : id.Value;
            return Content("research", id.Value, fallback);
        }

        /// <summary>Localized display name for a decoration.</summary>
        public static string DecorationName(GameContent content, DecorationId id)
        {
            string fallback = content.TryGetDecoration(id, out DecorationDefinition? def) ? def.Name : id.Value;
            return Content("decoration", id.Value, fallback);
        }

        /// <summary>Localized display name for a road level (1 = dirt path, 2 = log road).</summary>
        public static string RoadName(int level, string fallback)
        {
            return Content("road", level.ToString(CultureInfo.InvariantCulture), fallback);
        }

        /// <summary>Localized display name for a terrain tile.</summary>
        public static string TerrainName(CityBuilder.Simulation.Content.Terrain terrain)
        {
            string id = terrain.ToString().ToLowerInvariant();
            return Content("terrain", id, terrain.ToString());
        }

        /// <summary>Localized display name for a research branch.</summary>
        public static string BranchName(string branchId)
        {
            return Content("branch", branchId.ToLowerInvariant(), branchId);
        }

        /// <summary>Localized display name for a merchant.</summary>
        public static string MerchantName(string merchantId, string fallback)
        {
            return Content("merchant", merchantId, fallback);
        }

        /// <summary>Localized title for a Chronicle chapter.</summary>
        public static string ChapterTitle(int number, string fallback)
        {
            return Content("chapter", number.ToString(CultureInfo.InvariantCulture), fallback);
        }

        /// <summary>Localized display name for an advisor.</summary>
        public static string AdvisorName(string advisorId)
        {
            return Content("advisor", advisorId.ToLowerInvariant(), advisorId);
        }

        /// <summary>Loads tables on first access if not yet initialized.</summary>
        private static void EnsureLoaded()
        {
            if (!_loaded)
            {
                LoadFromResources(_currentLanguage);
                _loaded = true;
            }
        }

        /// <summary>Loads <c>strings-&lt;code&gt;</c> and <c>content-&lt;code&gt;</c> from <c>Resources/Localization/</c>.</summary>
        private static void LoadFromResources(Language language)
        {
            string code = LanguageCode.ToCode(language);
            _uiTable = LoadResourceTable("Localization/strings-" + code);
            _contentTable = LoadResourceTable("Localization/content-" + code);
        }

        /// <summary>Loads a single JSON text asset from Unity Resources.</summary>
        private static StringTable LoadResourceTable(string path)
        {
            TextAsset? asset = Resources.Load<TextAsset>(path);
            return asset == null ? StringTable.Empty : StringTable.ParseJson(asset.text);
        }

        /// <summary>Logs a missing localization key at most once per session.</summary>
        private static void WarnMissingOnce(string key)
        {
            if (LoggedMissingKeys.Add(key))
            {
                _warnLogger("[Localization] Missing key: " + key);
            }
        }

        /// <summary>Default warning sink using the client's structured logger.</summary>
        private static void DefaultWarn(string message)
        {
            ClientLog.Warning(message);
        }
    }
}
