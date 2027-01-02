#nullable enable

using System.IO;
using CityBuilder.Client.Presentation.Hud;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The two layouts <c>HudView</c> loads by name (M0-49) hold the elements it looks up and take no pointer. It logs an error when an element
    /// is missing; this test finds a renamed element before a player does.
    /// </summary>
    public sealed class HudLayoutTests
    {
        /// <summary>Town identity and labour share the masthead, separate from the full-width inventory.</summary>
        [Test]
        public void Ledger_MastheadAndInventoryUseSeparateRows()
        {
            VisualElement root = Layout("UI/Hud");
            VisualElement head = root.Q("hud-masthead");
            Assert.That(head, Is.Not.Null);
            Assert.That(head.Q("hud-town"), Is.Not.Null);
            Assert.That(head.Q(HudView.NextEventName), Is.Not.Null);
            Assert.That(root.Q("hud-suggestion"), Is.Null);
            Assert.That(root.Q(HudView.EraName), Is.Null);
            Assert.That(root.Q(HudView.ConnectionTextName), Is.Null);
            Assert.That(head.Q(HudView.WorkersName), Is.Not.Null);
            Assert.That(head.Q(HudView.ChipListName), Is.Null);
            Assert.That(head.parent, Is.SameAs(root.Q(HudView.ChipListName).parent));
        }

        /// <summary>The HUD layout has the root, the chip row, the counters, the research bar, the research labels, the era badge and the connection indicator.</summary>
        [Test]
        public void HudLayout_HasEveryElementTheViewLooksUp()
        {
            VisualElement root = Layout("UI/Hud");

            foreach (string name in new[] { HudView.RootName, HudView.ChipListName, HudView.ResearchProgressName, HudView.ResearchIconName })
            {
                Assert.That(root.Q<VisualElement>(name), Is.Not.Null, name);
            }

            foreach (string name in new[]
            {
                HudView.WorkersName, HudView.BuildersName, HudView.ResearchNameName, HudView.ResearchTimeName, HudView.NextEventName,
            })
            {
                Assert.That(root.Q<Label>(name), Is.Not.Null, name);
            }
        }

        /// <summary>The chip layout has the chip and the four labels the view writes to.</summary>
        [Test]
        public void ChipLayout_HasTheChipAndItsLabels()
        {
            VisualElement root = Layout("UI/HudChip");

            Assert.That(root.Q<VisualElement>(HudView.ChipName), Is.Not.Null);
            foreach (string name in new[] { HudView.ChipIconName, HudView.ChipStockName, HudView.ChipCapName, HudView.ChipRateName })
            {
                Assert.That(root.Q<Label>(name), Is.Not.Null, name);
            }
        }

        /// <summary>
        /// The HUD is the kit's "chips over the map" (CR-0014-T2): a kit layer of dark chips; the counters' and the research's pictures the kit's
        /// shared HUD icon; the connection a dark pill with the kit's status dot; the running research's progress the kit's gold bar (it was a ring the
        /// view drew), hidden until a research runs; the resting box starts with the kit's hidden class.
        /// </summary>
        [Test]
        public void HudLayout_IsAKitLayer_OfDarkChips_WithTheKitsDotAndGoldBar()
        {
            VisualElement root = Layout("UI/Hud");

            Assert.That(root.Q(HudView.RootName).ClassListContains("layer"), Is.True);
            Assert.That(root.Q(HudView.RestingBoxName).ClassListContains(UiKit.Hidden), Is.True);
            foreach (string name in new[] { HudView.WorkersIconName, HudView.BuildersIconName, HudView.RestingIconName, HudView.ResearchIconName })
            {
                Assert.That(root.Q(name).ClassListContains("hud-icon"), Is.True, name);
                Assert.That(root.Q(name).parent.ClassListContains("chip-dark"), Is.True, name + " sits on a dark chip");
            }

            VisualElement about = Layout("UI/Settings").Q("about-panel");
            Assert.That(about.Q<Label>(HudView.EraName), Is.Not.Null);
            Assert.That(about.Q<Label>(HudView.ConnectionTextName), Is.Not.Null);
            VisualElement dot = about.Q<VisualElement>(HudView.ConnectionDotName);
            Assert.That(dot.ClassListContains("dot"), Is.True);
            Assert.That(dot.parent.ClassListContains("pill") && dot.parent.ClassListContains("pill--dark"), Is.True, "the connection is a dark pill");
            Assert.That((HudView.DotOkClass, HudView.DotPendingClass, HudView.DotProblemClass), Is.EqualTo(("dot--go", "dot--warn", "dot--stop")));

            VisualElement progress = root.Q(HudView.ResearchProgressName);
            Assert.That(progress.ClassListContains("progress") && progress.ClassListContains("progress--gold"), Is.True);
            Assert.That(progress.ClassListContains(UiKit.Hidden), Is.True, "no research runs before the first snapshot");
            Assert.That(progress.Q(className: UiKit.FillClass), Is.Not.Null);
        }

        /// <summary>An item chip is a kit dark chip, its picture the shared HUD icon.</summary>
        [Test]
        public void ChipLayout_IsAKitDarkChip_WithTheHudIcon()
        {
            VisualElement root = Layout("UI/HudChip");

            Assert.That(root.Q(HudView.ChipName).ClassListContains("chip-dark"), Is.True);
            Assert.That(root.Q(HudView.ChipIconName).ClassListContains("hud-icon"), Is.True);
        }

        /// <summary>The ring the view drew is gone, and the kit's new pieces are in the kit (the dot), so no HUD look lives only in <c>Hud.uss</c>.</summary>
        [Test]
        public void TheHudsDot_IsAKitBlock_AndHudUssHasNoRingOrDot()
        {
            string hud = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/UI/Hud.uss"));

            Assert.That(UiKit.Blocks, Does.Contain("dot").And.Contain("dot--go").And.Contain("dot--warn").And.Contain("dot--stop"));
            Assert.That(hud, Does.Not.Contain(".hud-ring").And.Not.Contain(".hud-dot"));
        }

        /// <summary>The research action is the only control in the HUD that takes the pointer.</summary>
        [TestCase("UI/Hud")]
        [TestCase("UI/HudChip")]
        public void EveryElementExceptResearch_IgnoresThePointer(string path)
        {
            foreach (VisualElement element in Layout(path).Query<VisualElement>().ToList())
            {
                // The template container that Instantiate wraps the tree in is not part of the layout file.
                if (element is TemplateContainer)
                {
                    continue;
                }

                PickingMode expected = element.name == "hud-open-research" ? PickingMode.Position : PickingMode.Ignore;
                Assert.That(element.pickingMode, Is.EqualTo(expected), element.name + " (" + element.GetType().Name + ")");
            }
        }

        /// <summary>Continue is the only dismissal and stays visible while the report scrolls.</summary>
        [Test]
        public void WelcomeBack_HasOneFixedContinueAction()
        {
            var root = Layout("UI/WelcomeBack");
            Assert.That(root.Q<Button>("welcome-x"), Is.Null);
            var button = root.Q<Button>("welcome-continue");
            Assert.That(button, Is.Not.Null);
            Assert.That(button.ClassListContains("btn--primary"), Is.True);
            Assert.That(button.ClassListContains(UiKit.Hidden), Is.False);
            Assert.That(button.GetFirstAncestorOfType<ScrollView>(), Is.Null);
            Assert.That(root.Query<Button>().ToList(), Has.Count.EqualTo(1));
        }

        /// <summary>Each user-dismissable page or tool keeps its X outside the scroll content.</summary>
        [TestCase("BuildMenu", "build-close")]
        [TestCase("Research", "research-close")]
        [TestCase("Orders", "orders-close")]
        [TestCase("Inspector", "inspector-close")]
        [TestCase("Settings", "about-close")]
        [TestCase("Settings", "settings-close")]
        [TestCase("RouteEditor", "route-close")]
        [TestCase("Chronicle", "chronicle-close")]
        [TestCase("ReenergizePrompt", "reenergize-x")]
        [TestCase("TownDialog", "town-x")]
        [TestCase("RoadBar", "road-x")]
        [TestCase("PlacementBar", "placement-x")]
        [TestCase("TripBar", "trip-x")]
        public void Close_InFixedHeader(string layout, string name)
        {
            var button = Layout("UI/" + layout).Q<Button>(name);
            Assert.That(button, Is.Not.Null);
            Assert.That(button.ClassListContains("glyph-close"), Is.True);
            Assert.That(button.ClassListContains(UiKit.Hidden), Is.False);
            Assert.That(button.GetFirstAncestorOfType<ScrollView>(), Is.Null);
        }

        /// <summary>Loads the layout at <paramref name="path"/> from <c>Resources</c> and builds its tree.</summary>
        private static VisualElement Layout(string path)
        {
            var asset = Resources.Load<VisualTreeAsset>(path);
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/" + path + ".uxml is missing");
            return asset.Instantiate();
        }
    }
}
