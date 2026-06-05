using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Konfiguriert das globale URP-Default-Volume-Profil (<c>Assets/DefaultVolumeProfile.asset</c>,
    /// in den URP Global Settings als Default referenziert) – es greift damit in allen Szenen,
    /// sobald die Kamera Post-Processing rendert (siehe <see cref="M1SceneSetup.CreateCameraRig"/>).
    ///
    /// Bewusst dezente Startwerte (Isaac/Brotato-Anmutung): Bloom lässt helle Bereiche und die
    /// 2D-Akzentlichter (Feuer, Schätze, Ziel-Glyphe) glühen, ColorAdjustments hebt Sättigung/
    /// Kontrast leicht an, eine subtile Vignette rahmt das Bild. Alle Werte sind im Volume-
    /// Profil-Inspector live nachjustierbar (kein Recompile nötig). Idempotent.
    /// </summary>
    public static class PostFxSetup
    {
        private const string ProfilePath = "Assets/DefaultVolumeProfile.asset";

        [MenuItem("Tools/Pitfall/Setup Post-FX")]
        public static void Configure()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                Debug.LogWarning($"[PostFxSetup] Volume-Profil nicht gefunden: {ProfilePath}");
                return;
            }

            // Bloom: dezenter Glow auf helle Bereiche + HDR-2D-Lichter.
            if (!profile.TryGet(out Bloom bloom))
                bloom = profile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.overrideState = true; bloom.threshold.value = 0.9f;
            bloom.intensity.overrideState = true; bloom.intensity.value = 0.5f;
            bloom.scatter.overrideState = true; bloom.scatter.value = 0.7f;

            // Color Adjustments: etwas sattere, kontrastreichere Anmutung.
            if (!profile.TryGet(out ColorAdjustments color))
                color = profile.Add<ColorAdjustments>(true);
            color.active = true;
            color.saturation.overrideState = true; color.saturation.value = 12f;
            color.contrast.overrideState = true; color.contrast.value = 6f;

            // Vignette: subtile Bildrahmung.
            if (!profile.TryGet(out Vignette vignette))
                vignette = profile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.overrideState = true; vignette.intensity.value = 0.28f;
            vignette.smoothness.overrideState = true; vignette.smoothness.value = 0.4f;

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            Debug.Log("[PostFxSetup] Post-FX (Bloom/ColorAdjustments/Vignette) im Default-Profil konfiguriert.");
        }
    }
}
