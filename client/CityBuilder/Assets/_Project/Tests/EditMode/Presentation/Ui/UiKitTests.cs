#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Ui
{
    /// <summary>
    /// The UI kit (CR-0014): every kit template loads, clones and holds the named parts a view looks up; <c>Common.uss</c> defines every kit block and size
    /// token; and the helpers show and hide by the shared class, work out a progress bar's percent and set its fill.
    /// </summary>
    public sealed class UiKitTests
    {
        /// <summary>The parts each template must hold, by name and type: what a view will look up after cloning it.</summary>
        private static readonly Dictionary<string, (string Name, System.Type Type)[]> Parts = new Dictionary<string, (string, System.Type)[]>
        {
            [UiKit.SheetHeader] = new[] { (UiKit.TitleName, typeof(Label)), (UiKit.CloseName, typeof(Button)) },
            [UiKit.ActionBar] = new[]
            {
                (UiKit.PromptName, typeof(Label)), (UiKit.DetailName, typeof(Label)), (UiKit.HintName, typeof(Label)),
                (UiKit.ButtonsName, typeof(VisualElement)),
            },
            [UiKit.Dialog] = new[] { (UiKit.TitleName, typeof(Label)), (UiKit.TextName, typeof(Label)), (UiKit.ButtonsName, typeof(VisualElement)) },
            [UiKit.Stepper] = new[] { (UiKit.MinusName, typeof(Button)), (UiKit.ValueName, typeof(Label)), (UiKit.PlusName, typeof(Button)) },
            [UiKit.Progress] = new[] { (UiKit.FillName, typeof(VisualElement)) },
            [UiKit.GoodsRow] = new[] { (UiKit.IconName, typeof(VisualElement)), (UiKit.NameName, typeof(Label)), (UiKit.AmountName, typeof(Label)) },
            [UiKit.EmptyState] = new[] { (UiKit.TextName, typeof(Label)), (UiKit.ActionName, typeof(Button)) },
        };

        /// <summary>The kit's blocks (named block, block--variant, block__part) that <c>Common.uss</c> must define.</summary>
        private static readonly string[] Blocks =
        {
            "hidden", "layer", "layer--bottom", "layer--center", "sheet-header", "sheet-header__title", "dialog", "dialog__buttons", "card",
            "card--active", "card--locked", "card__head", "card__actions", "stepper", "stepper__value", "progress", "progress__fill", "progress--gold",
            "badge", "badge--inline", "pill", "pill--go", "pill--warn", "pill--stop", "pill--info", "goods-row", "goods-row__icon", "goods-row__name",
            "goods-row__amount", "goods-row--short", "action-bar", "action-bar__texts", "action-bar__buttons", "empty-state", "icon-sm", "icon-md",
            "icon-lg",
        };

        /// <summary>The size tokens of the kit that <c>Common.uss</c> must define, so a screen takes its sizes from them.</summary>
        private static readonly string[] SizeTokens =
        {
            "--icon-sm", "--icon-md", "--icon-lg", "--row-height", "--card-width", "--bar-width", "--dialog-width", "--badge-size", "--progress-height",
        };

        /// <summary>Every template loads from <c>Resources</c>, clones, and holds each part it promises with its type.</summary>
        [Test]
        public void EveryTemplate_ClonesWithItsParts()
        {
            Assert.That(UiKit.Templates, Has.Length.EqualTo(Parts.Count));
            foreach (string template in UiKit.Templates)
            {
                var asset = Resources.Load<VisualTreeAsset>(template);
                Assert.That(asset, Is.Not.Null, template + ".uxml is missing");
                VisualElement root = asset.Instantiate();
                foreach ((string name, System.Type type) in Parts[template])
                {
                    VisualElement? part = root.Q(name);
                    Assert.That(part, Is.Not.Null, template + " has no " + name);
                    Assert.That(type.IsInstanceOfType(part), Is.True, template + ": " + name + " is not a " + type.Name);
                }
            }
        }

        /// <summary>A template imports no stylesheet (the screen that clones it imports <c>Common.uss</c>) and starts with a comment that says what it is.</summary>
        [Test]
        public void EveryTemplate_ImportsNoStyle_AndSaysWhatItIs()
        {
            foreach (string template in UiKit.Templates)
            {
                string text = File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Resources", template + ".uxml"));
                Assert.That(text, Does.Not.Contain("<Style"), template);
                Assert.That(Regex.IsMatch(text, @"^\s*<ui:UXML[^>]*>\s*<!--"), Is.True, template + " starts with no comment");
            }
        }

        /// <summary><c>Common.uss</c> defines every kit block and every kit size token.</summary>
        [Test]
        public void TheSharedStylesheet_DefinesEveryBlockAndSizeToken()
        {
            string common = Regex.Replace(
                File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Resources", "UI", "Common.uss")), @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
            var defined = new HashSet<string>();
            foreach (Match css in Regex.Matches(Regex.Replace(common, @"\{[^}]*\}", "{}"), @"\.([a-zA-Z0-9_-]+)"))
            {
                defined.Add(css.Groups[1].Value);
            }

            foreach (string block in Blocks)
            {
                Assert.That(defined, Does.Contain(block), "Common.uss defines no ." + block);
            }

            foreach (string token in SizeTokens)
            {
                Assert.That(Regex.IsMatch(common, Regex.Escape(token) + @"\s*:\s*\d+px"), Is.True, "Common.uss defines no " + token);
            }
        }

        /// <summary>Hiding adds the shared class and showing takes it away, whatever the element had before.</summary>
        [Test]
        public void SetShown_TogglesTheSharedHiddenClass()
        {
            var element = new VisualElement();

            UiKit.SetShown(element, false);
            Assert.That(element.ClassListContains(UiKit.Hidden), Is.True);
            UiKit.SetShown(element, false);
            Assert.That(element.ClassListContains(UiKit.Hidden), Is.True);
            UiKit.SetShown(element, true);
            Assert.That(element.ClassListContains(UiKit.Hidden), Is.False);
        }

        /// <summary>The percent is whole, rounds down, stays between 0 and 100, and is 0 for a whole of zero or less.</summary>
        [TestCase(0, 100, 0)]
        [TestCase(1, 3, 33)]
        [TestCase(2, 3, 66)]
        [TestCase(3, 3, 100)]
        [TestCase(5, 3, 100)]
        [TestCase(-1, 3, 0)]
        [TestCase(1, 0, 0)]
        [TestCase(1, -5, 0)]
        [TestCase(3_000_000_000L, 6_000_000_000L, 50)]
        public void Percent_IsWholeAndClamped(long done, long total, int expected)
        {
            Assert.That(UiKit.Percent(done, total), Is.EqualTo(expected));
        }

        /// <summary>A progress bar's fill gets the percent as its width.</summary>
        [Test]
        public void SetProgress_SetsTheFillWidthInPercent()
        {
            VisualElement bar = UiKit.Add(UiKit.Progress, new VisualElement());

            UiKit.SetProgress(bar, 1, 4);

            Assert.That(bar.Q(UiKit.FillName).style.width.value, Is.EqualTo(Length.Percent(25)));
        }

        /// <summary>Adding a template puts its own root, with the template's class, under the parent.</summary>
        [Test]
        public void Add_PutsTheTemplateRootUnderTheParent()
        {
            var parent = new VisualElement();

            VisualElement stepper = UiKit.Add(UiKit.Stepper, parent);

            Assert.That(stepper.ClassListContains("stepper"), Is.True);
            Assert.That(stepper.parent, Is.Not.Null);
            Assert.That(parent.Q(UiKit.PlusName), Is.Not.Null);
        }
    }
}
