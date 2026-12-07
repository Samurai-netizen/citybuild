#nullable enable

using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using CityBuilder.Client.Presentation.Ui;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Tests.EditMode.Presentation.Ui
{
    /// <summary>
    /// The UI kit gallery (CR-0014): the Editor puts a UI document with the gallery and the game's panel settings into a scene, and the gallery shows
    /// every kit block and every template, so the owner sees the whole kit in one place.
    /// </summary>
    public sealed class KitGalleryTests
    {
        /// <summary>
        /// The gallery's Editor class, found by name: the EditMode tests reference only the simulation and the three runtime assemblies (an architecture
        /// rule, <c>ClientAssemblyTests</c>), so they reach the Editor assembly by reflection.
        /// </summary>
        private static System.Type GalleryType()
        {
            System.Type? type = System.Type.GetType("CityBuilder.Client.Editor.KitGallery, CityBuilder.Client.Editor");
            Assert.That(type, Is.Not.Null, "CityBuilder.Client.Editor.KitGallery is missing");
            return type!;
        }

        /// <summary>The value of a string constant of the gallery's Editor class.</summary>
        private static string Constant(string name) => (string)GalleryType().GetField(name)!.GetRawConstantValue();

        /// <summary>The gallery's layout path, <c>LayoutPath</c>.</summary>
        private static string LayoutPath => Constant("LayoutPath");

        /// <summary>The gallery game object holds a UI document with the gallery's layout and the game's panel settings.</summary>
        [Test]
        public void Build_PutsADocumentWithTheGalleryIntoTheScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            GameObject? gallery = null;
            try
            {
                gallery = (GameObject)GalleryType().GetMethod("Build")!.Invoke(null, new object[] { scene });

                Assert.That(gallery.scene, Is.EqualTo(scene));
                Assert.That(gallery.name, Is.EqualTo(Constant("ObjectName")));
                var document = gallery.GetComponent<UIDocument>();
                Assert.That(document, Is.Not.Null);
                Assert.That(document.visualTreeAsset, Is.EqualTo(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath)));
                Assert.That(document.visualTreeAsset, Is.Not.Null);
                Assert.That(document.panelSettings, Is.EqualTo(Resources.Load<PanelSettings>("UI/PanelSettings")));
            }
            finally
            {
                if (gallery != null)
                {
                    Object.DestroyImmediate(gallery);
                }
            }
        }

        /// <summary>
        /// Every kit block appears in the gallery (in its own markup or in a template it shows), except the plumbing that cannot be seen: <c>hidden</c> and
        /// the full-screen <c>layer</c>.
        /// </summary>
        [Test]
        public void TheGallery_ShowsEveryBlock()
        {
            VisualElement root = Gallery();
            var shown = new HashSet<string>();
            root.Query<VisualElement>().ForEach(element => shown.UnionWith(element.GetClasses()));

            foreach (string block in UiKit.Blocks)
            {
                if (block == UiKit.Hidden || block.StartsWith("layer"))
                {
                    continue;
                }

                Assert.That(shown, Does.Contain(block), "the gallery shows no ." + block);
            }
        }

        /// <summary>The gallery shows the templates of the pieces made of several elements: their parts are in it.</summary>
        [Test]
        public void TheGallery_ShowsTheTemplates()
        {
            VisualElement root = Gallery();

            foreach (string part in new[] { UiKit.CloseName, UiKit.MinusName, UiKit.PlusName, UiKit.FillName, UiKit.AmountName, UiKit.ActionName })
            {
                Assert.That(root.Q(part), Is.Not.Null, "the gallery has no " + part);
            }
        }

        /// <summary>The gallery imports the shared stylesheet, so it shows the kit as the screens show it.</summary>
        [Test]
        public void TheGallery_ImportsTheSharedStylesheet()
        {
            string text = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Application.dataPath)!, LayoutPath));

            Assert.That(Regex.IsMatch(text, @"<Style src=""[^""]*Resources/UI/Common\.uss"""), Is.True);
        }

        /// <summary>Loads the gallery's layout and builds its tree.</summary>
        private static VisualElement Gallery()
        {
            var asset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
            Assert.That(asset, Is.Not.Null, LayoutPath + " is missing");
            return asset.Instantiate();
        }
    }
}
