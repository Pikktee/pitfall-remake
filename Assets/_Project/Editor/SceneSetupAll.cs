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
            // Globales Post-FX-Profil konfigurieren (greift in allen Szenen mit PP-Kamera).
            PostFxSetup.Configure();
            // Mechanik-Playgrounds (Entwickler-Referenz)
            M1SceneSetup.Build();
            M2SceneSetup.Build();
            M3SceneSetup.Build();
            M4SceneSetup.Build();
            M5SceneSetup.Build();
            M6SceneSetup.Build();
            // Die 10 echten Spiel-Level (Level1 … Level10)
            LevelsSetup.BuildAll();
            // Steuerung-/Tastenbelegungs-Screen
            ControlsSetup.Build();
            // Hauptmenü als Build-Index 0 (Startszene)
            MainMenuSetup.Build();
            Debug.Log("[SceneSetupAll] Alle Szenen neu erstellt.");
        }
    }
}
