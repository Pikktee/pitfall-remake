using System.Collections.Generic;
using System.IO;
using Pitfall.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Baut den „Steuerung"-Screen: zeigt die Tastenbelegung des gewählten Schemas
    /// (Tastatur/Controller), erlaubt interaktives Umbelegen, das Umschalten des
    /// Schemas und das Zurücksetzen. Optik passend zum Spiel (Dschungel-Backdrop,
    /// Vignette, geschnitzter Titel, Holzschild-Buttons). Voll per Tastatur bedienbar.
    ///
    /// Menü "Tools/Pitfall/Setup Controls" oder headless via
    /// -executeMethod Pitfall.EditorTools.ControlsSetup.Build
    /// </summary>
    public static class ControlsSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Controls.unity";
        private const int RowPool = 6;

        private static readonly Color Gold = new Color(0.95f, 0.76f, 0.20f);
        private static readonly Color Cream = new Color(1f, 0.96f, 0.85f);

        [MenuItem("Tools/Pitfall/Setup Controls")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            VisualSetup.ApplyLighting(VisualSetup.Dusk);
            VisualSetup.CreateParallaxBackground(VisualSetup.Dusk, -22f, 22f);

            UiSetup.EnsureEventSystem();
            CreateUi();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            M1SceneSetup.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[ControlsSetup] Szene erstellt: {ScenePath}");
        }

        private static void CreateCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.backgroundColor = new Color(0.10f, 0.09f, 0.13f);
            go.transform.position = new Vector3(0f, 2f, -10f);
            go.AddComponent<AudioListener>();
        }

        private static void CreateUi()
        {
            Font font = UiSetup.Font();
            Canvas canvas = UiSetup.CreateCanvas("ControlsUI");
            Transform c = canvas.transform;

            // Vignette für Lesbarkeit.
            Image vignette = UiSetup.CreatePanelImage(c, "Vignette", Color.white);
            vignette.sprite = PlaceholderArt.Vignette();
            vignette.raycastTarget = false;

            // Dunkles Panel hinter der Liste.
            Image panel = CreateBox(c, "Panel", new Vector2(0f, 0f), new Vector2(1180f, 860f),
                new Color(0.06f, 0.07f, 0.10f, 0.72f));

            Text title = UiSetup.CreateText(c, "Title", font, new Vector2(0.5f, 0.5f),
                new Vector2(0f, 360f), new Vector2(1000f, 120f), 84, TextAnchor.MiddleCenter, Gold, "STEUERUNG");
            title.fontStyle = FontStyle.Bold;
            AddOutline(title.gameObject, new Color(0.22f, 0.12f, 0.03f, 1f), new Vector2(3f, -3f));

            Text schemeLabel = UiSetup.CreateText(c, "SchemeLabel", font, new Vector2(0.5f, 0.5f),
                new Vector2(-220f, 270f), new Vector2(620f, 60f), 40, TextAnchor.MiddleLeft, Cream,
                "Aktuelles Schema: Tastatur");
            AddOutline(schemeLabel.gameObject, new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));

            Button schemeToggle = UiSetup.CreateButton(c, "SchemeToggle", font, "Schema wechseln",
                new Vector2(330f, 272f), new Vector2(360f, 70f));

            // Belegungs-Zeilen (Pool): Aktion | aktuelle Taste | „Ändern".
            var rows = new List<GameObject>();
            var labels = new List<Text>();
            var values = new List<Text>();
            var buttons = new List<Button>();
            float startY = 170f;
            float spacing = 78f;
            for (int i = 0; i < RowPool; i++)
            {
                float y = startY - i * spacing;
                var rowGo = new GameObject($"Row_{i}");
                rowGo.transform.SetParent(c, false);
                var rrt = rowGo.AddComponent<RectTransform>();
                rrt.anchorMin = rrt.anchorMax = rrt.pivot = new Vector2(0.5f, 0.5f);
                rrt.anchoredPosition = new Vector2(0f, y);
                rrt.sizeDelta = new Vector2(1040f, 70f);

                Text label = UiSetup.CreateText(rowGo.transform, "Label", font, new Vector2(0.5f, 0.5f),
                    new Vector2(-330f, 0f), new Vector2(380f, 60f), 34, TextAnchor.MiddleLeft, Cream, "Aktion");
                AddOutline(label.gameObject, new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));
                Text value = UiSetup.CreateText(rowGo.transform, "Value", font, new Vector2(0.5f, 0.5f),
                    new Vector2(70f, 0f), new Vector2(320f, 60f), 34, TextAnchor.MiddleCenter, Gold, "—");
                AddOutline(value.gameObject, new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));
                Button btn = UiSetup.CreateButton(rowGo.transform, "Rebind", font, "Ändern",
                    new Vector2(360f, 0f), new Vector2(200f, 60f));

                rows.Add(rowGo);
                labels.Add(label);
                values.Add(value);
                buttons.Add(btn);
            }

            Button reset = UiSetup.CreateButton(c, "ResetButton", font, "Zurücksetzen",
                new Vector2(-220f, -330f), new Vector2(340f, 74f));
            Button back = UiSetup.CreateButton(c, "BackButton", font, "Zurück",
                new Vector2(220f, -330f), new Vector2(340f, 74f));

            var controller = canvas.gameObject.AddComponent<ControlsScreenController>();
            var so = new SerializedObject(controller);
            so.FindProperty("schemeLabel").objectReferenceValue = schemeLabel;
            so.FindProperty("schemeToggleButton").objectReferenceValue = schemeToggle;
            so.FindProperty("resetButton").objectReferenceValue = reset;
            so.FindProperty("backButton").objectReferenceValue = back;
            WireArray(so, "rows", rows.ConvertAll(g => (Object)g));
            WireArray(so, "rowLabels", labels.ConvertAll(t => (Object)t));
            WireArray(so, "rowValues", values.ConvertAll(t => (Object)t));
            WireArray(so, "rowButtons", buttons.ConvertAll(b => (Object)b));
            so.ApplyModifiedPropertiesWithoutUndo();

            // Tastatur-/Gamepad-Fokus.
            var focus = canvas.gameObject.AddComponent<MenuFocus>();
            focus.EditorSetTarget(schemeToggle.gameObject);
        }

        private static void WireArray(SerializedObject so, string prop, List<Object> items)
        {
            SerializedProperty p = so.FindProperty(prop);
            p.arraySize = items.Count;
            for (int i = 0; i < items.Count; i++)
                p.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }

        private static Image CreateBox(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void AddOutline(GameObject go, Color color, Vector2 distance)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = distance;
        }
    }
}
