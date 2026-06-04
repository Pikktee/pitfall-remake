using System.IO;
using Pitfall.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Baut die 10 echten Spiel-Level (Level1 … Level10) programmatisch über den
    /// datengetriebenen <see cref="LevelBuilder"/> + <see cref="LevelCatalog"/>.
    /// Jedes Level: Section-Verkettung, themengerechte Optik (Tag/Dämmerung/Nacht),
    /// Beleuchtung, Parallax, Audio, HUD, Levelziel. Reihenfolge im Hauptmenü:
    /// Spielen → Level1 → „Weiter" → … → Level10 → „Durchgespielt".
    ///
    /// Menü "Tools/Pitfall/Setup All Levels" oder headless via
    /// -executeMethod Pitfall.EditorTools.LevelsSetup.BuildAll
    /// </summary>
    public static class LevelsSetup
    {
        // Timer je Level (Sekunden), ~Länge/4.5 + Puffer, nach oben knapper.
        private static readonly float[] Timers =
            { 0f, 120f, 135f, 155f, 175f, 195f, 215f, 235f, 255f, 280f, 310f };

        [MenuItem("Tools/Pitfall/Setup All Levels")]
        public static void BuildAll()
        {
            for (int n = 1; n <= SceneNavigator.LevelCount; n++)
                BuildLevel(n);
            Debug.Log($"[LevelsSetup] {SceneNavigator.LevelCount} Level neu erstellt.");
        }

        public static void BuildLevel(int n)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var builder = new LevelBuilder(n);
            LevelCatalog.Define(builder);

            string path = $"Assets/_Project/Scenes/Level{n}.unity";
            float timer = (n >= 0 && n < Timers.Length) ? Timers[n] : 200f;
            builder.Finish(path, timer);

            Debug.Log($"[LevelsSetup] Level{n} erstellt: {path}");
        }
    }
}
