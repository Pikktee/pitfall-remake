using System.Collections.Generic;
using System.IO;
using Pitfall.UI;
using Pitfall.Visual;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal; // Light2D
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Baut das Hauptmenü als stimmungsvolle, beleuchtete Dschungel-Lichtung im
    /// Abendlicht: Dschungel-Parallax + Abenteurer, glühender Schatz, flackerndes
    /// Lagerfeuer, hängende Liane, Ruinen-Totem und Glühwürmchen. Darüber die UI:
    /// geschnitzter Gold-Titel, Untertitel und Holzschild-Buttons („Spielen"/
    /// „Beenden"), plus Menü-Musik (pitfall-main, Loop). Build-Index 0 (Startszene).
    ///
    /// Menü "Tools/Pitfall/Setup Main Menu" oder headless via
    /// -executeMethod Pitfall.EditorTools.MainMenuSetup.Build
    /// </summary>
    public static class MainMenuSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string MusicMain = "Assets/_Project/Audio/Music/pitfall-main.mp3";

        private static readonly Color Warm = new Color(1f, 0.62f, 0.22f);
        private static readonly Color Gold = new Color(0.95f, 0.76f, 0.20f);

        [MenuItem("Tools/Pitfall/Setup Main Menu")]
        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            CreateMenuDecor();                                   // Welt-Sprites + Akzentlichter (werden beleuchtet)
            VisualSetup.ApplyLighting(VisualSetup.Dusk);         // lit-Material + warmes Global-Light
            VisualSetup.CreateParallaxBackground(VisualSetup.Dusk, -28f, 28f); // Backdrop (bleibt hell)
            CreateMenuFireflies();                               // Funken/Glühwürmchen für Leben
            CreateMenuMusic();

            UiSetup.EnsureEventSystem();
            CreateMenuUi();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneFirst(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[MainMenuSetup] Szene erstellt: {ScenePath}");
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
            go.AddComponent<AudioListener>(); // ohne Listener keine Audioausgabe
        }

        // ---------- Dekorative Szene ----------

        private static void CreateMenuDecor()
        {
            var root = new GameObject("MenuScene").transform;

            // Boden-Lichtung
            Decor(root, "Ground", new Vector3(0f, -4f, 0f), PlaceholderArt.GroundTile(), new Vector3(46f, 3f, 1f), 0);

            // Abenteurer (links, schaut nach rechts ins Bild)
            Decor(root, "Hero", new Vector3(-6.5f, -1.8f, 0f), PlaceholderArt.Player(), new Vector3(1.7f, 1.7f, 1f), 10);

            // Glühender, schwebender Schatz
            var treasure = Decor(root, "Treasure", new Vector3(5f, -1.5f, 0f), PlaceholderArt.Treasure(),
                new Vector3(1.1f, 1.1f, 1f), 8);
            treasure.gameObject.AddComponent<CollectibleBob>();
            MenuGlow(treasure.transform, Gold, 1.0f, 2.6f);

            // Lagerfeuer (Flamme + flackerndes Warmlicht)
            Decor(root, "Campfire", new Vector3(7.6f, -1.9f, 0f), PlaceholderArt.Flame(), new Vector3(0.9f, 1.0f, 1f), 9);
            VisualSetup.AddPointLight("CampfireGlow", new Vector2(7.6f, -1.3f), Warm, 1.7f, 4.5f, VisualSetup.LightFx.Flicker);

            // Ruinen-Totem (rechts, gerade noch im Bild)
            Decor(root, "Totem", new Vector3(9.6f, -1f, 0f), PlaceholderArt.ExitTotem(), new Vector3(1.3f, 1.3f, 1f), 5);
            VisualSetup.AddPointLight("TotemGlow", new Vector2(9.6f, 0f), Gold, 0.9f, 3f, VisualSetup.LightFx.Pulse);

            // Hängende Liane (links oben) – Dschungel-Flair
            M3SceneSetup.CreateVine("MenuVine", -9.8f, 7f, 5.5f, 2f);
        }

        private static SpriteRenderer Decor(Transform parent, string name, Vector3 pos, Sprite sprite,
            Vector3 scale, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.sortingOrder = order;
            return sr;
        }

        private static void MenuGlow(Transform parent, Color color, float intensity, float radius)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.3f;
            go.AddComponent<GlowPulse>();
        }

        private static void CreateMenuFireflies()
        {
            var root = new GameObject("Fireflies").transform;
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Lerp(-11f, 11f, (i + 0.5f) / 6f);
                float y = 1.5f + PixelCanvas.Hash01(i, 9, 6) * 4f;
                var go = new GameObject($"Firefly_{i}");
                go.transform.SetParent(root);
                go.transform.position = new Vector3(x, y, 0f);
                go.transform.localScale = Vector3.one * 0.18f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PlaceholderArt.Disc();
                sr.color = new Color(1f, 0.92f, 0.6f);
                sr.sortingOrder = 15;
                var light = go.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = new Color(1f, 0.92f, 0.6f);
                light.intensity = 0.4f;
                light.pointLightOuterRadius = 1.2f;
                var w = go.AddComponent<FireflyWander>();
                var so = new SerializedObject(w);
                so.FindProperty("phase").floatValue = i * 1.3f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateMenuMusic()
        {
            AssetDatabase.ImportAsset(MusicMain, ImportAssetOptions.ForceSynchronousImport);
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicMain);

            var go = new GameObject("MenuMusic");
            var src = go.AddComponent<AudioSource>();
            src.clip = clip; // direkte Asset-Zuweisung -> überlebt SaveScene
            src.loop = true;
            src.playOnAwake = true;
            src.volume = 0.6f;
        }

        // ---------- UI ----------

        private static void CreateMenuUi()
        {
            Font font = UiSetup.Font();
            Canvas canvas = UiSetup.CreateCanvas("Menu");
            Transform c = canvas.transform;

            // Vollbild-Vignette: dunkelt die Ränder ab (Lesbarkeit), blockt keine Klicks.
            Image vignette = UiSetup.CreatePanelImage(c, "Vignette", Color.white);
            vignette.sprite = PlaceholderArt.Vignette();
            vignette.type = Image.Type.Simple;
            vignette.raycastTarget = false;

            Text title = UiSetup.CreateText(c, "Title", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(1400f, 240f),
                150, TextAnchor.MiddleCenter, Gold, "PITFALL");
            title.fontStyle = FontStyle.Bold;
            AddShadow(title.gameObject, new Color(0f, 0f, 0f, 0.6f), new Vector2(5f, -5f));
            AddOutline(title.gameObject, new Color(0.22f, 0.12f, 0.03f, 1f), new Vector2(3f, -3f));

            Text subtitle = UiSetup.CreateText(c, "Subtitle", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1400f, 80f),
                46, TextAnchor.MiddleCenter, new Color(0.95f, 0.92f, 0.80f), "— Dschungel-Abenteuer —");
            AddOutline(subtitle.gameObject, new Color(0f, 0f, 0f, 0.85f), new Vector2(2f, -2f));

            Button play = UiSetup.CreateButton(c, "PlayButton", font, "Spielen",
                new Vector2(0f, -40f), new Vector2(400f, 86f));
            Button quit = UiSetup.CreateButton(c, "QuitButton", font, "Beenden",
                new Vector2(0f, -145f), new Vector2(400f, 86f));

            Text hint = UiSetup.CreateText(c, "Hint", font,
                new Vector2(0.5f, 0f), new Vector2(0f, 44f), new Vector2(1500f, 50f),
                26, TextAnchor.MiddleCenter, new Color(0.90f, 0.90f, 0.86f),
                "WASD/Pfeile bewegen · Leertaste springen · ↓ = Leiter greifen · in der Luft an Lianen greifen");
            AddOutline(hint.gameObject, new Color(0f, 0f, 0f, 0.8f), new Vector2(1.5f, -1.5f));

            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            var so = new SerializedObject(controller);
            so.FindProperty("playButton").objectReferenceValue = play;
            so.FindProperty("quitButton").objectReferenceValue = quit;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddShadow(GameObject go, Color color, Vector2 distance)
        {
            var s = go.AddComponent<Shadow>();
            s.effectColor = color;
            s.effectDistance = distance;
        }

        private static void AddOutline(GameObject go, Color color, Vector2 distance)
        {
            var o = go.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = distance;
        }

        private static void AddSceneFirst(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
