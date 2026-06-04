using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pitfall.Core
{
    /// <summary>
    /// Zentrale Szenen-Navigation. Setzt vor jedem Laden <c>Time.timeScale</c>
    /// zurück (Game-Over/Win frieren die Zeit ein). Szenennamen müssen in den
    /// Build Settings stehen.
    /// </summary>
    public static class SceneNavigator
    {
        public const string MainMenu = "MainMenu";
        public const string Level1 = "Level1";

        public static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        /// <summary>Lädt die aktuelle Szene neu (Neuversuch).</summary>
        public static void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
