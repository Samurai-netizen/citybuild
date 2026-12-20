#nullable enable

using CityBuilder.Client.Presentation.Tutorial;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Tutorial
{
    /// <summary>
    /// Layout tests for <see cref="FirstRunOverlay"/> (M1-10 part C): verifies every named element looked up by the component exists
    /// in <c>Resources/UI/FirstRunOverlay.uxml</c>.
    /// </summary>
    public sealed class FirstRunLayoutTests
    {
        /// <summary>Every element name queried by <see cref="FirstRunOverlay"/> exists in the UXML.</summary>
        [Test]
        public void FirstRunOverlayUxml_HasAllRequiredElements()
        {
            VisualTreeAsset? asset = Resources.Load<VisualTreeAsset>(FirstRunOverlay.LayoutPath);
            Assert.That(asset, Is.Not.Null);

            VisualElement root = asset!.CloneTree();
            Assert.That(root.Q<VisualElement>(FirstRunOverlay.RootName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(FirstRunOverlay.ScrimName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(FirstRunOverlay.PremiseCardName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.PremiseCloseName), Is.Not.Null);
            Assert.That(root.Q<Label>(FirstRunOverlay.PremiseTitleName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(FirstRunOverlay.PremisePictureName), Is.Not.Null);
            Assert.That(root.Q<Label>(FirstRunOverlay.PremiseBodyName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.PremiseSkipName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.PremiseNextName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(FirstRunOverlay.NameCardName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.NameCloseName), Is.Not.Null);
            Assert.That(root.Q<TextField>(FirstRunOverlay.NameInputName), Is.Not.Null);
            Assert.That(root.Q<Label>(FirstRunOverlay.NameErrorName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.NameLaterName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.NameConfirmName), Is.Not.Null);
            Assert.That(root.Q<VisualElement>(FirstRunOverlay.NotifyCardName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.NotifyCloseName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.NotifyLaterName), Is.Not.Null);
            Assert.That(root.Q<Button>(FirstRunOverlay.NotifyAllowName), Is.Not.Null);
        }
    }
}
