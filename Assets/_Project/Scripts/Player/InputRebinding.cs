using UnityEngine;
using UnityEngine.InputSystem;

namespace Pitfall.Player
{
    /// <summary>
    /// Persistenz für umbelegte Tasten/Buttons. Speichert nur die Abweichungen
    /// (Binding-Overrides) als JSON in den <see cref="PlayerPrefs"/> und legt sie
    /// beim Spielstart wieder über das <see cref="InputActionAsset"/>. Zusätzlich
    /// wird das bevorzugte Steuerschema (Tastatur/Controller) gemerkt – der
    /// „Steuerung"-Screen zeigt/ändert dann die Belegung des gewählten Schemas.
    /// </summary>
    public static class InputRebinding
    {
        private const string OverridesKey = "pitfall.input.overrides";
        private const string SchemeKey = "pitfall.input.scheme";

        public const string KeyboardScheme = "Keyboard&Mouse";
        public const string GamepadScheme = "Gamepad";

        /// <summary>Legt gespeicherte Umbelegungen über das Asset (beim Spielstart aufrufen).</summary>
        public static void ApplyOverrides(InputActionAsset asset)
        {
            if (asset == null)
                return;
            string json = PlayerPrefs.GetString(OverridesKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
                asset.LoadBindingOverridesFromJson(json);
        }

        /// <summary>Sichert die aktuellen Umbelegungen des Assets dauerhaft.</summary>
        public static void SaveOverrides(InputActionAsset asset)
        {
            if (asset == null)
                return;
            PlayerPrefs.SetString(OverridesKey, asset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        /// <summary>Setzt alle Umbelegungen auf den Auslieferungszustand zurück.</summary>
        public static void ResetOverrides(InputActionAsset asset)
        {
            if (asset != null)
                asset.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(OverridesKey);
            PlayerPrefs.Save();
        }

        /// <summary>Bevorzugtes Steuerschema (Standard: Tastatur).</summary>
        public static string PreferredScheme
        {
            get => PlayerPrefs.GetString(SchemeKey, KeyboardScheme);
            set { PlayerPrefs.SetString(SchemeKey, value); PlayerPrefs.Save(); }
        }
    }
}
