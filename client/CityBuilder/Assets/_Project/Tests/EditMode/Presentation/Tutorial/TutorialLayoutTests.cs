#nullable enable

using CityBuilder.Client.Presentation.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Tutorial
{
    /// <summary>
    /// Layout tests for <see cref="TutorialOverlay"/> (M1-10 part B): verifies every named element looked up by the component exists
    /// in <c>Resources/UI/TutorialOverlay.uxml</c>, and that all 12 <c>AR-M1-10</c> textures resolve via <see cref="Resources.Load{T}"/>.
    /// </summary>
    public sealed class TutorialLayoutTests
    {
        /// <summary>Every element name queried by <see cref="TutorialOverlay"/> exists in the UXML.</summary>
        [Test]
        public void TutorialOverlayUxml_HasAllRequiredElements()
        {
            VisualTreeAsset? asset = Resources.Load<VisualTreeAsset>(TutorialOverlay.LayoutPath);
            Assert.That(asset, Is.Not.Null);

            VisualElement root = asset!.CloneTree();
            Assert.That(root.Q<VisualElement>(TutorialOverlay.RootName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(TutorialOverlay.BannerName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(TutorialOverlay.PortraitName), Is.Not.Null);
            Assert.That(root.Q<Label>(TutorialOverlay.InitialsName), Is.Not.Null);
            Assert.That(root.Q<Label>(TutorialOverlay.AdvisorNameElement), Is.Not.Null);
            Assert.That(root.Q<Label>(TutorialOverlay.LineName), Is.Not.Null);
            Assert.That(root.Q<Label>(TutorialOverlay.HintName), Is.Not.Null);
            Assert.That(root.Q<Button>(TutorialOverlay.DismissName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(TutorialOverlay.PointerWrapName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(TutorialOverlay.PointerName), Is.Not.Null);
            Assert.That(root.Q<Label>(TutorialOverlay.PointerFallbackName), Is.Not.Null);
        }

        /// <summary>All 8 advisor portraits, 3 premise cards, and the tutorial pointer load cleanly by id (AR-M1-10).</summary>
        [TestCase("UI/Portraits/adv_builder_calm")]
        [TestCase("UI/Portraits/adv_builder_glad")]
        [TestCase("UI/Portraits/adv_merchant_calm")]
        [TestCase("UI/Portraits/adv_merchant_glad")]
        [TestCase("UI/Portraits/adv_scribe_calm")]
        [TestCase("UI/Portraits/adv_scribe_glad")]
        [TestCase("UI/Portraits/adv_courier_calm")]
        [TestCase("UI/Portraits/adv_courier_glad")]
        [TestCase("UI/Pictures/premise_1")]
        [TestCase("UI/Pictures/premise_2")]
        [TestCase("UI/Pictures/premise_3")]
        [TestCase("UI/Icons/tutorial_pointer")]
        public void ArM110Asset_LoadsById(string resourcePath)
        {
            Texture2D? texture = Resources.Load<Texture2D>(resourcePath);
            Assert.That(texture, Is.Not.Null, "Expected AR-M1-10 texture at Resources/" + resourcePath);
        }
    }
}
