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
    /// Baut das Hauptmenü: Jungle-Backdrop (statischer Parallax-Hintergrund),
    /// abdunkelndes Overlay, Titel + „Spielen"/„Beenden"-Buttons und die
    /// Menü-Musik (pitfall-main, Loop). Liegt als Build-Index 0 (Startszene).
    ///
    /// Menü "Tools/Pitfall/Setup Main Menu" oder headless via
    /// -executeMethod Pitfall.EditorTools.MainMenuSetup.Build
    /// </summary>
    public static class MainMenuSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string MusicMain = "Assets/_Project/Audio/Music/pitfall-main.mp3";

        [MenuItem("Tools/Pitfall/Setup Main Menu")]
        public static void Build()
        {
            Sprite square = M1SceneSetup.GetOrCreateSquareSprite();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCamera();
            VisualSetup.CreateParallaxBackground(square); // dekorativer (statischer) Backdrop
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
            cam.backgroundColor = new Color(0.16f, 0.18f, 0.25f);
            go.transform.position = new Vector3(0f, 2f, -10f);
            go.AddComponent<AudioListener>(); // ohne Listener keine Audioausgabe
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

        private static void CreateMenuUi()
        {
            Font font = UiSetup.Font();
            Canvas canvas = UiSetup.CreateCanvas("Menu");
            Transform c = canvas.transform;

            // Abdunkelndes Overlay für Lesbarkeit (blockt keine Klicks).
            Image dim = UiSetup.CreatePanelImage(c, "Dim", new Color(0f, 0f, 0f, 0.35f));
            dim.raycastTarget = false;

            UiSetup.CreateText(c, "Title", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1200f, 200f),
                120, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.25f), "PITFALL");
            UiSetup.CreateText(c, "Subtitle", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(1200f, 80f),
                44, TextAnchor.MiddleCenter, new Color(0.9f, 0.95f, 0.9f), "Remake");

            Button play = UiSetup.CreateButton(c, "PlayButton", font, "Spielen",
                new Vector2(0f, -20f), new Vector2(360f, 72f));
            Button quit = UiSetup.CreateButton(c, "QuitButton", font, "Beenden",
                new Vector2(0f, -110f), new Vector2(360f, 72f));

            UiSetup.CreateText(c, "Hint", font,
                new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1400f, 50f),
                26, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f),
                "WASD/Pfeile bewegen · Leertaste springen · runter = Leiter greifen");

            var controller = canvas.gameObject.AddComponent<MainMenuController>();
            var so = new SerializedObject(controller);
            so.FindProperty("playButton").objectReferenceValue = play;
            so.FindProperty("quitButton").objectReferenceValue = quit;
            so.ApplyModifiedPropertiesWithoutUndo();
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
