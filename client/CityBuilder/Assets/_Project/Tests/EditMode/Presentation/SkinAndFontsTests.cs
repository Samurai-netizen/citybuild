#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The medieval UI skin and Cyrillic-ready fonts from <c>AR-M1-07</c> (M1-07 part B): every font referenced by any UI stylesheet covers every
    /// Cyrillic character used in the Russian string and content tables; all 15 nine-slice skin sprites, 12 cream glyphs and the display font exist
    /// under <c>Resources/UI/</c> and are wired into the UI kit in <c>Common.uss</c>.
    /// </summary>
    public sealed class SkinAndFontsTests
    {
        /// <summary>The folder of the UI layouts, stylesheets, fonts and skin assets: <c>Assets/_Project/Resources/UI</c>.</summary>
        private static string UiFolder => Path.Combine(Application.dataPath, "_Project", "Resources", "UI");

        /// <summary>The folder of the localization JSON tables: <c>Assets/_Project/Resources/Localization</c>.</summary>
        private static string LocalizationFolder => Path.Combine(Application.dataPath, "_Project", "Resources", "Localization");

        /// <summary>Every skin sprite delivered in <c>AR-M1-07</c>, by its file name without extension.</summary>
        private static readonly string[] SkinIds =
        {
            "skin_panel_parchment", "skin_panel_wood", "skin_card",
            "skin_button_go", "skin_button_plain", "skin_button_stop", "skin_button_off",
            "skin_tab_on", "skin_tab_off", "skin_chip",
            "skin_bar_frame", "skin_bar_fill", "skin_ribbon", "skin_seal", "skin_toast",
        };

        /// <summary>Every cream UI glyph delivered in <c>AR-M1-07</c>, by its file name without extension.</summary>
        private static readonly string[] GlyphIds =
        {
            "glyph_settings", "glyph_close", "glyph_back", "glyph_info",
            "glyph_lock", "glyph_check", "glyph_plus", "glyph_minus",
            "glyph_sound_on", "glyph_sound_off", "glyph_music", "glyph_language",
        };

        /// <summary>
        /// Every font referenced via <c>-unity-font-definition: url(...)</c> in any UI stylesheet covers every Cyrillic character (<c>U+0400..U+04FF</c>)
        /// used in <c>strings-ru.json</c> and <c>content-ru.json</c>. Parses the TrueType <c>cmap</c> table directly so missing glyphs fail before opening Unity.
        /// </summary>
        [Test]
        public void EveryFontReferencedInStylesheets_CoversEveryCyrillicCharacterInRussianTables()
        {
            HashSet<char> cyrillic = CollectRussianCyrillicCharacters();
            Assert.That(cyrillic.Count, Is.GreaterThan(40), "expected Russian Cyrillic characters in the ru tables");

            var referencedFonts = new HashSet<string>(StringComparer.Ordinal);
            foreach (string ussPath in Directory.GetFiles(UiFolder, "*.uss", SearchOption.AllDirectories))
            {
                string css = WithoutComments(File.ReadAllText(ussPath));
                foreach (Match match in Regex.Matches(css, @"-unity-font-definition\s*:\s*url\(""([^""]+)""\)"))
                {
                    referencedFonts.Add(match.Groups[1].Value);
                }
            }

            Assert.That(referencedFonts.Count, Is.GreaterThanOrEqualTo(2), "expected at least body and display fonts in stylesheets");

            foreach (string relativeFont in referencedFonts)
            {
                string fullPath = Path.GetFullPath(Path.Combine(UiFolder, relativeFont));
                Assert.That(File.Exists(fullPath), Is.True, "referenced font does not exist: " + relativeFont);

                HashSet<int> codePoints = ReadTrueTypeCodePoints(fullPath);
                var missing = new List<char>();
                foreach (char ch in cyrillic)
                {
                    if (!codePoints.Contains(ch))
                    {
                        missing.Add(ch);
                    }
                }

                missing.Sort();
                Assert.That(missing, Is.Empty, relativeFont + " is missing Cyrillic glyphs: " + new string(missing.ToArray()));
            }
        }

        /// <summary>
        /// The display font from <c>AR-M1-07</c> (<c>font_display.ttf</c> with its SIL OFL notice) exists under <c>Resources/UI/Fonts/</c>, and no
        /// stylesheet references the Latin-only <c>Fredoka-SemiBold.ttf</c>.
        /// </summary>
        [Test]
        public void DisplayFont_ExistsWithLicense_AndReplacesFredokaInAllStylesheets()
        {
            string fontsFolder = Path.Combine(UiFolder, "Fonts");
            Assert.That(File.Exists(Path.Combine(fontsFolder, "font_display.ttf")), Is.True, "font_display.ttf is missing");
            Assert.That(File.Exists(Path.Combine(fontsFolder, "Pogost-Display-OFL.txt")), Is.True, "Pogost-Display-OFL.txt is missing");

            foreach (string ussPath in Directory.GetFiles(UiFolder, "*.uss", SearchOption.AllDirectories))
            {
                string css = WithoutComments(File.ReadAllText(ussPath));
                Assert.That(css, Does.Not.Contain("Fredoka-SemiBold.ttf"), Path.GetFileName(ussPath) + " still references Fredoka-SemiBold.ttf");
            }
        }

        /// <summary>
        /// Keep the entire art delivery loadable while drawing straight edges in the runtime kit.
        /// </summary>
        [Test]
        public void SkinSprites_LoadButTheLedgerUsesSquareEdges()
        {
            string common = WithoutComments(File.ReadAllText(Path.Combine(UiFolder, "Common.uss")));

            foreach (string id in SkinIds)
            {
                Texture2D? texture = Resources.Load<Texture2D>("UI/Skin/" + id);
                Assert.That(texture, Is.Not.Null, "missing skin texture Resources/UI/Skin/" + id + ".png");
                Assert.That(common, Does.Not.Contain("Skin/" + id + ".png"), "rounded skin still applied " + id);
            }

            Assert.That(common, Does.Contain("border-radius: 0").And.Contain(".ledger-entry"));
            foreach (string file in Directory.GetFiles(UiFolder, "*.uss"))
            {
                Assert.That(WithoutComments(File.ReadAllText(file)), Does.Not.Match(@"radius: *(?!0(?:px)?;)\S"), file);
            }
        }

        /// <summary>
        /// All 12 cream UI glyphs from <c>AR-M1-07</c> load from <c>Resources/UI/Icons/</c> and are wired to <c>.glyph-*</c> classes in <c>Common.uss</c>.
        /// </summary>
        [Test]
        public void ArM107Glyphs_LoadAndAreWiredInCommonStylesheet()
        {
            string common = WithoutComments(File.ReadAllText(Path.Combine(UiFolder, "Common.uss")));

            foreach (string id in GlyphIds)
            {
                Texture2D? texture = Resources.Load<Texture2D>("UI/Icons/" + id);
                Assert.That(texture, Is.Not.Null, "missing glyph texture Resources/UI/Icons/" + id + ".png");
                Assert.That(common, Does.Contain("Icons/" + id + ".png"), "Common.uss does not wire " + id);
            }
        }

        /// <summary>Collects every unique Cyrillic character (<c>U+0400..U+04FF</c>) used in <c>strings-ru.json</c> and <c>content-ru.json</c>.</summary>
        private static HashSet<char> CollectRussianCyrillicCharacters()
        {
            var chars = new HashSet<char>();
            foreach (string file in new[] { "strings-ru.json", "content-ru.json" })
            {
                string path = Path.Combine(LocalizationFolder, file);
                Assert.That(File.Exists(path), Is.True, "missing localization table: " + file);
                foreach (char ch in File.ReadAllText(path, Encoding.UTF8))
                {
                    if (ch >= '\u0400' && ch <= '\u04FF')
                    {
                        chars.Add(ch);
                    }
                }
            }

            return chars;
        }

        /// <summary>Strips block comments from USS text.</summary>
        private static string WithoutComments(string text) => Regex.Replace(text, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

        /// <summary>Reads all Unicode code points mapped by format 4 and format 12 subtables in a TrueType font's <c>cmap</c> table.</summary>
        private static HashSet<int> ReadTrueTypeCodePoints(string ttfPath)
        {
            byte[] data = File.ReadAllBytes(ttfPath);
            int numTables = ReadUInt16BigEndian(data, 4);
            int cmapOffset = -1;
            for (int i = 0; i < numTables; i++)
            {
                int record = 12 + (i * 16);
                if (data[record] == (byte)'c' && data[record + 1] == (byte)'m' && data[record + 2] == (byte)'a' && data[record + 3] == (byte)'p')
                {
                    cmapOffset = (int)ReadUInt32BigEndian(data, record + 8);
                    break;
                }
            }

            Assert.That(cmapOffset, Is.GreaterThan(0), "font has no cmap table: " + ttfPath);
            int subtableCount = ReadUInt16BigEndian(data, cmapOffset + 2);
            var codePoints = new HashSet<int>();

            for (int i = 0; i < subtableCount; i++)
            {
                int rec = cmapOffset + 4 + (i * 8);
                int subOffset = cmapOffset + (int)ReadUInt32BigEndian(data, rec + 4);
                int format = ReadUInt16BigEndian(data, subOffset);
                if (format == 4)
                {
                    int segCount = ReadUInt16BigEndian(data, subOffset + 6) / 2;
                    int endCodesOffset = subOffset + 14;
                    int startCodesOffset = endCodesOffset + (segCount * 2) + 2;
                    for (int s = 0; s < segCount; s++)
                    {
                        int endCode = ReadUInt16BigEndian(data, endCodesOffset + (s * 2));
                        int startCode = ReadUInt16BigEndian(data, startCodesOffset + (s * 2));
                        if (endCode == 0xFFFF && startCode == 0xFFFF)
                        {
                            continue;
                        }

                        for (int cp = startCode; cp <= endCode; cp++)
                        {
                            codePoints.Add(cp);
                        }
                    }
                }
                else if (format == 12)
                {
                    uint numGroups = ReadUInt32BigEndian(data, subOffset + 12);
                    for (uint g = 0; g < numGroups; g++)
                    {
                        int groupOffset = subOffset + 16 + (int)(g * 12);
                        uint startCode = ReadUInt32BigEndian(data, groupOffset);
                        uint endCode = ReadUInt32BigEndian(data, groupOffset + 4);
                        for (uint cp = startCode; cp <= endCode; cp++)
                        {
                            codePoints.Add((int)cp);
                        }
                    }
                }
            }

            return codePoints;
        }

        /// <summary>Reads an unsigned 16-bit big-endian integer from <paramref name="data"/> at <paramref name="offset"/>.</summary>
        private static int ReadUInt16BigEndian(byte[] data, int offset) => (data[offset] << 8) | data[offset + 1];

        /// <summary>Reads an unsigned 32-bit big-endian integer from <paramref name="data"/> at <paramref name="offset"/>.</summary>
        private static uint ReadUInt32BigEndian(byte[] data, int offset)
        {
            return ((uint)data[offset] << 24)
                | ((uint)data[offset + 1] << 16)
                | ((uint)data[offset + 2] << 8)
                | data[offset + 3];
        }
    }
}
