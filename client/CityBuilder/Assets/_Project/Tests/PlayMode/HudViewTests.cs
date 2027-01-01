#nullable enable

using System.Collections;
using System.Collections.Generic;
using System.IO;
using CityBuilder.Client.Core;
using CityBuilder.Client.Net;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Chronicle;
using CityBuilder.Client.Presentation.Hud;
using CityBuilder.Client.Presentation.Localization;
using CityBuilder.Client.Presentation.Tutorial;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Simulation;
using CityBuilder.Simulation.Content;
using CityBuilder.Simulation.State;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace CityBuilder.Client.Tests.PlayMode
{
    /// <summary>
    /// The HUD in a running scene (M0-49): given the real content and a city, one chip per item with the model's texts, the counters, the era badge,
    /// the research labels and the connection dot follow the model when it changes, and nothing on the HUD takes the pointer.
    /// </summary>
    public sealed class HudViewTests
    {
        /// <summary>The object the HUD is made under.</summary>
        private GameObject _host = null!;

        /// <summary>The real content of the fixtures.</summary>
        private GameContent _content = null!;

        /// <summary>The HUD under test, with its elements found (after the first frame).</summary>
        private HudView _hud = null!;

        /// <summary>The town page shares the gear document, separate from the passive inventory.</summary>
        private SettingsScreen _pages = null!;

        /// <summary>Before each test: loads the content and makes a HUD for a new game's city; waits a frame so <c>Start</c> finds the elements.</summary>
        [UnitySetUp]
        public IEnumerator CreateHud()
        {
            string json = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Tests/Fixtures/content.json"));
            ContentResponseDto dto = new ApiJson().Deserialize<ContentResponseDto>(json)!;
            GameContentResult built = GameContentFactory.Create(ContentMapper.ToData(dto));
            Assert.That(built.IsValid, Is.True);
            _content = built.Content!;
            _host = new GameObject("Test HUD host");
            HudView? hud = HudView.Create(_host.transform, new HudModel(_content, City(0, 700, null), ConnectionState.Connected));
            Assert.That(hud, Is.Not.Null, "the HUD's assets must be found under Resources");
            _hud = hud!;
            _pages = SettingsScreen.Create(_host.transform, new SettingsModel(new InMemorySettingsStore()), _hud.Model)!;
            yield return null;
        }

        /// <summary>After each test: destroys the HUD.</summary>
        [TearDown]
        public void DestroyHud()
        {
            Object.DestroyImmediate(_host);
        }

        /// <summary>A city of Era I at <paramref name="clock"/> with a cottage and <paramref name="coins"/> in the purse (no goods; CR-0008).</summary>
        private static CityState City(long clock, long coins, ActiveResearch? research)
        {
            var buildings = new List<Building>
            {
                new Building(1, new BuildingTypeId("house"), 0, 0, 1, 0, BuildingPhase.Idle, 0, null, 0, 0, 0, 0),
            };
            return new CityState(clock, 1, 2, coins, buildings, new List<ResearchId>(), research);
        }

        /// <summary>The chip elements on the screen, in order.</summary>
        private List<VisualElement> Chips() => _hud.Root!.Query<VisualElement>(HudView.ChipName).ToList();

        /// <summary>Mobile keeps the tutorial text while only desktop shows the pointing glove.</summary>
        [Test]
        public void TutorialPointer_OnlyVisibleOnDesktop()
        {
            var city = CityFactory.CreateStarterCity(_content);
            var chapter = new ChronicleSnapshot(1, System.Array.Empty<GoalProgress>());
            var model = TutorialGuideModel.Create(_content, city, chapter, tutorialSkipped: false);
            Assert.That(model.ShowsBanner, Is.True);
            Assert.That(TutorialOverlay.ShouldShowPointer(model, mobile: false), Is.True);
            Assert.That(TutorialOverlay.ShouldShowPointer(model, mobile: true), Is.False);
        }

        /// <summary>The tutorial moves its noninteractive outline when a real HUD control moves and hides it when disabled.</summary>
        [UnityTest]
        public IEnumerator TutorialOutline_FollowsTheControlAndLeavesItTappable()
        {
            TutorialOverlay overlay = TutorialOverlay.Create(_host.transform)!;
            var chapter = new ChronicleSnapshot(1, System.Array.Empty<GoalProgress>());
            overlay.Show(TutorialGuideModel.Create(_content, CityFactory.CreateStarterCity(_content), chapter, tutorialSkipped: false));
            var target = new Button { name = "tutorial-test-target" };
            target.style.position = Position.Absolute;
            target.style.left = 80;
            target.style.top = 120;
            target.style.width = 124;
            target.style.height = 36;
            _hud.Root!.Add(target);
            yield return null;
            yield return null;

            VisualElement root = overlay.GetComponent<UIDocument>().rootVisualElement;
            VisualElement outline = root.Q(TutorialOverlay.PointerWrapName);
            overlay.Present("tutorial.action.build_open", target);
            yield return null;

            float firstX = outline.worldBound.x;
            Assert.That(outline.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(outline.pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(target.panel.Pick(target.worldBound.center), Is.SameAs(target));

            target.style.left = 128;
            yield return null;
            overlay.Present("tutorial.action.build_open", target);
            yield return null;

            Assert.That(outline.worldBound.x - firstX, Is.EqualTo(48f).Within(1f));
            target.SetEnabled(false);
            overlay.Present("tutorial.action.build_open", target);
            yield return null;
            Assert.That(outline.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        /// <summary>The popup leaves room for the town, text, portrait and touch control at both phone widths.</summary>
        [UnityTest]
        public IEnumerator TutorialDialogue_FitsPhoneAndClearsPortrait()
        {
            Language original = Loc.CurrentLanguage;
            try
            {
                foreach (Language language in new[] { Language.En, Language.Ru })
                {
                    Loc.SetLanguage(language);
                    TutorialOverlay overlay = TutorialOverlay.Create(_host.transform)!;
                    var chapter = new ChronicleSnapshot(1, System.Array.Empty<GoalProgress>());
                    VisualElement root = overlay.GetComponent<UIDocument>().rootVisualElement.Q(TutorialOverlay.RootName);
                    overlay.Show(TutorialGuideModel.Create(_content, CityFactory.CreateStarterCity(_content), chapter, tutorialSkipped: false));
                    foreach (int width in new[] { 889, 866, 400 })
                    {
                        root.style.width = width;
                        root.style.height = width == 400 ? 866 : 400;
                        yield return null;
                        foreach (bool compact in new[] { false, true })
                        {
                            overlay.Present("tutorial.action.staff_unavailable", compact: compact,
                                line: Loc.Get("tutorial.dialogue.delivery_source"), speaker: AdvisorId.Courier);
                            yield return null;
                            yield return null;

                            AssertDialogueFits(root, width);
                        }
                    }

                    Object.DestroyImmediate(overlay.gameObject);
                }
            }
            finally
            {
                Loc.SetLanguage(original);
            }
        }

        /// <summary>Checks the measured portrait, text and touch target in the localized dialogue.</summary>
        private static void AssertDialogueFits(VisualElement root, int width)
        {
            VisualElement banner = root.Q(TutorialOverlay.BannerName);
            VisualElement portrait = root.Q(TutorialOverlay.PortraitName);
            Button dismiss = root.Q<Button>(TutorialOverlay.DismissName);
            Assert.That(dismiss.text, Is.EqualTo(Loc.Get("tutorial.dismiss")));
            AssertInside(banner, root);
            AssertInside(portrait, banner);
            AssertInside(dismiss, banner);
            Assert.That(dismiss.worldBound.height, Is.GreaterThanOrEqualTo(32f));
            if (width > 400)
            {
                Assert.That(banner.worldBound.width, Is.LessThan(width * 0.62f));
                Assert.That(banner.worldBound.height, Is.LessThan(180f));
            }

            foreach (string name in new[] { TutorialOverlay.AdvisorNameElement, TutorialOverlay.LineName, TutorialOverlay.HintName })
            {
                VisualElement text = root.Q(name);
                AssertInside(text, banner);
                Assert.That(text.worldBound.xMin, Is.GreaterThanOrEqualTo(portrait.worldBound.xMax + 6f), name);
                Assert.That(text.worldBound.Overlaps(dismiss.worldBound), Is.False, name);
            }
        }

        /// <summary>A low target lifts the guide below the stacked town header in portrait.</summary>
        [UnityTest]
        public IEnumerator TutorialDialogue_ClearsPortraitInventory()
        {
            TutorialOverlay overlay = TutorialOverlay.Create(_host.transform)!;
            var chapter = new ChronicleSnapshot(1, System.Array.Empty<GoalProgress>());
            overlay.Show(TutorialGuideModel.Create(_content, CityFactory.CreateStarterCity(_content), chapter, tutorialSkipped: false));
            VisualElement root = overlay.GetComponent<UIDocument>().rootVisualElement.Q(TutorialOverlay.RootName);
            root.style.width = _hud.Root!.style.width = 400;
            root.style.height = _hud.Root.style.height = 866;
            var target = new Button();
            target.style.position = Position.Absolute;
            target.style.bottom = 8;
            target.style.left = 8;
            target.style.width = 120;
            target.style.height = 40;
            _hud.Root.Add(target);
            PanelSettings settings = overlay.GetComponent<UIDocument>().panelSettings;
            RenderTexture previous = settings.targetTexture;
            RenderTexture phone = RenderTexture.GetTemporary(400, 866);
            try
            {
                settings.targetTexture = phone;
                yield return null;
                yield return null;
                overlay.Present("tutorial.action.build_open", target);
                yield return null;
                yield return null;
                Rect popup = root.Q(TutorialOverlay.BannerName).worldBound;
                Assert.That(popup.yMax, Is.LessThan(target.worldBound.yMin));
                Assert.That(popup.yMin, Is.GreaterThanOrEqualTo(_hud.Root.Q("hud-panel").worldBound.yMax));
            }
            finally
            {
                settings.targetTexture = previous;
                RenderTexture.ReleaseTemporary(phone);
            }
        }

        /// <summary>Keep the active ledger column visible when the guide moves from the list to its detail action.</summary>
        [UnityTest]
        public IEnumerator TutorialDialogue_LeavesTheTargetColumnFree()
        {
            TutorialOverlay overlay = TutorialOverlay.Create(_host.transform)!;
            var chapter = new ChronicleSnapshot(1, System.Array.Empty<GoalProgress>());
            overlay.Show(TutorialGuideModel.Create(_content, CityFactory.CreateStarterCity(_content), chapter, tutorialSkipped: false));
            UIDocument document = overlay.GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement.Q(TutorialOverlay.RootName);
            // The batch Editor viewport can be narrower than the right column. Size the shared panel too.
            PanelSettings settings = document.panelSettings;
            RenderTexture previous = settings.targetTexture;
            RenderTexture phone = RenderTexture.GetTemporary(866, 400);
            try
            {
                settings.targetTexture = phone;
                var target = new Button();
                target.style.position = Position.Absolute;
                target.style.top = 154;
                target.style.width = 145;
                target.style.height = 40;
                _hud.Root!.Add(target);
                foreach (int left in new[] { 20, 625 })
                {
                    target.style.left = left;
                    yield return null;
                    yield return null;
                    AssertInside(target, target.panel.visualTree);
                    overlay.Present("tutorial.action.build_pick", target, compact: true);
                    yield return null;
                    yield return null;
                    Assert.That(root.Q(TutorialOverlay.PointerWrapName).resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                    Assert.That(root.Q(TutorialOverlay.PointerName).resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                    Assert.That(root.Q(TutorialOverlay.PointerFallbackName).resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                    Rect popup = root.Q(TutorialOverlay.BannerName).worldBound;
                    Assert.That(left == 20 ? popup.xMin > target.worldBound.xMax : popup.xMax < target.worldBound.xMin, Is.True);
                }
            }
            finally
            {
                settings.targetTexture = previous;
                RenderTexture.ReleaseTemporary(phone);
            }
        }

        /// <summary>Only the backing reaches the edges. Tools share the research row even with asymmetric cutouts.</summary>
        [UnityTest]
        public IEnumerator Header_FillsEdgesAndAlignsToolsInsideInsets()
        {
            VisualElement root = _hud.Root!;
            VisualElement tools = _pages.Root!;
            foreach (VisualElement document in new[] { root, tools })
            {
                document.style.width = 866;
                document.style.height = 400;
            }

            yield return null;
            yield return null;
            foreach (VisualElement layer in new[] { root.Q(HudView.RootName), tools.Q(SettingsScreen.RootName) })
            {
                layer.style.paddingLeft = 36;
                layer.style.paddingRight = 24;
                layer.style.paddingTop = 18;
            }

            yield return null;
            yield return null;
            VisualElement surface = root.Q("hud-surface");
            Assert.That(surface, Is.Not.Null);
            Assert.That(surface.worldBound.xMin, Is.EqualTo(root.worldBound.xMin).Within(1));
            Assert.That(surface.worldBound.xMax, Is.EqualTo(root.worldBound.xMax).Within(1));
            Assert.That(surface.worldBound.yMin, Is.EqualTo(root.worldBound.yMin).Within(1));
            Assert.That(surface.worldBound.yMax, Is.EqualTo(root.Q("hud-chips").worldBound.yMax).Within(1));
            Assert.That(Chips()[0].worldBound.xMin, Is.GreaterThanOrEqualTo(root.worldBound.xMin + 35));
            Rect research = root.Q(HudView.ResearchNameName).worldBound;
            foreach (string key in new[] { "about-toggle", "settings-toggle" })
            {
                Rect button = tools.Q(key).worldBound;
                Assert.That(button.center.y, Is.EqualTo(research.center.y).Within(1), key);
                Assert.That(button.xMin, Is.GreaterThan(research.xMax), key);
                Assert.That(button.xMax, Is.LessThanOrEqualTo(root.worldBound.xMax - 23), key);
            }
        }

        /// <summary>Turning a phone over swaps the notch without resizing the landscape panel.</summary>
        [UnityTest]
        public IEnumerator Header_MovesPaddingWhenOnlyTheCutoutChanges()
        {
            var layer = new VisualElement();
            layer.style.width = 800;
            layer.style.height = 400;
            _hud.Root!.Add(layer);
            yield return null;
            var area = new Rect(Screen.width / 10f, 0, Screen.width * 0.9f, Screen.height);
            UiRoot.BindAndPadBySafeArea(layer, 8, () => area);
            yield return null;
            Assert.That(layer.resolvedStyle.paddingLeft, Is.EqualTo(88).Within(1));
            area.x = 0;
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.That(layer.resolvedStyle.paddingLeft, Is.EqualTo(8).Within(1));
            Assert.That(layer.resolvedStyle.paddingRight, Is.EqualTo(88).Within(1));
        }

        /// <summary>Stock changes never move the smaller rate off the second line or outside its cell.</summary>
        [UnityTest]
        public IEnumerator Inventory_KeepsStockAboveTheSmallerRate()
        {
            _hud.Root!.style.width = 866;
            _hud.Root.style.height = 400;
            foreach (long amount in new long[] { 9999, long.MaxValue, 0 })
            {
                _hud.Model!.Update(City(0, amount, null), ConnectionState.Connected);
                Label rate = Chips()[0].Q<Label>(HudView.ChipRateName);
                rate.text = "−9999.9/h";
                yield return null;
                yield return null;
                VisualElement chip = Chips()[0];
                Rect icon = chip.Q(HudView.ChipIconName).worldBound;
                Label stock = chip.Q<Label>(HudView.ChipStockName);
                Assert.That(icon.xMax, Is.LessThanOrEqualTo(stock.worldBound.xMin));
                Assert.That(stock.worldBound.xMin, Is.EqualTo(rate.worldBound.xMin).Within(1));
                Assert.That(rate.worldBound.center.y - stock.worldBound.center.y, Is.InRange(10f, 16f));
                Assert.That(rate.resolvedStyle.fontSize, Is.LessThan(stock.resolvedStyle.fontSize));
                AssertInside(stock, chip);
                AssertInside(rate, chip);
            }
        }

        /// <summary>All inventory and masthead pictures occupy the same square, independently of touch size.</summary>
        [UnityTest]
        public IEnumerator Header_UsesEqualIconsAtBothWidths()
        {
            VisualElement root = _hud.Root!;
            VisualElement tools = _pages.Root!;
            UiKit.SetShown(root.Q(HudView.RestingBoxName), true);
            foreach (int width in new[] { 866, 400 })
            {
                foreach (VisualElement document in new[] { root, tools })
                {
                    document.style.width = width;
                    document.style.height = width == 400 ? 860 : 400;
                }

                yield return null;
                yield return null;
                foreach (string name in new[] { HudView.WorkersIconName, HudView.BuildersIconName, HudView.RestingIconName, HudView.ResearchIconName })
                {
                    AssertHudIcon(root.Q(name));
                }

                foreach (VisualElement chip in Chips())
                {
                    AssertHudIcon(chip.Q(HudView.ChipIconName));
                }

                foreach (string name in new[] { "about", "settings" })
                {
                    VisualElement button = tools.Q(name + "-toggle");
                    VisualElement icon = button.Q(name + "-icon");
                    Assert.That(icon, Is.Not.Null, name);
                    AssertHudIcon(icon);
                    AssertInside(icon, button);
                    Assert.That(button.ClassListContains("btn--round"), Is.True, name);
                    Assert.That(button.worldBound.width, Is.EqualTo(32).Within(1), name);
                    Assert.That(button.worldBound.height, Is.EqualTo(32).Within(1), name);
                }
            }
        }

        /// <summary>Measures the shared HUD icon box in panel units.</summary>
        private static void AssertHudIcon(VisualElement icon)
        {
            Assert.That(icon.worldBound.width, Is.EqualTo(21.6f).Within(1), icon.name);
            Assert.That(icon.worldBound.height, Is.EqualTo(21.6f).Within(1), icon.name);
        }

        /// <summary>Checks that a visual box stays inside its allocated area, allowing panel rounding.</summary>
        private static void AssertInside(VisualElement element, VisualElement container)
        {
            Rect box = element.worldBound;
            Rect area = container.worldBound;
            Assert.That(box.xMin, Is.GreaterThanOrEqualTo(area.xMin - 1), element.name);
            Assert.That(box.xMax, Is.LessThanOrEqualTo(area.xMax + 1), element.name);
            Assert.That(box.yMin, Is.GreaterThanOrEqualTo(area.yMin - 1), element.name);
            Assert.That(box.yMax, Is.LessThanOrEqualTo(area.yMax + 1), element.name);
        }

        /// <summary>Both new and existing text share half the extra leading of the bundled PT Serif face.</summary>
        [UnityTest]
        public IEnumerator SharedText_UsesHalfLeadingForWrappedAndExplicitLines()
        {
            VisualElement root = _hud.Root!.Q(HudView.RootName);
            var label = new Label("Ёжик\nЩука");
            label.AddToClassList("t-body");
            root.Add(label);
            yield return null;
            yield return null;
            foreach (Label text in new[] { label, root.Q<Label>(HudView.TownName) })
            {
                var font = text.resolvedStyle.unityFontDefinition.fontAsset;
                Assert.That(font, Is.Not.Null, text.name);
                var face = font.faceInfo;
                Assert.That(face.lineHeight / face.pointSize, Is.EqualTo(1.1625f).Within(0.03f));
            }
        }

        /// <summary>All inventory cells share one line at portrait width and the two reported landscape widths.</summary>
        [UnityTest]
        public IEnumerator Inventory_KeepsOneLineWhenResizing()
        {
            VisualElement root = _hud.Root!;
            VisualElement panel = root.Q("hud-panel");
            VisualElement strip = root.Q(HudView.ChipListName);
            foreach (int width in new[] { 400, 729, 730, 866, 400 })
            {
                root.style.width = width;
                root.style.height = width == 400 ? 860 : 400;
                yield return null;
                yield return null;

                var chips = Chips();
                Assert.That(chips.Count, Is.EqualTo(8));
                float edge = strip.worldBound.xMin;
                foreach (VisualElement chip in chips)
                {
                    Assert.That(chip.worldBound.yMin, Is.EqualTo(strip.worldBound.yMin).Within(1), "wrap at " + width);
                    Assert.That(chip.worldBound.xMin, Is.EqualTo(edge).Within(1));
                    Assert.That(chip.worldBound.width, Is.EqualTo(strip.worldBound.width / chips.Count).Within(1));
                    edge = chip.worldBound.xMax;
                    foreach (string field in new[] { HudView.ChipIconName, HudView.ChipStockName, HudView.ChipRateName })
                    {
                        Rect box = chip.Q(field).worldBound;
                        Assert.That(box.width, Is.GreaterThan(0), field);
                        Assert.That(box.xMin, Is.GreaterThanOrEqualTo(chip.worldBound.xMin - 1), field);
                        Assert.That(box.xMax, Is.LessThanOrEqualTo(edge + 1), field);
                    }
                }

                Assert.That(edge, Is.EqualTo(strip.worldBound.xMax).Within(1));
                Assert.That(panel.worldBound.height, Is.LessThanOrEqualTo(width == 400 ? 97 : 65));
                Assert.That(strip.worldBound.yMax, Is.EqualTo(panel.worldBound.yMax).Within(1));
            }
        }

        /// <summary>The book uses the approved serif family for both text and emphasis, with its licence available.</summary>
        [Test]
        public void BookTypography_UsesLicensedSerifForCopyAndNumbers()
        {
            string folder = Path.Combine(Application.dataPath, "_Project/Resources/UI");
            string kit = File.ReadAllText(Path.Combine(folder, "Common.uss"));
            Assert.That(kit, Does.Contain("Fonts/PTSerif-Regular.ttf").And.Contain("Fonts/PTSerif-Bold.ttf"));
            Assert.That(File.ReadAllText(Path.Combine(folder, "Fonts/OFL-PTSerif.txt")), Does.Contain("ParaType"));
            foreach (string file in Directory.GetFiles(folder, "*.uss", SearchOption.AllDirectories))
            {
                Assert.That(File.ReadAllText(file), Does.Not.Contain("Fonts/Nunito-").And.Not.Contain("Fonts/font_display.ttf"), file);
            }
        }

        /// <summary>When a stock grows beyond the fixed column, its full text stays within its own cell.</summary>
        [UnityTest]
        public IEnumerator LongStock_RemainsInsideItsCell()
        {
            _hud.Model!.Update(City(0, long.MaxValue, null), ConnectionState.Connected);
            yield return null;
            yield return null;
            var chip = Chips()[0];
            Label stock = chip.Q<Label>(HudView.ChipStockName);
            Assert.That(stock.text, Is.EqualTo("9223372036854775807"));
            Assert.That(stock.worldBound.xMin, Is.GreaterThanOrEqualTo(chip.worldBound.xMin - 1));
            Assert.That(stock.worldBound.xMax, Is.LessThanOrEqualTo(chip.worldBound.xMax + 1));
            Assert.That(stock.worldBound.width, Is.GreaterThan(0));
            Vector2 size = stock.MeasureTextSize(stock.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            Assert.That(size.x * stock.resolvedStyle.scale.value.x, Is.LessThanOrEqualTo(stock.worldBound.width + 1));
        }

        /// <summary>There is one chip per item, each with its icon, stock and (for a capped item) cap and rate.</summary>
        [Test]
        public void Chips_ShowTheItems()
        {
            List<VisualElement> chips = Chips();

            Assert.That(chips.Count, Is.EqualTo(8), "the eight goods of Era I, the purse first (M1-02)");
            Assert.That(chips[0].Q<Label>(HudView.ChipStockName).text, Is.EqualTo("700"));
            Assert.That(chips[0].Q<Label>(HudView.ChipCapName).ClassListContains(UiKit.Hidden), Is.True);
            Assert.That(chips[1].Q<Label>(HudView.ChipStockName).text, Is.EqualTo("0"), "a new city has no goods (CR-0008 D2)");
            Assert.That(chips[1].Q<Label>(HudView.ChipCapName).ClassListContains(UiKit.Hidden), Is.True, "no city-wide cap (CR-0008)");
            Assert.That(chips[1].Q<Label>(HudView.ChipRateName).text, Is.EqualTo("0/h"));
        }

        /// <summary>Each chip shows the picture of its item (coins, logs, planks) instead of the item's first letter.</summary>
        [Test]
        public void Chips_ShowThePictureOfTheirItem()
        {
            List<VisualElement> chips = Chips();

            for (int index = 0; index < chips.Count; index++)
            {
                var icon = chips[index].Q<Label>(HudView.ChipIconName);
                Texture2D expected = UiIcons.ForItem(_hud.Model!.Chips[index].Item)!;

                Assert.That(expected, Is.Not.Null);
                Assert.That(icon.style.backgroundImage.value.texture, Is.SameAs(expected), icon.name + " " + index);
                Assert.That(icon.text, Is.Empty, "the letter shows only when there is no picture");
                Assert.That(icon.ClassListContains(HudView.ChipIconPictureClass), Is.True);
            }
        }

        /// <summary>The workers, the builders and the research have their pictures.</summary>
        [Test]
        public void WorkersBuildersAndResearch_ShowTheirPictures()
        {
            VisualElement root = _hud.Root!;

            Assert.That(root.Q<VisualElement>(HudView.WorkersIconName).style.backgroundImage.value.texture, Is.SameAs(UiIcons.Workers));
            Assert.That(root.Q<VisualElement>(HudView.BuildersIconName).style.backgroundImage.value.texture, Is.SameAs(UiIcons.Builders));
            Assert.That(root.Q<VisualElement>(HudView.ResearchIconName).style.backgroundImage.value.texture, Is.SameAs(UiIcons.Research));
            Assert.That(UiIcons.Workers, Is.Not.Null);
        }

        /// <summary>The counters, the era badge and the connection indicator carry the model's words.</summary>
        [Test]
        public void Counters_Era_AndConnection_ShowTheModel()
        {
            VisualElement root = _hud.Root!;

            Assert.That(root.Q<Label>(HudView.WorkersName).text, Is.EqualTo("4 / 4"));
            Assert.That(root.Q<Label>(HudView.BuildersName).text, Is.EqualTo("0 / 2"));
            Assert.That(_pages.Root!.Q<Label>(HudView.EraName).text, Is.EqualTo("Early Middle Ages"));
            Assert.That(_pages.Root!.Q<Label>(HudView.ConnectionTextName).text, Is.EqualTo("Online"));
            Assert.That(_pages.Root!.Q<VisualElement>(HudView.ConnectionDotName).ClassListContains(HudView.DotOkClass), Is.True);
            Assert.That(root.Q<Label>(HudView.ResearchNameName).text, Is.EqualTo("No research"));
            Assert.That(root.Q<Label>(HudView.ResearchTimeName).ClassListContains(UiKit.Hidden), Is.True);
            Assert.That(root.Q(HudView.ResearchProgressName).ClassListContains(UiKit.Hidden), Is.True, "no bar without a research");
        }

        /// <summary>The pages reuse the same paper and only one HUD surface draws the leather grain.</summary>
        [UnityTest]
        public IEnumerator BookSurfaces_ReusePaperAndLeaveGlyphsVisible()
        {
            _pages.SetAboutOpen(true);
            yield return null;
            var root = _pages.Root!;
            var paper = root.Q("about-panel").style.backgroundImage.value.texture;
            Assert.That(paper, Is.Not.Null);
            Assert.That(root.Q("settings-panel").style.backgroundImage.value.texture, Is.SameAs(paper));
            VisualElement hud = _hud.Root!;
            var leather = hud.Q("hud-surface").style.backgroundImage.value.texture;
            Assert.That(leather, Is.Not.Null.And.Not.SameAs(paper));
            Assert.That(hud.Q("hud-panel").style.backgroundImage.value.texture, Is.Null);
            Assert.That(hud.Q("hud-chips").style.backgroundImage.value.texture, Is.Null);
            Assert.That(root.Q("about-toggle").style.backgroundImage.value.texture, Is.Not.Null);
            Assert.That(root.Q("about-close").resolvedStyle.backgroundImage.texture, Is.Not.Null.And.Not.SameAs(paper));
            _pages.SetOpen(true);
            Assert.That(_pages.AboutOpen, Is.False);
            Assert.That(root.Q("about-panel").ClassListContains(UiKit.Hidden), Is.True);
        }

        /// <summary>Long state labels share a phone row without pushing the clock into the inventory or past the edge.</summary>
        [UnityTest]
        public IEnumerator BusyTown_KeepsResearchInsideTheMasthead()
        {
            VisualElement root = _hud.Root!;
            VisualElement row = root.Q("hud-state");
            row.style.maxWidth = 380;
            _hud.Model!.Update(City(450, 900, new ActiveResearch(new ResearchId("sharp_axes"), 0, 1800)), ConnectionState.Connected);
            root.Q<Label>(HudView.WorkersName).text = "34 / 48";
            root.Q<Label>(HudView.BuildersName).text = "2 / 3 · 1 в очереди";
            root.Q<Label>(HudView.RestingName).text = "3 гонца отдыхают";
            UiKit.SetShown(root.Q(HudView.RestingBoxName), true);
            root.Q<Label>(HudView.ResearchNameName).text = "Каменное зодчество";
            yield return null;
            yield return null;

            foreach (string field in new[] { HudView.BuildersName, HudView.RestingName, HudView.ResearchNameName, HudView.ResearchTimeName })
            {
                Rect bounds = root.Q(field).worldBound;
                Assert.That(bounds.width, Is.GreaterThan(15f), field);
                Assert.That(bounds.yMax, Is.LessThanOrEqualTo(row.worldBound.yMax + 1), field);
                Assert.That(bounds.xMax, Is.LessThanOrEqualTo(row.worldBound.xMax + 1), field);
            }
        }

        /// <summary>Long labels stay in separate masthead boxes when the inset swaps sides or the masthead stacks.</summary>
        [UnityTest]
        public IEnumerator BusyTown_KeepsTheMastheadInsideBothCutouts()
        {
            VisualElement root = _hud.Root!;
            VisualElement tools = _pages.Root!;
            VisualElement layer = root.Q(HudView.RootName);
            VisualElement toolLayer = tools.Q(SettingsScreen.RootName);
            _hud.Model!.Update(City(450, 900, new ActiveResearch(new ResearchId("sharp_axes"), 0, 1800)), ConnectionState.Connected);
            _hud.Model.SetNextEvent("Далее — завершение исследования «Каменное зодчество» через 22 минуты");
            root.Q<Label>(HudView.TownName).text = "Великое княжество у извилистой реки";
            root.Q<Label>(HudView.BuildersName).text = "23 / 34 · 321 в очереди";
            root.Q<Label>(HudView.RestingName).text = "123 гонца отдыхают";
            root.Q<Label>(HudView.ResearchNameName).text = "Укреплённое каменное зодчество";
            root.Q<Label>(HudView.ResearchTimeName).text = "Ждёт товары";
            UiKit.SetShown(root.Q(HudView.TownName), true);
            UiKit.SetShown(root.Q(HudView.RestingBoxName), true);

            foreach (int width in new[] { 866, 400 })
            {
                foreach (VisualElement document in new[] { root, tools })
                {
                    document.style.width = width;
                    document.style.height = width == 400 ? 860 : 400;
                }

                yield return null;
                yield return null;
                foreach (int left in new[] { 40, 8 })
                {
                    foreach (VisualElement padded in new[] { layer, toolLayer })
                    {
                        padded.style.paddingLeft = left;
                        padded.style.paddingRight = 48 - left;
                    }

                    yield return null;
                    yield return null;
                    Rect town = root.Q(HudView.TownName).worldBound;
                    Rect note = root.Q(HudView.NextEventName).worldBound;
                    Rect state = root.Q("hud-state").worldBound;
                    Assert.That(town.width, Is.GreaterThan(0));
                    Assert.That(note.width, Is.GreaterThan(0));
                    Assert.That(town.xMax, Is.LessThanOrEqualTo(note.xMin + 1), "town and next event");
                    Assert.That(root.Q(className: "hud-meta").worldBound.Overlaps(state), Is.False, "metadata and status");
                    Assert.That(state.xMax, Is.LessThanOrEqualTo(tools.Q("about-toggle").worldBound.xMin), "status and toolbar");

                    foreach (string name in new[] { HudView.TownName, HudView.NextEventName, HudView.WorkersName, HudView.BuildersName,
                        HudView.RestingName, HudView.ResearchNameName, HudView.ResearchTimeName })
                    {
                        var boxes = root.Query<Label>(name).ToList();
                        Assert.That(boxes.Count, Is.EqualTo(1), name);
                        AssertInside(boxes[0], boxes[0].parent);
                        AssertInside(boxes[0], root.Q("hud-masthead"));
                    }
                }
            }
        }

        /// <summary>The Chronicle opener shares Build bounds and keeps its labels and badge within the button.</summary>
        [UnityTest]
        public IEnumerator ChronicleOpener_MatchesBuildAtBothWidths()
        {
            ChronicleScreen chronicle = ChronicleScreen.Create(_host.transform)!;
            BuildMenu build = BuildMenu.Create(_host.transform, new BuildMenuModel(_content, City(0, 700, null)))!;
            var snapshot = new ApiJson().Deserialize<CitySnapshotDto>(File.ReadAllText(
                Path.Combine(Application.dataPath, "_Project/Tests/Fixtures/snapshot-city-goal-completed.json")))!;
            chronicle.ShowTracker(ChronicleTrackerModel.Create(_content, SnapshotMapper.ToSnapshot(snapshot).Value!.Chronicle));
            yield return null;

            VisualElement chronicleRoot = chronicle.Root!;
            VisualElement buildRoot = build.Root!;
            Button tracker = chronicleRoot.Q<Button>(ChronicleScreen.TrackerName);
            chronicleRoot.Q<Label>(ChronicleScreen.TrackerTitleName).text = "Улучшите ратушу и расширьте поселение";
            chronicleRoot.Q<Label>(ChronicleScreen.TrackerProgressName).text = "123 / 456";
            foreach (int width in new[] { 866, 400 })
            {
                foreach (VisualElement document in new[] { chronicleRoot, buildRoot })
                {
                    document.style.width = width;
                    document.style.height = width == 400 ? 860 : 400;
                }

                yield return null;
                yield return null;
                Rect buildButton = buildRoot.Q(BuildMenu.ToggleName).worldBound;
                Assert.That(tracker.worldBound.width, Is.EqualTo(buildButton.width).Within(1));
                Assert.That(tracker.worldBound.height, Is.EqualTo(buildButton.height).Within(1));
                foreach (string name in new[] { ChronicleScreen.TrackerTitleName, ChronicleScreen.TrackerProgressName, ChronicleScreen.TrackerBadgeName })
                {
                    AssertInside(tracker.Q(name), tracker);
                }
            }

            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = tracker;
            tracker.SendEvent(submit);
            Assert.That(chronicle.IsOpen, Is.True);
        }

        /// <summary>The left control opens live details and the X returns to the city.</summary>
        [UnityTest]
        public IEnumerator About_TogglesWithoutOpeningSettings()
        {
            VisualElement root = _pages.Root!;
            Button about = root.Q<Button>("about-toggle");
            Assert.That(about.worldBound.xMax, Is.LessThan(root.Q<Button>("settings-toggle").worldBound.xMin));
            _hud.Model!.SetNextEvent("Next: Research · 1m 44s");
            Label next = _hud.Root!.Q("hud-masthead").Q<Label>(HudView.NextEventName);
            Assert.That(next, Is.Not.Null);
            Assert.That(next.text, Is.EqualTo("Next: Research · 1m 44s"));
            Assert.That(next.ClassListContains(UiKit.Hidden), Is.False);
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = about;
                about.SendEvent(submit);
            }
            yield return null;
            Assert.That(root.Q("about-panel").ClassListContains(UiKit.Hidden), Is.False);
            Assert.That(_pages.IsOpen, Is.False);
            Assert.That(root.Q<Label>("about-progress").text, Does.Contain("0 / 16"));
            _hud.Model!.Update(City(0, 700, null), ConnectionState.Offline);
            Assert.That(root.Q<Label>(HudView.ConnectionTextName).text, Is.EqualTo("Offline"));
            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                Button close = root.Q<Button>("about-close");
                submit.target = close;
                close.SendEvent(submit);
            }
            Assert.That(root.Q("about-panel").ClassListContains(UiKit.Hidden), Is.True);
        }

        /// <summary>A new city and a lost connection are written into the same elements: new stock, the research name and time, and the problem dot.</summary>
        [Test]
        public void Update_WritesTheNewValues()
        {
            var research = new ActiveResearch(new ResearchId("sharp_axes"), 0, 1800);

            _hud.Model!.Update(City(450, 900, research), ConnectionState.Offline);

            VisualElement root = _hud.Root!;
            Assert.That(Chips()[0].Q<Label>(HudView.ChipStockName).text, Is.EqualTo("900"));
            Assert.That(root.Q<Label>(HudView.ResearchNameName).text, Is.EqualTo("Sharpened Axes"));
            Assert.That(root.Q<Label>(HudView.ResearchTimeName).text, Is.EqualTo("22m 30s"));
            Assert.That(root.Q<Label>(HudView.ResearchTimeName).ClassListContains(UiKit.Hidden), Is.False);
            VisualElement progress = root.Q(HudView.ResearchProgressName);
            Assert.That(progress.ClassListContains(UiKit.Hidden), Is.False, "the gold bar shows while a research runs");
            Assert.That(progress.Q(className: UiKit.FillClass).style.width.value, Is.EqualTo(Length.Percent(25f)), "450 s of 1800");
            Assert.That(_pages.Root!.Q<Label>(HudView.ConnectionTextName).text, Is.EqualTo("Offline"));
            VisualElement dot = _pages.Root!.Q<VisualElement>(HudView.ConnectionDotName);
            Assert.That(dot.ClassListContains(HudView.DotProblemClass), Is.True);
            Assert.That(dot.ClassListContains(HudView.DotOkClass), Is.False);
        }

        /// <summary>The chips are made once: a second update rewrites their texts in the same elements instead of making new ones.</summary>
        [Test]
        public void Update_KeepsTheSameChipElements()
        {
            VisualElement first = Chips()[0];

            _hud.Model!.Update(City(0, 123, null), ConnectionState.Connected);

            Assert.That(Chips()[0], Is.SameAs(first));
            Assert.That(first.Q<Label>(HudView.ChipStockName).text, Is.EqualTo("123"));
        }

        /// <summary>The research block exposes the action. The rest of the HUD still lets map input pass through.</summary>
        [Test]
        public void OnlyResearch_TakesThePointer()
        {
            Button research = _hud.Root!.Q<Button>("hud-open-research");
            Assert.That(research, Is.Not.Null);
            Assert.That(research.pickingMode, Is.EqualTo(PickingMode.Position));
            foreach (VisualElement element in _hud.Root.Query<VisualElement>().ToList())
            {
                if (element is TemplateContainer || element == _hud.Root || element == research || research.Contains(element))
                {
                    continue;
                }

                Assert.That(element.pickingMode, Is.EqualTo(PickingMode.Ignore), element.name + " (" + element.GetType().Name + ")");
            }
        }
    }
}
