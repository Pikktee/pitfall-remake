using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Zentrale uGUI-Bausteine für die Szenen-Setups: Canvas, EventSystem (mit
    /// <see cref="InputSystemUIInputModule"/>, da das Projekt nur das neue Input
    /// System nutzt), Texte und Buttons. Legacy <c>UnityEngine.UI.Text</c> mit
    /// <c>LegacyRuntime.ttf</c> (kein TMP-Essentials-Import nötig).
    /// </summary>
    internal static class UiSetup
    {
        internal static Font Font() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        internal static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Legt einen EventSystem mit Input-System-UI-Modul an (falls noch keiner existiert).</summary>
        internal static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<EventSystem>() != null)
                return;

            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            // Standard-UI-Aktionen (Navigate/Click) NICHT hier zuweisen – das schlägt im
            // Batch-Modus fehl. Das Modul weist sie zur Laufzeit in OnEnable selbst zu
            // (HasNoActions() -> AssignDefaultActions()).
            go.AddComponent<InputSystemUIInputModule>();
        }

        internal static Text CreateText(Transform parent, string name, Font font,
            Vector2 anchor, Vector2 anchoredPos, Vector2 size,
            int fontSize, TextAnchor align, Color color, string initial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var txt = go.AddComponent<Text>();
            txt.font = font;
            txt.fontSize = fontSize;
            txt.alignment = align;
            txt.color = color;
            txt.text = initial;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        /// <summary>Vollflächiges (oder zentriertes) Panel-Image.</summary>
        internal static Image CreatePanelImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color = color;
            return img;
        }

        internal static Button CreateButton(Transform parent, string name, Font font, string label,
            Vector2 anchoredPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            var img = go.AddComponent<Image>();
            img.color = new Color(0.2f, 0.5f, 0.32f, 0.95f);
            var button = go.AddComponent<Button>();
            button.targetGraphic = img;

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var txt = txtGo.AddComponent<Text>();
            txt.font = font;
            txt.text = label;
            txt.fontSize = 32;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = Color.white;

            return button;
        }
    }
}
