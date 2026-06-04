using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pitfall.Core
{
    /// <summary>
    /// Zentrale Szenen-Navigation. Setzt vor jedem Laden <c>Time.timeScale</c>
    /// zurück (Game-Over/Win frieren die Zeit ein). Szenennamen müssen in den
    /// Build Settings stehen. Der Levelfluss ist eine durchnummerierte Kette
    /// <c>Level1 … Level{LevelCount}</c>; nach dem letzten Level geht es zurück
    /// ins Hauptmenü (durchgespielt).
    /// </summary>
    public static class SceneNavigator
    {
        public const string MainMenu = "MainMenu";

        /// <summary>Steuerungs-/Tastenbelegungs-Screen (vom Hauptmenü erreichbar).</summary>
        public const string Controls = "Controls";

        /// <summary>Anzahl der echten Spiel-Level (Level1 … Level{LevelCount}).</summary>
        public const int LevelCount = 10;

        /// <summary>Erstes Level (Startpunkt aus dem Hauptmenü).</summary>
        public const string Level1 = "Level1";

        /// <summary>Szenenname zu einer Levelnummer (1-basiert).</summary>
        public static string LevelName(int number) => $"Level{number}";

        public static void Load(string sceneName)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneName);
        }

        /// <summary>Lädt das angegebene Level (auf 1…LevelCount begrenzt).</summary>
        public static void LoadLevel(int number)
        {
            Load(LevelName(Mathf.Clamp(number, 1, LevelCount)));
        }

        /// <summary>
        /// Levelnummer der aktiven Szene (aus dem Namen "Level{n}"), oder 0, wenn
        /// die aktive Szene kein nummeriertes Level ist (Menü/Playground).
        /// </summary>
        public static int CurrentLevelNumber()
        {
            string name = SceneManager.GetActiveScene().name;
            const string prefix = "Level";
            if (name.StartsWith(prefix) && int.TryParse(name.Substring(prefix.Length), out int n))
                return n;
            return 0;
        }

        /// <summary>True, wenn nach dem aktuellen Level noch ein weiteres folgt.</summary>
        public static bool HasNextLevel()
        {
            int n = CurrentLevelNumber();
            return n >= 1 && n < LevelCount;
        }

        /// <summary>
        /// Lädt das nächste Level. Nach dem letzten Level (oder aus einer
        /// Nicht-Level-Szene) zurück ins Hauptmenü.
        /// </summary>
        public static void LoadNextLevel()
        {
            int n = CurrentLevelNumber();
            if (n >= 1 && n < LevelCount)
                LoadLevel(n + 1);
            else
                Load(MainMenu);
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
