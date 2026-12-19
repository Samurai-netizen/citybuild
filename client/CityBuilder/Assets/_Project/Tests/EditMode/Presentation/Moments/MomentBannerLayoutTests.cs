#nullable enable

using CityBuilder.Client.Presentation.Moments;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Moments
{
    /// <summary>
    /// Layout tests for <c>Resources/UI/MomentBanner.uxml</c> (M1-08 part B): verifies required named elements,
    /// non-blocking defaults, and hidden initial state.
    /// </summary>
    public sealed class MomentBannerLayoutTests
    {
        /// <summary>Layout contains every element <see cref="MomentBannerView"/> binds to and starts hidden.</summary>
        [Test]
        public void Layout_HasRequiredElements_AndStartsHidden()
        {
            var asset = Resources.Load<VisualTreeAsset>("UI/MomentBanner");
            Assert.That(asset, Is.Not.Null, "Assets/_Project/Resources/UI/MomentBanner.uxml is missing");
            VisualElement tree = asset!.Instantiate();

            VisualElement root = tree.Q<VisualElement>(MomentBannerView.RootName);
            VisualElement scrim = tree.Q<VisualElement>(MomentBannerView.ScrimName);
            VisualElement card = tree.Q<VisualElement>(MomentBannerView.CardName);
            VisualElement seal = tree.Q<VisualElement>(MomentBannerView.SealName);
            Label title = tree.Q<Label>(MomentBannerView.TitleName);
            Label subtitle = tree.Q<Label>(MomentBannerView.SubtitleName);
            VisualElement flyLayer = tree.Q<VisualElement>(MomentBannerView.FlyLayerName);

            Assert.That(root, Is.Not.Null);
            Assert.That(scrim, Is.Not.Null);
            Assert.That(card, Is.Not.Null);
            Assert.That(seal, Is.Not.Null);
            Assert.That(title, Is.Not.Null);
            Assert.That(subtitle, Is.Not.Null);
            Assert.That(flyLayer, Is.Not.Null);

            Assert.That(root.ClassListContains("layer"), Is.True);
            Assert.That(root.pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(flyLayer.pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(scrim.ClassListContains(UiKit.Hidden), Is.True);
            Assert.That(card.ClassListContains(UiKit.Hidden), Is.True);
        }
    }
}
