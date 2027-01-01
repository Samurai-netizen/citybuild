#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CityBuilder.Client.Presentation.City;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The shared look of the UI (CR-0007), held by its rules: every layout that has a stylesheet imports <c>Common.uss</c>; no screen stylesheet writes a
    /// colour or a font size of its own (they come from the tokens of <c>Common.uss</c>); every button uses the shared button classes; the touch targets
    /// are 40 and 32 (CR-0014) and the positions under the HUD come from one token; the panel scale is the one the sizes are written for. The files are read as text, so a
    /// change to a stylesheet that breaks the look fails here before anyone opens the Editor.
    /// </summary>
    public sealed class SharedLookTests
    {
        /// <summary>The folder of the layouts and stylesheets: <c>Assets/_Project/Resources/UI</c>.</summary>
        private static string UiFolder => Path.Combine(Application.dataPath, "_Project", "Resources", "UI");

        /// <summary>The shared stylesheet that holds every colour, size and shared class.</summary>
        private const string CommonFile = "Common.uss";

        /// <summary>Pressing a raised key changes its lighting without moving the hit box or adjacent text.</summary>
        [Test]
        public void RaisedKeys_KeepTheirGeometryOnPress()
        {
            string css = WithoutComments(Read(CommonFile));
            string pressed = Regex.Match(css, @"\.btn:active\s*\{([^}]*)\}").Groups[1].Value;
            Assert.That(pressed, Does.Contain("border-top-color").And.Contain("border-bottom-color"));
            Assert.That(pressed, Does.Not.Match(@"translate|scale|width|padding|margin|height"));
            Assert.That(css, Does.Match(@"\.btn:focus\s*\{[^}]*border-color:"));
            Assert.That(css, Does.Match(@"\.btn:disabled\s*\{[^}]*border-color:"));
        }

        /// <summary>The gallery keeps a visible sample of feedback that normally lasts only a frame or a request.</summary>
        [Test]
        public void Gallery_DemonstratesTransientStates()
        {
            string gallery = Read("../../Editor/UI/KitGallery.uxml");
            foreach (string state in new[] { "sample-pressed", "sample-focus", "sample-pending", "sample-shortfall" })
            {
                Assert.That(gallery, Does.Contain(state));
            }
        }

        /// <summary>Map strips stay opaque enough to read on bright terrain and tutorial frames share square corners.</summary>
        [Test]
        public void MapAndTutorial_UseTheTownKit()
        {
            Assert.That(StatusArt.TrackColor.a, Is.GreaterThanOrEqualTo(0.9f));
            foreach (string screen in ScreenStylesheets())
            {
                Assert.That(WithoutComments(Read(screen)), Does.Not.Match(@"border-radius:\s*var"), screen);
            }
        }

        /// <summary>Show the result and requirements before the player reaches a record's main command.</summary>
        [TestCase("BuildCard", "card-recipe", "card-place")]
        [TestCase("ResearchNode", "research-node-cost", "research-node-finance")]
        [TestCase("OrderCard", "orders-card-goods", "orders-card-fulfil")]
        public void Records_PresentRequirementsBeforeTheCommand(string layout, string detail, string command)
        {
            string tree = Read(layout + ".uxml");
            int position = tree.IndexOf("name=\"" + detail + "\"", System.StringComparison.Ordinal);
            Assert.That(position, Is.GreaterThanOrEqualTo(0));
            Assert.That(tree.IndexOf("name=\"" + command + "\"", System.StringComparison.Ordinal), Is.GreaterThan(position));
        }

        /// <summary>The text of a file of the UI folder.</summary>
        private static string Read(string name) => File.ReadAllText(Path.Combine(UiFolder, name));

        /// <summary>The text of a stylesheet without its comments, which may name a colour or a size in words.</summary>
        private static string WithoutComments(string text) => Regex.Replace(text, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

        /// <summary>The paths, relative to the UI folder, of the files with the given extension in it and in its subfolders (the kit's templates in <c>Kit/</c>).</summary>
        private static List<string> Files(string extension)
        {
            var names = new List<string>();
            foreach (string path in Directory.GetFiles(UiFolder, "*" + extension, SearchOption.AllDirectories))
            {
                names.Add(path.Substring(UiFolder.Length + 1).Replace('\\', '/'));
            }

            names.Sort();
            return names;
        }

        /// <summary>The screen stylesheets: every stylesheet except the shared one.</summary>
        private static List<string> ScreenStylesheets()
        {
            List<string> names = Files(".uss");
            names.Remove(CommonFile);
            return names;
        }

        /// <summary>The shared stylesheet is there, and there are screen stylesheets for it to serve (a guard against a test that checks nothing).</summary>
        [Test]
        public void TheFolder_HasTheSharedStylesheet_AndScreens()
        {
            Assert.That(Files(".uss"), Does.Contain(CommonFile));
            Assert.That(ScreenStylesheets().Count, Is.GreaterThanOrEqualTo(9));
        }

        /// <summary>Every layout that imports a stylesheet imports <c>Common.uss</c> too; the item layouts that the screens clone import none.</summary>
        [Test]
        public void EveryLayoutWithAStyle_ImportsTheSharedStylesheet()
        {
            int withStyle = 0;
            foreach (string name in Files(".uxml"))
            {
                string text = Read(name);
                if (!text.Contains("<Style"))
                {
                    continue;
                }

                withStyle++;
                Assert.That(text, Does.Contain("<Style src=\"Common.uss\""), name + " must import Common.uss");
            }

            Assert.That(withStyle, Is.GreaterThanOrEqualTo(9));
        }

        /// <summary>
        /// No layout has <c>--</c> inside a comment: XML forbids it, and Unity then reads the layout only in part (a kit template whose comment named
        /// <c>btn--quiet</c> lost its elements, CR-0014). Write "the quiet button" in a comment, not the class.
        /// </summary>
        [Test]
        public void EveryLayout_HasNoDoubleDashInAComment()
        {
            foreach (string name in Files(".uxml"))
            {
                foreach (Match comment in Regex.Matches(Read(name), @"<!--(.*?)-->", RegexOptions.Singleline))
                {
                    Assert.That(comment.Groups[1].Value, Does.Not.Contain("--"), name);
                }
            }
        }

        /// <summary>No screen stylesheet writes a colour: they use the tokens (<c>var(--c-...)</c>) or <c>transparent</c>.</summary>
        [Test]
        public void ScreenStylesheets_WriteNoColourLiteral()
        {
            var literal = new Regex(@"\brgba?\s*\(|#[0-9a-fA-F]{3,8}\b");
            foreach (string name in ScreenStylesheets())
            {
                Assert.That(literal.IsMatch(WithoutComments(Read(name))), Is.False, name + " writes a colour; use a token of Common.uss");
            }
        }

        /// <summary>No screen stylesheet writes a font size: they use the tokens (<c>var(--font-...)</c>).</summary>
        [Test]
        public void ScreenStylesheets_WriteNoFontSizeLiteral()
        {
            var literal = new Regex(@"font-size\s*:\s*\d");
            foreach (string name in ScreenStylesheets())
            {
                Assert.That(literal.IsMatch(WithoutComments(Read(name))), Is.False, name + " writes a font size; use a token of Common.uss");
            }
        }

        /// <summary>Every <c>var(--x)</c> a stylesheet uses is defined in the <c>:root</c> of <c>Common.uss</c>, so no token is mistyped.</summary>
        [Test]
        public void EveryTokenUsed_IsDefinedInTheSharedStylesheet()
        {
            string common = WithoutComments(Read(CommonFile));
            var defined = new HashSet<string>();
            foreach (Match match in Regex.Matches(common, @"(--[a-z0-9-]+)\s*:"))
            {
                defined.Add(match.Groups[1].Value);
            }

            Assert.That(defined.Count, Is.GreaterThan(20));
            foreach (string name in Files(".uss"))
            {
                foreach (Match match in Regex.Matches(WithoutComments(Read(name)), @"var\(\s*(--[a-z0-9-]+)"))
                {
                    Assert.That(defined, Does.Contain(match.Groups[1].Value), name + " uses an undefined token " + match.Groups[1].Value);
                }
            }
        }

        /// <summary>Every button of every layout carries the shared <c>btn</c> class, so its height, radius and look are the shared ones.</summary>
        [Test]
        public void EveryButton_UsesTheSharedButtonClasses()
        {
            int buttons = 0;
            foreach (string name in Files(".uxml"))
            {
                foreach (Match match in Regex.Matches(Read(name), @"<ui:Button\b[^>]*>"))
                {
                    buttons++;
                    Assert.That(match.Value, Does.Match(@"class=""[^""]*\bbtn\b"), name + ": " + match.Value);
                }
            }

            Assert.That(buttons, Is.GreaterThanOrEqualTo(13));
        }

        /// <summary>The number of pixels of a token of the <c>:root</c> of <c>Common.uss</c>, such as <c>--touch</c>.</summary>
        private static int Token(string token)
        {
            Match match = Regex.Match(WithoutComments(Read(CommonFile)), Regex.Escape(token) + @"\s*:\s*(\d+)px");
            Assert.That(match.Success, Is.True, token + " is not a pixel token of Common.uss");
            return int.Parse(match.Groups[1].Value);
        }

        /// <summary>The body of the first rule of a stylesheet whose selector is exactly the given one.</summary>
        private static string Rule(string stylesheet, string selector)
        {
            Match match = Regex.Match(WithoutComments(stylesheet), @"(^|\})\s*" + Regex.Escape(selector) + @"\s*\{([^}]*)\}");
            Assert.That(match.Success, Is.True, "no rule " + selector);
            return match.Groups[2].Value;
        }

        /// <summary>
        /// The touch targets are 40 for a standard button and 32 for a compact one inside a card or a row (CR-0014, units are dp, see <c>PanelSettings</c>),
        /// and the shared buttons are never lower or narrower than theirs: <c>btn</c> the standard, <c>btn--sm</c> and the round close button the compact.
        /// </summary>
        [Test]
        public void TheTouchTargets_Are40And32_AndTheSharedButtonsKeepThem()
        {
            Assert.That(Token("--touch"), Is.EqualTo(40));
            Assert.That(Token("--touch-sm"), Is.EqualTo(32));

            string common = Read(CommonFile);
            Assert.That(Rule(common, ".btn"), Does.Contain("min-height: var(--touch);").And.Contain("min-width: var(--touch);"));
            Assert.That(Rule(common, ".btn--sm"), Does.Contain("min-height: var(--touch-sm);").And.Contain("min-width: var(--touch-sm);"));
            string round = Rule(common, ".btn--round");
            foreach (string side in new[] { "width", "height", "min-width", "min-height" })
            {
                Assert.That(round, Does.Match(@"(^|[^-])" + side + @": var\(--touch-sm\);"), ".btn--round " + side);
            }
        }

        /// <summary>
        /// The button sizes are a set of three (owner, 2026-12-07): small <c>btn--sm</c> (32), medium <c>btn</c> with no size class (40), large
        /// <c>btn--lg</c> (48), each with its own touch token, and the word grows with the size.
        /// </summary>
        [Test]
        public void TheButtonSizes_AreSmallMediumAndLarge_AndGrowInOrder()
        {
            Assert.That(Token("--touch-lg"), Is.EqualTo(48));

            string common = Read(CommonFile);
            Assert.That(Rule(common, ".btn--lg"), Does.Contain("min-height: var(--touch-lg);").And.Contain("min-width: var(--touch-lg);"));

            string[] fonts = { FontOf(Rule(common, ".btn--sm")), FontOf(Rule(common, ".btn")), FontOf(Rule(common, ".btn--lg")) };
            Assert.That(Token(fonts[0]), Is.LessThan(Token(fonts[1])), "small and medium words");
            Assert.That(Token(fonts[1]), Is.LessThan(Token(fonts[2])), "medium and large words");
        }

        /// <summary>The font size token a rule uses, such as <c>--font-lg</c>.</summary>
        /// <param name="rule">The body of one rule.</param>
        private static string FontOf(string rule)
        {
            Match match = Regex.Match(rule, @"font-size: var\((--font-[a-z]+)\);");
            Assert.That(match.Success, Is.True, "a button size without a font size token");
            return match.Groups[1].Value;
        }

        /// <summary>
        /// Nothing tappable is smaller than the compact touch target: every pixel size a screen stylesheet gives to a class that a layout puts on a
        /// button (its own classes, not the shared ones) is at least <c>--touch-sm</c> (CR-0014; before it, the order card's Send was 26). A size
        /// written as a token of <c>Common.uss</c> is read as the token's value (CR-0014-T2: the screens now write their sizes as tokens).
        /// </summary>
        [Test]
        public void EveryButtonSize_InAScreenStylesheet_IsAtLeastTheCompactTouchTarget()
        {
            var buttonClasses = new HashSet<string>();
            foreach (string name in Files(".uxml"))
            {
                foreach (Match button in Regex.Matches(Read(name), @"<ui:Button\b[^>]*\bclass=""([^""]*)"""))
                {
                    foreach (string css in button.Groups[1].Value.Split(' '))
                    {
                        if (css.Length > 0 && !css.StartsWith("btn") && !css.StartsWith("glyph"))
                        {
                            buttonClasses.Add(css);
                        }
                    }
                }
            }

            AddClassesOfButtonsMadeInCode(buttonClasses);
            Assert.That(buttonClasses, Does.Contain("orders-good-send"), "the buttons a view makes in C# are read too");
            Assert.That(buttonClasses.Count, Is.GreaterThan(10));
            int floor = Token("--touch-sm");
            int checkedSizes = 0;
            foreach (string name in ScreenStylesheets())
            {
                foreach (Match rule in Regex.Matches(WithoutComments(Read(name)), @"([^{}]+)\{([^}]*)\}"))
                {
                    if (!SelectsAny(rule.Groups[1].Value, buttonClasses))
                    {
                        continue;
                    }

                    foreach (Match size in Regex.Matches(rule.Groups[2].Value, @"(?<![-\w])(min-)?(width|height)\s*:\s*(?:(\d+)px|var\((--[a-z0-9-]+)\))"))
                    {
                        checkedSizes++;
                        int pixels = size.Groups[3].Success ? int.Parse(size.Groups[3].Value) : Token(size.Groups[4].Value);
                        Assert.That(pixels, Is.GreaterThanOrEqualTo(floor), name + " " + rule.Groups[1].Value.Trim() + ": " + size.Value);
                    }
                }
            }

            Assert.That(checkedSizes, Is.GreaterThan(0));
        }

        /// <summary>
        /// Adds the classes that the views of <c>Presentation</c> put on the buttons they make in C# (<c>var send = new Button(...)</c>, then
        /// <c>send.AddToClassList("orders-good-send")</c>), except the shared <c>btn</c> and <c>glyph</c> ones.
        /// </summary>
        private static void AddClassesOfButtonsMadeInCode(HashSet<string> classes)
        {
            string presentation = Path.Combine(Application.dataPath, "_Project", "Presentation");
            foreach (string path in Directory.GetFiles(presentation, "*.cs", SearchOption.AllDirectories))
            {
                string code = File.ReadAllText(path);
                foreach (Match button in Regex.Matches(code, @"\b(?:var|Button)\s+(\w+)\s*=\s*new\s+Button\b"))
                {
                    string variable = Regex.Escape(button.Groups[1].Value);
                    foreach (Match css in Regex.Matches(code, @"\b" + variable + @"\.AddToClassList\(""([^""]+)""\)"))
                    {
                        string name = css.Groups[1].Value;
                        if (!name.StartsWith("btn") && !name.StartsWith("glyph"))
                        {
                            classes.Add(name);
                        }
                    }
                }
            }
        }

        /// <summary>The stems of the kit's classes (CR-0014): a class that is one of them, or starts with one and a dash, belongs to <c>Common.uss</c>.</summary>
        private static readonly string[] KitStems = { "btn", "t", "panel", "sheet", "box", "chip", "ribbon", "scrim", "divider", "glyph", "themed-scroll" };

        /// <summary>
        /// Every class with a kit stem that a layout or a view uses is defined in <c>Common.uss</c>, so no screen uses a shared class that draws as
        /// nothing (before CR-0014, <c>btn--secondary</c> was used on twelve buttons and defined nowhere).
        /// </summary>
        [Test]
        public void EveryKitClassUsed_IsDefinedInTheSharedStylesheet()
        {
            var defined = new HashSet<string>();
            foreach (Match css in Regex.Matches(Regex.Replace(WithoutComments(Read(CommonFile)), @"\{[^}]*\}", "{}"), @"\.([a-zA-Z0-9_-]+)"))
            {
                defined.Add(css.Groups[1].Value);
            }

            var used = new SortedSet<string>();
            foreach (string name in Files(".uxml"))
            {
                foreach (Match attribute in Regex.Matches(Read(name), @"\bclass=""([^""]*)"""))
                {
                    used.UnionWith(attribute.Groups[1].Value.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));
                }
            }

            string presentation = Path.Combine(Application.dataPath, "_Project", "Presentation");
            foreach (string path in Directory.GetFiles(presentation, "*.cs", SearchOption.AllDirectories))
            {
                foreach (Match call in Regex.Matches(File.ReadAllText(path), @"\b(?:AddToClassList|EnableInClassList)\(""([^""]+)"""))
                {
                    used.Add(call.Groups[1].Value);
                }
            }

            int kitClasses = 0;
            foreach (string css in used)
            {
                if (!IsKitClass(css))
                {
                    continue;
                }

                kitClasses++;
                Assert.That(defined, Does.Contain(css), css + " is a kit class that Common.uss does not define");
            }

            Assert.That(kitClasses, Is.GreaterThan(15));
        }

        /// <summary>
        /// The kit's blocks named block, block--variant and block__part (CR-0014): a class that is one of them or starts with one and <c>--</c> or
        /// <c>__</c> belongs to <c>Common.uss</c>. (A screen's own <c>card-name</c> is not the kit's <c>card</c>.)
        /// </summary>
        private static readonly string[] KitBlocks =
        {
            "hidden", "layer", "dialog", "card", "stepper", "progress", "badge", "pill", "goods-row", "action-bar", "empty-state", "icon-sm", "icon-md", "icon-lg",
        };

        /// <summary>Whether a class belongs to the kit: a kit stem or a stem and a dash (<c>btn--sm</c>, <c>t-title</c>), or a kit block, its variant or its part.</summary>
        private static bool IsKitClass(string css)
        {
            foreach (string stem in KitStems)
            {
                if (css == stem || css.StartsWith(stem + "-"))
                {
                    return true;
                }
            }

            foreach (string block in KitBlocks)
            {
                if (css == block || css.StartsWith(block + "--") || css.StartsWith(block + "__"))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The only pixel sizes a screen stylesheet may write of its own (CR-0014-T2), each named by stylesheet, selector and property: the HUD's
        /// layout numbers, which <c>--hud-height</c> is worked out from (<see cref="MobileLayoutTests"/>): the wide panel (64), the narrow panel (96)
        /// and the top line in the narrow masthead (32). Every other size comes from a token of <c>Common.uss</c>.
        /// </summary>
        private static readonly HashSet<string> SizeLiteralsAllowed = new HashSet<string>
        {
            "Hud.uss .hud-panel height", "Hud.uss .narrow-hud .hud-panel height", "Hud.uss .narrow-hud .hud-meta height",
        };

        /// <summary>
        /// A screen stylesheet writes no pixel size of its own (CR-0014): its rules take widths and heights from the tokens of <c>Common.uss</c>,
        /// as they take their colours, except for the HUD layout numbers of <see cref="SizeLiteralsAllowed"/>.
        /// </summary>
        [Test]
        public void ScreenStylesheets_WriteNoSizeLiteral_ButTheNamedHudNumbers()
        {
            var literal = new Regex(@"(?<![-\w])((?:min-|max-)?(?:width|height))\s*:\s*\d+px");
            var found = new List<string>();
            foreach (string name in ScreenStylesheets())
            {
                foreach (Match rule in Regex.Matches(WithoutComments(Read(name)), @"([^{}]+)\{([^}]*)\}"))
                {
                    foreach (Match size in literal.Matches(rule.Groups[2].Value))
                    {
                        string entry = name + " " + rule.Groups[1].Value.Trim() + " " + size.Groups[1].Value;
                        if (!SizeLiteralsAllowed.Contains(entry))
                        {
                            found.Add(entry);
                        }
                    }
                }
            }

            Assert.That(found, Is.Empty, "pixel sizes a screen stylesheet writes; use a size token of Common.uss");
        }

        /// <summary>Every entry of the allow-list is still written, so the list names only what is there.</summary>
        [Test]
        public void TheSizeAllowList_NamesOnlyLiteralsThatExist()
        {
            foreach (string entry in SizeLiteralsAllowed)
            {
                string[] parts = entry.Split(new[] { ' ' }, 2);
                int last = parts[1].LastIndexOf(' ');
                string selector = parts[1].Substring(0, last);
                string property = parts[1].Substring(last + 1);
                Match rule = Regex.Match(WithoutComments(Read(parts[0])), @"(?:^|\})\s*" + Regex.Escape(selector) + @"\s*\{([^}]*)\}");

                Assert.That(rule.Success, Is.True, entry + ": no such rule");
                Assert.That(rule.Groups[1].Value, Does.Match(@"(?<![-\w])" + property + @"\s*:\s*\d+px"), entry);
            }
        }

        /// <summary>Whether a selector's last part (the element the rule styles) names one of the classes.</summary>
        private static bool SelectsAny(string selector, HashSet<string> classes)
        {
            foreach (string one in selector.Split(','))
            {
                string[] parts = one.Trim().Split(' ');
                foreach (Match css in Regex.Matches(parts[parts.Length - 1], @"\.([a-z0-9_-]+)"))
                {
                    if (classes.Contains(css.Groups[1].Value))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// The screens that sit under the HUD start from the one <c>--hud-height</c> token and not from a number written in each stylesheet (the old toast,
        /// inspector and banner offsets of 224, 124 and 108 depended on the HUD's size without saying so).
        /// </summary>
        [TestCase("Toasts.uss", false)]
        [TestCase("Inspector.uss", true)]
        [TestCase("Research.uss", true)]
        [TestCase("ConnectionBanner.uss", false)]
        public void ScreensUnderTheHud_UseTheHudHeightToken(string name, bool placedUnderTheHud)
        {
            string text = WithoutComments(Read(name));

            if (placedUnderTheHud)
            {
                Assert.That(text, Does.Contain("var(--hud-height)"), name);
            }

            Assert.That(text, Does.Not.Match(@"margin-top\s*:\s*(224|124|108)px"), name);
        }

        /// <summary>
        /// The panel's short side is 400 units in both turns (Expand at 400 by 400, M0-59; before it, 880 by 400 matched on height), so a unit is about
        /// one dp on a phone and 40 is a 40 dp touch target. <see cref="MobileLayoutTests"/> works out the panel sizes this gives.
        /// </summary>
        [Test]
        public void ThePanel_HasAShortSideOf400_AtTheReferenceTheSizesAreWrittenFor()
        {
            var settings = Resources.Load<PanelSettings>("UI/PanelSettings");

            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.scaleMode, Is.EqualTo(PanelScaleMode.ScaleWithScreenSize));
            Assert.That(settings.referenceResolution, Is.EqualTo(new Vector2Int(400, 400)));
            Assert.That(settings.screenMatchMode, Is.EqualTo(PanelScreenMatchMode.Expand));
        }
    }
}
