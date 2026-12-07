#nullable enable

using System.IO;
using System.Text.RegularExpressions;
using CityBuilder.Client.Presentation.Bootstrap;
using CityBuilder.Client.Presentation.Connection;
using CityBuilder.Client.Presentation.Feedback;
using CityBuilder.Client.Presentation.Ui;
using CityBuilder.Client.Presentation.WelcomeBack;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation
{
    /// <summary>
    /// The screens in the middle of the map are the kit's dialog (CR-0014-T2): the re-energize prompt, the welcome-back report, the blocking
    /// connection screen and the fatal error. Each is the kit's centred layer with its shade, a <c>dialog</c> card with the title on the
    /// dialog's ribbon and its buttons in the dialog's row, hidden by the kit's <c>hidden</c>, and at most one large button shown.
    /// </summary>
    public sealed class DialogLayoutTests
    {
        /// <summary>The shade is the kit's centred layer and starts hidden; the title is the dialog's ribbon on the <c>dialog</c> card.</summary>
        [TestCase("ReenergizePrompt", ReenergizePrompt.ScrimName, ReenergizePrompt.TitleName)]
        [TestCase("WelcomeBack", WelcomeBackPanel.ScrimName, WelcomeBackPanel.TitleName)]
        [TestCase("ConnectionBanner", ConnectionBanner.BlockerName, ConnectionBanner.BlockerTitleName)]
        public void Layout_IsTheKitDialog_AndStartsHidden(string layout, string scrimName, string titleName)
        {
            VisualElement root = Layout(layout);

            VisualElement scrim = root.Q<VisualElement>(scrimName);
            foreach (string css in new[] { "layer", "layer--center", "scrim", UiKit.Hidden })
            {
                Assert.That(scrim.ClassListContains(css), Is.True, scrimName + " " + css);
            }

            Label title = root.Q<Label>(titleName);
            Assert.That(title.ClassListContains("ribbon") && title.ClassListContains("dialog__title"), Is.True, titleName);
            Assert.That(title.parent.ClassListContains("dialog"), Is.True, titleName + " is not on the dialog card");
        }

        /// <summary>Every button of a dialog sits in the dialog's button row, so they line up and keep the kit's gap.</summary>
        [TestCase("ReenergizePrompt", ReenergizePrompt.ReenergizeName)]
        [TestCase("ReenergizePrompt", ReenergizePrompt.NotNowName)]
        [TestCase("WelcomeBack", WelcomeBackPanel.ContinueName)]
        [TestCase("WelcomeBack", WelcomeBackPanel.ReenergizeName)]
        [TestCase("ConnectionBanner", ConnectionBanner.BlockerActionName)]
        public void Buttons_SitInTheDialogsButtonRow(string layout, string buttonName)
        {
            Button button = Layout(layout).Q<Button>(buttonName);

            Assert.That(button.parent.ClassListContains("dialog__buttons"), Is.True, buttonName);
        }

        /// <summary>A dialog shows exactly one large button: its main action (the kit's sizes: <c>btn--lg</c> is the one main action).</summary>
        [TestCase("ReenergizePrompt")]
        [TestCase("WelcomeBack")]
        [TestCase("ConnectionBanner")]
        public void Layout_ShowsOneLargeButton(string layout)
        {
            int large = 0;
            foreach (Button button in Layout(layout).Query<Button>().ToList())
            {
                if (button.ClassListContains("btn--lg") && !button.ClassListContains(UiKit.Hidden))
                {
                    large++;
                }
            }

            Assert.That(large, Is.EqualTo(1), layout);
        }

        /// <summary>The re-energize prompt's main action is Re-energize; Not now is the quiet button.</summary>
        [Test]
        public void ReenergizePrompt_NotNowIsQuiet_ReenergizeIsTheMainAction()
        {
            VisualElement root = Layout("ReenergizePrompt");

            Assert.That(root.Q<Button>(ReenergizePrompt.NotNowName).ClassListContains("btn--quiet"), Is.True);
            Button main = root.Q<Button>(ReenergizePrompt.ReenergizeName);
            Assert.That(main.ClassListContains("btn--primary") && main.ClassListContains("btn--lg"), Is.True);
        }

        /// <summary>The welcome-back sections sit in the kit's light box, and the panel makes its lines with the kit's text classes.</summary>
        [Test]
        public void WelcomeBack_SectionsSitInTheKitsLightBox_AndUseKitText()
        {
            VisualElement root = Layout("WelcomeBack");

            VisualElement scroll = root.Q<VisualElement>(WelcomeBackPanel.SectionsName).parent;
            while (scroll != null && !(scroll is ScrollView))
            {
                scroll = scroll.parent;
            }

            Assert.That(scroll, Is.Not.Null);
            Assert.That(scroll!.ClassListContains("box") && scroll.ClassListContains("box--light"), Is.True);
            Assert.That(WelcomeBackPanel.HeadingClasses, Is.EqualTo(new[] { WelcomeBackPanel.HeadingClass, "t-caps" }));
            Assert.That(WelcomeBackPanel.LineClasses, Is.EqualTo(new[] { WelcomeBackPanel.LineClass, "t-body" }));
        }

        /// <summary>The fatal error is the kit's centred layer over its shade with a dialog: the title on the dialog's ribbon, the details in body text.</summary>
        [Test]
        public void FatalError_IsTheKitDialogWithoutButtons()
        {
            VisualElement root = Layout("FatalError");

            VisualElement panel = root.Q<VisualElement>(ConnectionStatusView.FatalPanelName);
            Assert.That(panel.ClassListContains("layer") && panel.ClassListContains("layer--center") && panel.ClassListContains("scrim"), Is.True);
            Label title = root.Q<Label>(ConnectionStatusView.FatalTitleName);
            Assert.That(title.ClassListContains("ribbon") && title.ClassListContains("dialog__title"), Is.True);
            Assert.That(title.parent.ClassListContains("dialog"), Is.True);
            Assert.That(root.Q<Label>(ConnectionStatusView.FatalDetailsName).ClassListContains("t-body"), Is.True);
        }

        /// <summary>The prompt and the fatal error load only the kit's stylesheet: their look is the kit's, so a change of the kit reaches them.</summary>
        [TestCase("ReenergizePrompt")]
        [TestCase("FatalError")]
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
