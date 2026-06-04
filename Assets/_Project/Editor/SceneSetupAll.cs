using UnityEditor;
using UnityEngine;

namespace Pitfall.EditorTools
{
    /// <summary>Baut alle Meilenstein-Test-Szenen neu auf (gemeinsame Helfer/Assets aktualisieren).</summary>
    public static class SceneSetupAll
    {
        [MenuItem("Tools/Pitfall/Setup All Scenes")]
        public static void Build()
        {
            M1SceneSetup.Build();
            M2SceneSetup.Build();
            M3SceneSetup.Build();
            M4SceneSetup.Build();
            M5SceneSetup.Build();
            M6SceneSetup.Build();
            Level1Setup.Build();
            MainMenuSetup.Build();
            Debug.Log("[SceneSetupAll] Alle Szenen neu erstellt.");
        }
    }
}
