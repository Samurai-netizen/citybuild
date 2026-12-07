#nullable enable

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace CityBuilder.Client.Editor
{
    /// <summary>
    /// The UI kit gallery (CR-0014): the menu <c>CityBuilder/UI kit gallery</c> opens a new scene whose UI document shows <see cref="LayoutPath"/>, one of
    /// every kit piece in its states, with the game's panel settings, for the owner's look in the Game view or the Device Simulator and as the picture
    /// the M1-07 skin dresses. Editor only: the gallery is not in a player build.
    /// </summary>
    public static class KitGallery
    {
        /// <summary>The gallery's layout.</summary>
        public const string LayoutPath = "Assets/_Project/Editor/UI/KitGallery.uxml";

        /// <summary>The name of the game object that holds the gallery's UI document.</summary>
        public const string ObjectName = "KitGallery";

        /// <summary>Opens a new scene (after asking to save the open one) with the gallery in it.</summary>
        [MenuItem("CityBuilder/UI kit gallery")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Selection.activeGameObject = Build(scene);
        }

        /// <summary>Puts a game object with a UI document that shows the gallery into a scene, and returns it.</summary>
        /// <param name="scene">The scene to put it in.</param>
        public static GameObject Build(Scene scene)
        {
            var gallery = new GameObject(ObjectName);
            SceneManager.MoveGameObjectToScene(gallery, scene);
            var document = gallery.AddComponent<UIDocument>();
            document.panelSettings = Resources.Load<PanelSettings>("UI/PanelSettings");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(LayoutPath);
            return gallery;
        }
    }
}
