#nullable enable

using CityBuilder.Client.Presentation.Chronicle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The layouts <c>ChronicleScreen</c> loads by name (M1-04) hold the elements it looks up, start closed, and scroll one way (owner directive
    /// OD-17). The component logs an error when one is missing; these tests find a renamed element before a player does.
    /// </summary>
    public sealed class ChronicleLayoutTests
    {
        /// <summary>The screen has its root, panel, title, chapter list, scroll view, close button and the tracker with its three labels; the panel starts hidden.</summary>
        [Test]
        public void Screen_HasEveryElementTheComponentLooksUp_AndStartsClosed()
        {
            VisualElement root = Layout("UI/Chronicle");

            foreach (string name in new[] { ChronicleScreen.RootName, ChronicleScreen.PanelName, ChronicleScreen.ChaptersName })
            {
                Assert.That(root.Q<VisualElement>(name), Is.Not.Null, name);
            }

            foreach (string name in new[] { ChronicleScreen.TitleName, ChronicleScreen.TrackerTitleName, ChronicleScreen.TrackerProgressName, ChronicleScreen.TrackerBadgeName })
            {
                Assert.That(root.Q<Label>(name), Is.Not.Null, name);
            }

            Assert.That(root.Q<Button>(ChronicleScreen.CloseName), Is.Not.Null);
            Assert.That(root.Q<Button>(ChronicleScreen.TrackerName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(ChronicleScreen.PanelName).ClassListContains("chronicle-panel--hidden"), Is.True);
            Assert.That(root.Q<VisualElement>(ChronicleScreen.RootName).pickingMode, Is.EqualTo(PickingMode.Ignore));
        }

        /// <summary>The chapters and their goals scroll up and down only (owner directive OD-17): one list, no second direction.</summary>
        [Test]
        public void Screen_TheChaptersScrollVerticallyOnly()
        {
            ScrollView? scroll = Layout("UI/Chronicle").Q<ScrollView>(ChronicleScreen.ScrollName);

            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll!.mode, Is.EqualTo(ScrollViewMode.Vertical));
        }

        /// <summary>The goal card has its root, its three labels, the note and the Claim button.</summary>
        [Test]
        public void Goal_HasEveryElementTheComponentLooksUp()
        {
            VisualElement goal = Layout("UI/ChronicleGoal");

            Assert.That(goal.Q<VisualElement>(ChronicleScreen.GoalName), Is.Not.Null);
            foreach (string name in new[] { ChronicleScreen.GoalTextName, ChronicleScreen.GoalRewardName, ChronicleScreen.GoalProgressName, ChronicleScreen.GoalNoteName })
            {
                Assert.That(goal.Q<Label>(name), Is.Not.Null, name);
            }

            Assert.That(goal.Q<Button>(ChronicleScreen.GoalClaimName), Is.Not.Null);
        }

        /// <summary>Loads a layout under <c>Resources</c> and builds its tree.</summary>
        private static VisualElement Layout(string path)
        {
            var asset = Resources.Load<VisualTreeAsset>(path);
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/" + path + ".uxml is missing");
            return asset.Instantiate();
        }
    }
}
