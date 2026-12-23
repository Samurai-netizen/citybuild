using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CityBuilder.Client.Presentation.Bootstrap
{
    /// <summary>
    /// Creates the one <see cref="GameRoot"/> when the Bootstrap scene loads, so the scene file can stay empty and never needs
    /// hand-editing (core-instructions/09). A <see cref="GameRoot"/> that is already in the scene is kept: the scene never gets two.
    /// </summary>
    internal static class GameBootstrap
    {
        /// <summary>The name of the scene that gets a <see cref="GameRoot"/> (<c>Assets/Scenes/Bootstrap.unity</c>).</summary>
        internal const string BootstrapSceneName = "Bootstrap";

        /// <summary>
        /// Hides the development watermark and registers <see cref="OnSceneLoaded"/> before the first scene. Unsubscribing first keeps a
        /// single handler when Domain Reload is off and Play Mode starts again in the same domain.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            Watermark.showDeveloperWatermark = false;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Adds a <see cref="GameRoot"/> to the Bootstrap scene when it loads without one; other scenes are left alone.</summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != BootstrapSceneName || ContainsGameRoot(scene))
            {
                return;
            }

            // The new object goes into the loaded scene, not the active one: they differ when Bootstrap is loaded additively.
            var gameRootObject = new GameObject(nameof(GameRoot));
            SceneManager.MoveGameObjectToScene(gameRootObject, scene);
            gameRootObject.AddComponent<GameRoot>();
        }

        /// <summary>Whether the scene already has a <see cref="GameRoot"/> on any of its objects, inactive ones included.</summary>
        private static bool ContainsGameRoot(Scene scene)
        {
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (rootObject.GetComponentInChildren<GameRoot>(true) != null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
