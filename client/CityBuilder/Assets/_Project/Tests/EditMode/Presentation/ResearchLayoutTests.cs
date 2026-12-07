#nullable enable

using CityBuilder.Client.Presentation.Research;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The layouts <c>ResearchScreen</c> loads by name (M0-52) hold the elements it looks up. It logs an error when one is missing; these tests
    /// find a renamed element before a player does.
    /// </summary>
    public sealed class ResearchLayoutTests
    {
        /// <summary>The screen layout has the root, the panel, the labels, the columns and the two buttons, and the panel starts closed.</summary>
        [Test]
        public void Screen_HasEveryElementTheComponentLooksUp_AndStartsClosed()
        {
            VisualElement root = Layout("UI/Research");

            foreach (string name in new[] { ResearchScreen.RootName, ResearchScreen.PanelName, ResearchScreen.ColumnsName })
            {
                Assert.That(root.Q<VisualElement>(name), Is.Not.Null, name);
            }

            foreach (string name in new[] { ResearchScreen.EraName, ResearchScreen.RuleName })
            {
                Assert.That(root.Q<Label>(name), Is.Not.Null, name);
            }

            foreach (string name in new[] { ResearchScreen.ToggleName, ResearchScreen.CloseName })
            {
                Assert.That(root.Q<Button>(name), Is.Not.Null, name);
            }

            Assert.That(root.Q<VisualElement>(ResearchScreen.PanelName).ClassListContains(UiKit.Hidden), Is.True);
        }

        /// <summary>
        /// The screen is the kit's sheet (CR-0014-T2): its root a layer, the era in the kit's sheet header with the rule under it, the close button
        /// there and hidden (the dock's Research button closes the screen).
        /// </summary>
        [Test]
        public void Screen_IsAKitLayer_WithASheetHeader()
        {
            VisualElement root = Layout("UI/Research");

            Assert.That(root.Q<VisualElement>(ResearchScreen.RootName).ClassListContains("layer"), Is.True);
            Label era = root.Q<Label>(ResearchScreen.EraName);
            Assert.That(era.parent.ClassListContains("sheet-header__title"), Is.True);
            Assert.That(era.ClassListContains("t-heading"), Is.True);
            Button close = root.Q<Button>(ResearchScreen.CloseName);
            Assert.That(close.parent.ClassListContains("sheet-header"), Is.True, "the close button is not in a sheet header");
            Assert.That(close.ClassListContains(UiKit.Hidden), Is.True);
        }

        /// <summary>
        /// A node is the kit's card (CR-0014-T2): the picture at the kit's panel size, the cost and time as the kit's plain pills, and its progress the
        /// kit's gold bar, hidden until the node runs (it was a ring drawn over the picture).
        /// </summary>
        [Test]
        public void Node_IsTheKitsCard_WithAGoldProgressBar()
        {
            VisualElement root = Layout("UI/ResearchNode");

            Assert.That(root.Q<VisualElement>(ResearchScreen.NodeName).ClassListContains("card"), Is.True);
            Assert.That(root.Q<VisualElement>(ResearchScreen.NodeIconName).ClassListContains("icon-xl"), Is.True);
            foreach (string name in new[] { ResearchScreen.NodeCostName, ResearchScreen.NodeTimeName })
            {
                Assert.That(root.Q<Label>(name).ClassListContains("pill") && root.Q<Label>(name).ClassListContains("pill--plain"), Is.True, name);
            }

            VisualElement progress = root.Q<VisualElement>(ResearchScreen.NodeProgressName);
            Assert.That(progress, Is.Not.Null);
            Assert.That(progress.ClassListContains("progress") && progress.ClassListContains("progress--gold"), Is.True);
            Assert.That(progress.ClassListContains(UiKit.Hidden), Is.True);
            Assert.That(progress.Q<VisualElement>(className: UiKit.FillClass), Is.Not.Null);
            Assert.That(root.Q<VisualElement>("research-node-ring"), Is.Null, "the ring is gone");
        }

        /// <summary>The root takes no pointer itself, so only the panel and the button block the ground.</summary>
        [Test]
        public void Screen_RootIgnoresThePointer()
        {
            Assert.That(Layout("UI/Research").Q<VisualElement>(ResearchScreen.RootName).pickingMode, Is.EqualTo(PickingMode.Ignore));
        }

        /// <summary>
        /// The cards scroll sideways only (owner directive OD-17, M0-59): when the panel is lower than a card the component scales the row down
        /// (<c>ScaleToFit</c>) instead of adding a second scroll direction.
        /// </summary>
        [Test]
        public void Screen_TheCardsScrollSidewaysOnly()
        {
            ScrollView? scroll = Layout("UI/Research").Q<ScrollView>(ResearchScreen.ScrollName);

            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll!.mode, Is.EqualTo(ScrollViewMode.Horizontal));
        }

        /// <summary>The node layout has the root, the picture, the progress bar, the labels and the Finance button.</summary>
        [Test]
        public void Node_HasEveryElementTheComponentLooksUp()
        {
            VisualElement root = Layout("UI/ResearchNode");

            foreach (string name in new[] { ResearchScreen.NodeName, ResearchScreen.NodeIconName, ResearchScreen.NodeProgressName })
            {
                Assert.That(root.Q<VisualElement>(name), Is.Not.Null, name);
            }

            foreach (string name in new[]
            {
                ResearchScreen.NodeNameName, ResearchScreen.NodeEffectName, ResearchScreen.NodeCostName, ResearchScreen.NodeTimeName,
                ResearchScreen.NodeStatusName, ResearchScreen.NodeNoteName,
            })
            {
                Assert.That(root.Q<Label>(name), Is.Not.Null, name);
            }

            Assert.That(root.Q<Button>(ResearchScreen.NodeFinanceName), Is.Not.Null);
        }

        /// <summary>Loads the layout at <paramref name="path"/> under <c>Resources</c> and builds its tree.</summary>
        private static VisualElement Layout(string path)
        {
            var asset = Resources.Load<VisualTreeAsset>(path);
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/" + path + ".uxml is missing");
            return asset.Instantiate();
        }
    }
}
