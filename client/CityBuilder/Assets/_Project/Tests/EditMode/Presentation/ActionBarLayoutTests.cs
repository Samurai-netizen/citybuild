#nullable enable

using System.IO;
using System.Text.RegularExpressions;
using CityBuilder.Client.Presentation.Build;
using CityBuilder.Client.Presentation.Roads;
using CityBuilder.Client.Presentation.Trips;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The three bars over the map while a flow runs (placement, roads, a trip) are the kit's action bar (CR-0014-T2): the kit's bottom layer,
    /// its <c>action-bar</c> panel hidden by the kit's <c>hidden</c>, Cancel as the quiet button, and no stylesheet of their own.
    /// </summary>
    public sealed class ActionBarLayoutTests
    {
        /// <summary>The root is the kit's bottom layer and the bar the kit's action bar, which starts hidden by the kit's class.</summary>
        [TestCase("PlacementBar", PlacementBar.RootName, PlacementBar.PanelName)]
        [TestCase("RoadBar", RoadBar.RootName, RoadBar.BarName)]
        [TestCase("TripBar", TripBar.RootName, TripBar.BarName)]
        public void Layout_IsTheKitActionBar_AndStartsHidden(string layout, string rootName, string barName)
        {
            VisualElement root = Layout(layout);

            VisualElement layer = root.Q<VisualElement>(rootName);
            Assert.That(layer.ClassListContains("layer") && layer.ClassListContains("layer--bottom"), Is.True, rootName);
            VisualElement bar = root.Q<VisualElement>(barName);
            Assert.That(bar.ClassListContains("action-bar"), Is.True, barName);
            Assert.That(bar.ClassListContains(UiKit.Hidden), Is.True, barName);
        }

        /// <summary>Cancel is the kit's quiet button in every bar (the kit's roles: wood is a second action, cream is Cancel and Close).</summary>
        [TestCase("PlacementBar", PlacementBar.CancelName)]
        [TestCase("RoadBar", RoadBar.CancelButtonName)]
        [TestCase("TripBar", TripBar.CancelButtonName)]
        public void Cancel_IsTheQuietButton(string layout, string cancelName)
        {
            Button cancel = Layout(layout).Q<Button>(cancelName);

            Assert.That(cancel.ClassListContains("btn--quiet"), Is.True, cancelName);
            Assert.That(cancel.ClassListContains("btn--secondary"), Is.False, cancelName);
        }

        /// <summary>A bar loads only the kit's stylesheet: its look is the kit's, so a change of the kit reaches every bar.</summary>
        [TestCase("PlacementBar")]
        [TestCase("RoadBar")]
        [TestCase("TripBar")]
        public void Layout_LoadsOnlyTheKitStylesheet(string layout)
        {
            string text = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Resources/UI", layout + ".uxml"));

            foreach (Match style in Regex.Matches(text, "<Style src=\"([^\"]+)\""))
            {
                Assert.That(style.Groups[1].Value, Is.EqualTo("Common.uss"), layout);
            }
        }

        /// <summary>Loads a layout by its <c>Resources</c> path and builds its tree.</summary>
        private static VisualElement Layout(string name)
        {
            var asset = Resources.Load<VisualTreeAsset>("UI/" + name);
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/UI/" + name + ".uxml is missing");
            return asset.Instantiate();
        }
    }
}
