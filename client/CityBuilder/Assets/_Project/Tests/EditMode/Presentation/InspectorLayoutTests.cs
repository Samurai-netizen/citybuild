#nullable enable

using CityBuilder.Client.Presentation.Inspector;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The layout <c>BuildingInspector</c> loads by name (M0-51) holds the elements it looks up. It logs an error when one is missing; this test
    /// finds a renamed element before a player does.
    /// </summary>
    public sealed class InspectorLayoutTests
    {
        /// <summary>Show controls with their consequences and keep destructive actions out of the work section.</summary>
        [Test]
        public void Ledger_GroupsProductionGoodsAndTownActions()
        {
            VisualElement root = Layout();
            foreach (string name in new[] { "inspector-recipe", "inspector-stepper", "inspector-preview" })
            {
                Assert.That(root.Q("inspector-work").Q(name), Is.Not.Null, name);
            }

            Assert.That(root.Q("inspector-stock").Q("inspector-store"), Is.Not.Null);
            Assert.That(root.Q("inspector-stock").Q("inspector-send-trip"), Is.Not.Null);
            Assert.That(root.Q("inspector-manage").parent, Is.Not.SameAs(root.Q("inspector-upgrade").parent));
            Assert.That(root.Q("inspector-status").GetFirstAncestorOfType<ScrollView>(), Is.Null);
        }

        /// <summary>The layout has every label, the stepper row, the four buttons and the icon, and the panel starts hidden.</summary>
        [Test]
        public void Layout_HasEveryElementTheComponentLooksUp_AndStartsHidden()
        {
            VisualElement root = Layout();

            foreach (string name in new[] { BuildingInspector.RootName, BuildingInspector.PanelName, BuildingInspector.IconName, BuildingInspector.StepperName })
            {
                Assert.That(root.Q<VisualElement>(name), Is.Not.Null, name);
            }

            foreach (string name in new[]
            {
                BuildingInspector.NameName, BuildingInspector.LevelName, BuildingInspector.StatusName, BuildingInspector.TimeName,
                BuildingInspector.RecipeName, BuildingInspector.RatesName, BuildingInspector.StoreName, BuildingInspector.NeedsName,
                BuildingInspector.TripsName, BuildingInspector.WorkersName, BuildingInspector.PreviewName,
                BuildingInspector.StepperNoteName, BuildingInspector.UpgradeTitleName, BuildingInspector.UpgradeCostName,
                BuildingInspector.UpgradeTimeName, BuildingInspector.UpgradeGainName, BuildingInspector.UpgradeNoteName,
            })
            {
                Assert.That(root.Q<Label>(name), Is.Not.Null, name);
            }

            foreach (string name in new[]
            {
                BuildingInspector.MinusName, BuildingInspector.PlusName, BuildingInspector.UpgradeName, BuildingInspector.LocalUpgradeStockName, BuildingInspector.SendTripName,
                BuildingInspector.CloseName,
            })
            {
                Assert.That(root.Q<Button>(name), Is.Not.Null, name);
            }

            Assert.That(root.Q<VisualElement>(BuildingInspector.PanelName).ClassListContains(UiKit.Hidden), Is.True);
        }

        /// <summary>
        /// The job's time is the kit's timer (CR-0014-T2, owner 2026-12-07): the time label over the kit's progress bar and its fill, in the
        /// status box under the status; the timer starts hidden until a job with an end shows.
        /// </summary>
        [Test]
        public void Time_IsTheKitsTimer_WithAProgressBar()
        {
            VisualElement root = Layout();

            VisualElement timer = root.Q<VisualElement>(BuildingInspector.TimerName);
            Assert.That(timer, Is.Not.Null);
            Assert.That(timer.ClassListContains("timer"), Is.True);
            Assert.That(timer.ClassListContains(UiKit.Hidden), Is.True);
            Label time = root.Q<Label>(BuildingInspector.TimeName);
            Assert.That(time.parent, Is.SameAs(timer));
            Assert.That(time.ClassListContains("timer__text"), Is.True);
            VisualElement progress = root.Q<VisualElement>(BuildingInspector.ProgressName);
            Assert.That(progress.parent, Is.SameAs(timer));
            Assert.That(progress.ClassListContains("progress"), Is.True);
            Assert.That(progress.Q(className: "progress__fill"), Is.Not.Null);
            Assert.That(timer.parent, Is.SameAs(root.Q<Label>(BuildingInspector.StatusName).parent));
        }

        /// <summary>
        /// The inspector is the kit's centred layer with a parchment panel, and its header is the kit's sheet header (CR-0014-T2): the building's
        /// picture at the kit's largest icon size, the name and level as the header's title, then the round close button.
        /// </summary>
        [Test]
        public void Layout_IsTheKitsCentredLayer_WithTheKitsSheetHeader()
        {
            VisualElement root = Layout();

            VisualElement layer = root.Q<VisualElement>(BuildingInspector.RootName);
            Assert.That(layer.ClassListContains("layer") && layer.ClassListContains("layer--center"), Is.True);
            Assert.That(root.Q<VisualElement>(BuildingInspector.PanelName).ClassListContains("panel-parchment"), Is.True);
            Button close = root.Q<Button>(BuildingInspector.CloseName);
            Assert.That(close.ClassListContains("btn--round") && close.ClassListContains("glyph-close"), Is.True);
            Assert.That(close.parent.ClassListContains("sheet-header"), Is.True, "the close button is not in a sheet header");
            Assert.That(root.Q<Label>(BuildingInspector.NameName).parent.ClassListContains("sheet-header__title"), Is.True);
            Assert.That(root.Q<VisualElement>(BuildingInspector.IconName).ClassListContains("icon-xl"), Is.True);
        }

        /// <summary>The worker row is the kit's stepper: compact red minus and green plus buttons around the kit's value.</summary>
        [Test]
        public void Workers_AreTheKitsStepper()
        {
            VisualElement root = Layout();

            Assert.That(root.Q<VisualElement>(BuildingInspector.StepperName).ClassListContains("stepper"), Is.True);
            Assert.That(root.Q<Label>(BuildingInspector.WorkersName).ClassListContains("stepper__value"), Is.True);
            foreach (string name in new[] { BuildingInspector.MinusName, BuildingInspector.PlusName })
            {
                Assert.That(root.Q<Button>(name).ClassListContains("btn--sm"), Is.True, name);
            }
        }

        /// <summary>The notes that say why something cannot happen are the kit's error text; the upgrade cost is a kit number.</summary>
        [Test]
        public void Notes_AreTheKitsErrorText_AndTheCostAKitNumber()
        {
            VisualElement root = Layout();

            foreach (string name in new[] { BuildingInspector.PauseNoteName, BuildingInspector.RoutesNoteName, BuildingInspector.UpgradeNoteName })
            {
                Assert.That(root.Q<Label>(name).ClassListContains("t-error"), Is.True, name);
            }

            Label cost = root.Q<Label>(BuildingInspector.UpgradeCostName);
            Assert.That(cost.ClassListContains("t-body") && cost.ClassListContains("t-number"), Is.True);
        }

        /// <summary>A delivery line's Cancel is a compact quiet button in its row (the kit's size for a button inside a row).</summary>
        [Test]
        public void QueueCancel_IsACompactQuietButton()
        {
            Assert.That(BuildingInspector.QueueCancelClasses, Is.EquivalentTo(new[] { "btn", "btn--sm", "btn--quiet", BuildingInspector.QueueCancelClass }));
        }

        /// <summary>The root takes no pointer itself, so only the panel blocks the ground and the empty screen still pans and taps.</summary>
        [Test]
        public void Layout_RootIgnoresThePointer()
        {
            Assert.That(Layout().Q<VisualElement>(BuildingInspector.RootName).pickingMode, Is.EqualTo(PickingMode.Ignore));
        }

        /// <summary>Loads the layout by its <c>Resources</c> path and builds its tree.</summary>
        private static VisualElement Layout()
        {
            var asset = Resources.Load<VisualTreeAsset>("UI/Inspector");
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/UI/Inspector.uxml is missing");
            return asset.Instantiate();
        }
    }
}
