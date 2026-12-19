#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using CityBuilder.Client.Presentation.Localization;
using NUnit.Framework;
using UnityEngine;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Localization
{
    /// <summary>
    /// Static scans over Presentation C#, UXML, and JSON string tables (M1-07 part A):
    /// every referenced key exists in both <c>ru</c> and <c>en</c>, tables match symmetrically,
    /// and no player-facing literal text remains in UXML or Presentation C#.
    /// </summary>
    public sealed class LocalizationScanTests
    {
        /// <summary>Matches <c>Loc.Get("key")</c>, <c>Loc.Format("key", ...)</c>, and <c>Loc.Plural("key", ...)</c>.</summary>
        private static readonly Regex LocCallRegex = new Regex(
            @"\bLoc\.(Get|Format|Plural)\s*\(\s*""([^""]+)""",
            RegexOptions.Compiled);

        /// <summary>Matches UXML <c>text="..."</c> attributes.</summary>
        private static readonly Regex UxmlTextAttrRegex = new Regex(
            @"\btext=""([^""]*)""",
            RegexOptions.Compiled);

        /// <summary>Matches UI element <c>.text = "..."</c> assignments in Presentation C#.</summary>
        private static readonly Regex TextAssignmentRegex = new Regex(
            @"\.text\s*=\s*""([^""]+)""",
            RegexOptions.Compiled);

        /// <summary>Non-player-facing literal values allowed in UXML <c>text</c> attributes or C# <c>.text</c> assignments.</summary>
        private static readonly HashSet<string> AllowedNonLocalizedLiterals = new HashSet<string>(StringComparer.Ordinal)
        {
            "", " ", "-", "−", "+", "×", "?", "!", "…", "...", "·", "/", "0", "0/0", "—", "⚙", "✕",
        };

        /// <summary>UXML files that are internal developer tools (UI kit gallery) rather than player screens.</summary>
        private static readonly HashSet<string> IgnoredUxmlFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "KitGallery.uxml",
        };

        /// <summary>Both <c>strings-ru.json</c> and <c>strings-en.json</c> load, have identical keys, and no empty values.</summary>
        [Test]
        public void StringTables_RuAndEn_HaveMatchingKeysAndNoEmptyValues()
        {
            StringTable ru = LoadTable("strings-ru");
            StringTable en = LoadTable("strings-en");

            Assert.That(ru.Count, Is.GreaterThan(0), "strings-ru.json must not be empty");

            var missingInRu = en.Keys.Where(k => !ru.TryGet(k, out _)).OrderBy(k => k, StringComparer.Ordinal).ToList();
            var missingInEn = ru.Keys.Where(k => !en.TryGet(k, out _)).OrderBy(k => k, StringComparer.Ordinal).ToList();
            var emptyInRu = ru.Keys.Where(k => ru.TryGet(k, out string v) && string.IsNullOrWhiteSpace(v)).ToList();
            var emptyInEn = en.Keys.Where(k => en.TryGet(k, out string v) && string.IsNullOrWhiteSpace(v)).ToList();

            Assert.That(missingInRu, Is.Empty, "Keys missing in strings-ru.json: " + string.Join(", ", missingInRu));
            Assert.That(missingInEn, Is.Empty, "Keys missing in strings-en.json: " + string.Join(", ", missingInEn));
            Assert.That(emptyInRu, Is.Empty, "Empty values in strings-ru.json: " + string.Join(", ", emptyInRu));
            Assert.That(emptyInEn, Is.Empty, "Empty values in strings-en.json: " + string.Join(", ", emptyInEn));
        }

        /// <summary>Both <c>content-ru.json</c> and <c>content-en.json</c> load and have matching keys.</summary>
        [Test]
        public void ContentTables_RuAndEn_HaveMatchingKeys()
        {
            StringTable ru = LoadTable("content-ru");
            StringTable en = LoadTable("content-en");

            Assert.That(ru.Count, Is.GreaterThan(0), "content-ru.json must not be empty");

            var missingInRu = en.Keys.Where(k => !ru.TryGet(k, out _)).OrderBy(k => k, StringComparer.Ordinal).ToList();
            var missingInEn = ru.Keys.Where(k => !en.TryGet(k, out _)).OrderBy(k => k, StringComparer.Ordinal).ToList();

            Assert.That(missingInRu, Is.Empty, "Keys missing in content-ru.json: " + string.Join(", ", missingInRu));
            Assert.That(missingInEn, Is.Empty, "Keys missing in content-en.json: " + string.Join(", ", missingInEn));
        }

        /// <summary>Every key used via <c>Loc.*</c> in Presentation C# or <c>@key</c> in UXML exists in both <c>ru</c> and <c>en</c>.</summary>
        [Test]
        public void EveryKeyUsedInCodeAndUxml_ExistsInRuAndEn()
        {
            StringTable ru = LoadTable("strings-ru");
            StringTable en = LoadTable("strings-en");
            var missing = new List<string>();

            foreach (string path in PresentationCsFiles())
            {
                string text = File.ReadAllText(path);
                foreach (Match match in LocCallRegex.Matches(text))
                {
                    string method = match.Groups[1].Value;
                    string key = match.Groups[2].Value;
                    if (method == "Plural")
                    {
                        CheckKey(ru, en, key + ".one", path, missing);
                        CheckKey(ru, en, key + ".few", path, missing);
                        CheckKey(ru, en, key + ".many", path, missing);
                    }
                    else
                    {
                        CheckKey(ru, en, key, path, missing);
                    }
                }
            }

            foreach (string path in UiUxmlFiles())
            {
                string text = File.ReadAllText(path);
                foreach (Match match in UxmlTextAttrRegex.Matches(text))
                {
                    string raw = match.Groups[1].Value;
                    if (raw.StartsWith("@", StringComparison.Ordinal))
                    {
                        CheckKey(ru, en, raw.Substring(1), path, missing);
                    }
                }
            }

            Assert.That(missing, Is.Empty, "Missing localization keys:\n" + string.Join("\n", missing));
        }

        /// <summary>No player-facing literal text remains in UXML <c>text="..."</c> or Presentation C# <c>.text = "..."</c>.</summary>
        [Test]
        public void NoPlayerFacingLiterals_RemainInUxmlOrPresentationTextAssignments()
        {
            var violations = new List<string>();

            foreach (string path in UiUxmlFiles())
            {
                string fileName = Path.GetFileName(path);
                if (IgnoredUxmlFiles.Contains(fileName))
                {
                    continue;
                }

                string text = File.ReadAllText(path);
                foreach (Match match in UxmlTextAttrRegex.Matches(text))
                {
                    string value = match.Groups[1].Value;
                    if (value.StartsWith("@", StringComparison.Ordinal) || AllowedNonLocalizedLiterals.Contains(value))
                    {
                        continue;
                    }

                    violations.Add(fileName + ": text=\"" + value + "\"");
                }
            }

            foreach (string path in PresentationCsFiles())
            {
                string fileName = Path.GetFileName(path);
                if (fileName.Contains("KitGallery"))
                {
                    continue;
                }

                string text = File.ReadAllText(path);
                foreach (Match match in TextAssignmentRegex.Matches(text))
                {
                    string value = match.Groups[1].Value;
                    if (AllowedNonLocalizedLiterals.Contains(value))
                    {
                        continue;
                    }

                    violations.Add(fileName + ": .text = \"" + value + "\"");
                }
            }

            Assert.That(violations, Is.Empty, "Unlocalized player-facing literals found:\n" + string.Join("\n", violations));
        }

        /// <summary>Checks that <paramref name="key"/> exists in both tables and records any miss.</summary>
        private static void CheckKey(StringTable ru, StringTable en, string key, string sourcePath, List<string> missing)
        {
            string file = Path.GetFileName(sourcePath);
            if (!ru.TryGet(key, out _))
            {
                missing.Add(file + ": '" + key + "' missing in strings-ru.json");
            }

            if (!en.TryGet(key, out _))
            {
                missing.Add(file + ": '" + key + "' missing in strings-en.json");
            }
        }

        /// <summary>Loads a localization JSON table from <c>Resources/Localization/</c>.</summary>
        private static StringTable LoadTable(string resourceName)
        {
            TextAsset? asset = Resources.Load<TextAsset>("Localization/" + resourceName);
            Assert.That(asset, Is.Not.Null, "Missing Resources/Localization/" + resourceName + ".json");
            return StringTable.ParseJson(asset!.text);
        }

        /// <summary>All C# source files under <c>Assets/_Project/Presentation</c>.</summary>
        private static IEnumerable<string> PresentationCsFiles()
        {
            string root = Path.Combine(Application.dataPath, "_Project", "Presentation");
            return Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories);
        }

        /// <summary>All UXML layout files under <c>Assets/_Project/Resources/UI</c>.</summary>
        private static IEnumerable<string> UiUxmlFiles()
        {
            string root = Path.Combine(Application.dataPath, "_Project", "Resources", "UI");
            return Directory.GetFiles(root, "*.uxml", SearchOption.AllDirectories);
        }
    }
}
