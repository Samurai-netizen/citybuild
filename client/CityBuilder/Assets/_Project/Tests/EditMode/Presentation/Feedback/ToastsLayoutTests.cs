#nullable enable

using System.IO;
using System.Text.RegularExpressions;
using CityBuilder.Client.Presentation.Feedback;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Feedback
{
    /// <summary>
    /// The layout <c>ToastHost</c> loads by name (M0-47) holds the elements it looks up and takes no pointer. The host logs an error when an
    /// element is missing; this test finds a renamed one before a player does.
    /// </summary>
    public sealed class ToastsLayoutTests
    {
        /// <summary>The layout has the root and the list.</summary>
        [Test]
        public void Layout_HasTheRootAndTheList()
        {
            VisualElement root = Layout();

            Assert.That(root.Q<VisualElement>(ToastHost.RootName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(ToastHost.ListName), Is.Not.Null);
        }

        /// <summary>Neither the root nor the list picks, so a press under a toast reaches the ground and the screens below.</summary>
        [Test]
        public void Layout_TakesNoPointer()
        {
            VisualElement root = Layout();

            Assert.That(root.Q<VisualElement>(ToastHost.RootName).pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(root.Q<VisualElement>(ToastHost.ListName).pickingMode, Is.EqualTo(PickingMode.Ignore));
        }

        /// <summary>
        /// The toasts are a kit surface (CR-0014-T2): the root is a kit layer, the toast and its two kinds are kit blocks defined in
        /// <c>Common.uss</c> (as wide as <c>--toast-width</c>), and <c>Toasts.uss</c> only places the list.
        /// </summary>
        [Test]
        public void Toasts_AreAKitLayer_AndAKitSurface()
        {
            string folder = Path.Combine(Application.dataPath, "_Project/Resources/UI");
            string common = File.ReadAllText(Path.Combine(folder, "Common.uss"));

            Assert.That(Layout().Q(ToastHost.RootName).ClassListContains("layer"), Is.True);
            foreach (string css in new[] { ToastHost.ToastClass, ToastHost.SuccessClass, ToastHost.ErrorClass })
            {
                Assert.That(UiKit.Blocks, Does.Contain(css));
                Assert.That(common, Does.Contain("." + css + " {"), css);
            }

            Assert.That(Regex.Match(common, @"\.toast \{[^}]*\}").Value, Does.Contain("max-width: var(--toast-width)"));
            Assert.That(File.ReadAllText(Path.Combine(folder, "Toasts.uss")), Does.Not.Contain(".toast {"));
        }

        /// <summary>Loads the layout by its <c>Resources</c> path and builds its tree.</summary>
        private static VisualElement Layout()
        {
            var asset = Resources.Load<VisualTreeAsset>("UI/Toasts");
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/UI/Toasts.uxml is missing");
            return asset.Instantiate();
        }
    }
}
