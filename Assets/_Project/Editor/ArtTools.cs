using UnityEditor;
using UnityEngine;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Editor-Helfer für die prozeduralen Platzhalter-Sprites. <see cref="PlaceholderArt.Make"/>
    /// cacht jede PNG und lädt sie beim nächsten Lauf wieder, statt neu zu zeichnen. Nach einer
    /// Stil-Änderung zeichnet dieser Menüpunkt alle Sprites einmal neu (<b>in-place</b>, GUIDs
    /// bleiben erhalten) und baut zugleich alle Szenen neu auf – in EINEM Schritt, damit nie ein
    /// leerer Zwischenzustand (fehlende Sprites) oder gebrochene Asset-Referenzen entstehen.
    ///
    /// Headless nutzbar: <c>-executeMethod Pitfall.EditorTools.ArtTools.RegenerateArt</c>.
    /// </summary>
    internal static class ArtTools
    {
        [MenuItem("Tools/Pitfall/Regenerate Art")]
        public static void RegenerateArt()
        {
            PlaceholderArt.ForceRedraw = true;
            PlaceholderArt.ClearRedrawTracking();
            try
            {
                // Zeichnet beim Bauen jeden Sprite einmal in-place neu und verdrahtet alle Szenen frisch.
                SceneSetupAll.Build();
            }
            finally
            {
                PlaceholderArt.ForceRedraw = false;
            }

            Debug.Log("[ArtTools] Alle Sprites neu gezeichnet (in-place) und alle Szenen neu aufgebaut.");
            if (!Application.isBatchMode)
                EditorUtility.DisplayDialog("Pitfall – Regenerate Art",
                    "Alle Sprites neu gezeichnet und alle Szenen neu aufgebaut.", "OK");
        }
    }
}
