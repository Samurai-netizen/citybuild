#nullable enable

using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using CityBuilder.Client.Presentation.Orders;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The order board's layouts and stylesheet (M1-05, owner's review of the board: text and buttons crossed the cards' edges): the elements
    /// <see cref="OrdersScreen"/> looks up, the Orders button beside Build and Research in a portrait phone, the badge on the button's corner
    /// instead of over its word, only the button looks <c>Common.uss</c> defines, and a portrait sheet as tall as its cards. The files are read as
    /// text; how the cards fit a running screen is <c>OrdersFlowTests</c>, how it looks the [MANUAL] check in <c>client/README.md</c>.
    /// </summary>
    public sealed class OrdersLayoutTests
    {
        /// <summary>The short side of every phone in panel units (<c>09</c> → one panel unit is about one dp).</summary>
        private const int PortraitWidth = 400;

        /// <summary>The padding of a screen root before the safe area (<c>OrdersScreen</c>, <c>ResearchScreen</c>, <c>BuildMenu</c>).</summary>
        private const int BasePadding = 8;

        /// <summary>The folder of the layouts and stylesheets: <c>Assets/_Project/Resources/UI</c>.</summary>
        private static string UiFolder => Path.Combine(Application.dataPath, "_Project", "Resources", "UI");

        /// <summary>The screen and card layouts hold every element the screen looks up, and the sheet starts closed.</summary>
        [Test]
        public void Layouts_HaveEveryElementTheScreenLooksUp_AndTheSheetStartsClosed()
        {
            VisualElement screen = Layout("UI/Orders");
            VisualElement card = Layout("UI/OrderCard");

            foreach (string name in new[] { OrdersScreen.RootName, OrdersScreen.PanelName, OrdersScreen.CardsName, OrdersScreen.RowName })
            {
                Assert.That(screen.Q<VisualElement>(name), Is.Not.Null, name);
            }

            foreach (string name in new[] { OrdersScreen.CardName, OrdersScreen.CardPortraitName, OrdersScreen.CardGoodsName })
            {
                Assert.That(card.Q<VisualElement>(name), Is.Not.Null, name);
            }

            Assert.That(screen.Q<VisualElement>(OrdersScreen.PanelName).ClassListContains("orders-panel--hidden"), Is.True);
        }

        /// <summary>
        /// In a portrait phone Build, Research and Orders sit side by side in the dock: three dock widths and two gaps fit the 400 units less the
        /// padding, and the Orders button is one dock width wide (it covered the Research button).
        /// </summary>
        [Test]
        public void Dock_InPortrait_BuildResearchAndOrdersFitSideBySide()
        {
            string portrait = Rule("Common.uss", ".portrait");
            string root = Rule("Common.uss", ":root");
            int width = Pixels(portrait, "--dock-width");
            int gap = Pixels(root, "--sp-2");

            Assert.That((3 * width) + (2 * gap), Is.LessThanOrEqualTo(PortraitWidth - (2 * BasePadding)));
            Assert.That(Pixels(portrait, "--dock-next"), Is.EqualTo(width + gap), "Research starts one gap after Build");
            Assert.That(Rule("Orders.uss", ".orders-toggle"), Does.Contain("width: var(--dock-width)"));
        }

        /// <summary>The badge sits on the Orders button's corner, out of the flow, so it never lies over the button's word.</summary>
        [Test]
        public void Badge_SitsOnTheButtonsCorner()
        {
            string badge = Rule("Orders.uss", ".orders-badge");

            Assert.That(badge, Does.Contain("position: absolute"));
            Assert.That(badge, Does.Contain("top:").And.Contain("right:"));
        }

        /// <summary>Every button look the board names (<c>btn--…</c>, in its layouts and its code) is one <c>Common.uss</c> defines.</summary>
        [Test]
        public void Buttons_UseOnlyTheLooksCommonDefines()
        {
            string common = WithoutComments(Read("Common.uss"));
            string code = File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Presentation", "Orders", "OrdersScreen.cs"));

            foreach (string text in new[] { Read("Orders.uxml"), Read("OrderCard.uxml"), code })
            {
                foreach (Match look in Regex.Matches(text, @"\bbtn--[a-z]+"))
                {
                    Assert.That(Regex.IsMatch(common, @"\." + Regex.Escape(look.Value) + @"\s*[{,:]"), Is.True, look.Value + " is not in Common.uss");
                }
            }
        }

        /// <summary>
        /// The card's buttons carry no dock look (<c>btn--dock</c> grows with the dock in portrait), and a portrait sheet is as tall as its cards
        /// instead of reaching down to the dock with empty parchment.
        /// </summary>
        [Test]
        public void Card_HasNoDockLook_AndThePortraitSheetIsAsTallAsItsCards()
        {
            Assert.That(Read("OrderCard.uxml"), Does.Not.Contain("btn--dock"));
            Assert.That(Rule("Orders.uss", ".portrait .orders-panel"), Does.Contain("flex-grow: 0"));
        }

        /// <summary>The text of a file of the UI folder.</summary>
        private static string Read(string name) => File.ReadAllText(Path.Combine(UiFolder, name));

        /// <summary>The text of a stylesheet without its comments, which may name a size or a class in words.</summary>
        private static string WithoutComments(string text) => Regex.Replace(text, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);

        /// <summary>The body of the first rule of <paramref name="stylesheet"/> whose selector is exactly <paramref name="selector"/>; fails when there is none.</summary>
        private static string Rule(string stylesheet, string selector)
        {
            Match match = Regex.Match(WithoutComments(Read(stylesheet)), @"(^|\})\s*" + Regex.Escape(selector) + @"\s*\{([^}]*)\}");
            Assert.That(match.Success, Is.True, stylesheet + " has no rule " + selector);
            return match.Groups[2].Value;
        }

        /// <summary>The number of pixels of <paramref name="property"/> in a rule body (<c>width: 80px</c> gives 80); fails when it is not there.</summary>
        private static int Pixels(string ruleBody, string property)
        {
            Match match = Regex.Match(ruleBody, @"(^|[;\s])" + Regex.Escape(property) + @"\s*:\s*(\d+)px");
            Assert.That(match.Success, Is.True, property + " in { " + ruleBody + " }");
            return int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
        }

        /// <summary>The layout at <paramref name="path"/> under Resources, cloned.</summary>
        private static VisualElement Layout(string path)
        {
            var asset = Resources.Load<VisualTreeAsset>(path);
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/" + path + ".uxml is missing");
            return asset.Instantiate();
        }
    }
}
