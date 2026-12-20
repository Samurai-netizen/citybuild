#nullable enable

using CityBuilder.Client.Presentation.Settings;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// Layout tests for the Settings screen (<c>Settings.uxml</c>, M1-07 part C): verifies every element <see cref="SettingsScreen"/> looks up,
    /// that the panel starts hidden, and that the layout uses the shared UI kit layer, parchment panel, and sheet header.
    /// </summary>
    public sealed class SettingsLayoutTests
    {
        /// <summary>The layout holds every element <see cref="SettingsScreen"/> binds to and starts with its panel hidden.</summary>
        [Test]
        public void Layout_HasEveryElementTheScreenLooksUp_AndPanelStartsHidden()
        {
            VisualElement tree = LoadLayout();

            Assert.That(tree.Q<VisualElement>(SettingsScreen.RootName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.ToggleName), Is.Not.Null);
            Assert.That(tree.Q<VisualElement>(SettingsScreen.PanelName), Is.Not.Null);
            Assert.That(tree.Q<Label>(SettingsScreen.TitleName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.CloseName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.LangRuName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.LangEnName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.MusicMinusName), Is.Not.Null);
            Assert.That(tree.Q<Label>(SettingsScreen.MusicValueName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.MusicPlusName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.MusicMuteName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.SoundMinusName), Is.Not.Null);
            Assert.That(tree.Q<Label>(SettingsScreen.SoundValueName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.SoundPlusName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.SoundMuteName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.HapticsName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.NotifyOrdersName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.NotifyResearchName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.NotifyConstructionName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.NotifyCouriersName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.NotifyStorageName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.QuietHoursName), Is.Not.Null);
            Assert.That(tree.Q<Label>(SettingsScreen.QuietHoursRangeName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.PrivacyName), Is.Not.Null);
            Assert.That(tree.Q<Button>(SettingsScreen.SupportName), Is.Not.Null);
            Assert.That(tree.Q<Label>(SettingsScreen.PlayerIdName), Is.Not.Null);
            Assert.That(tree.Q<Label>(SettingsScreen.AppVersionName), Is.Not.Null);
            Assert.That(tree.Q<Label>(SettingsScreen.ContentVersionName), Is.Not.Null);

            Assert.That(tree.Q<VisualElement>(SettingsScreen.PanelName).ClassListContains(UiKit.Hidden), Is.True);
        }

        /// <summary>The screen root is a kit layer ignoring pointer hits, and the panel uses the kit's parchment surface and sheet header.</summary>
        [Test]
        public void Panel_UsesKitLayerParchmentAndSheetHeader()
        {
            VisualElement tree = LoadLayout();

            VisualElement root = tree.Q<VisualElement>(SettingsScreen.RootName);
            VisualElement panel = tree.Q<VisualElement>(SettingsScreen.PanelName);
            Button close = tree.Q<Button>(SettingsScreen.CloseName);

            Assert.That(root.ClassListContains("layer"), Is.True);
            Assert.That(root.pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(panel.ClassListContains("panel-parchment"), Is.True);
            Assert.That(close.ClassListContains("btn--round") && close.ClassListContains("glyph-close"), Is.True);
            Assert.That(close.parent.ClassListContains("sheet-header"), Is.True);
        }

        /// <summary>Loads and clones <c>Resources/UI/Settings.uxml</c>.</summary>
        private static VisualElement LoadLayout()
        {
            var asset = Resources.Load<VisualTreeAsset>("UI/Settings");
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/UI/Settings.uxml is missing");
            return asset.Instantiate();
        }
    }
}
