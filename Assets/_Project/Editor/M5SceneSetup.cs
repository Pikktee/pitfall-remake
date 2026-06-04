using System.IO;
using Pitfall.Collectibles;
using Pitfall.Core;
using Pitfall.Player;
using Pitfall.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Baut die M5-Test-Szene: Plattformen mit verteilten Schätzen, ein rollender
    /// Baumstamm als Gefahr und ein HUD (Leben/Score/Countdown/Schätze) mit
    /// Game-Over- und Win-Panel. Alle Schätze einsammeln = Win, Zeit abgelaufen
    /// oder 3 Leben verloren = Game-Over.
    ///
    /// Menü "Tools/Pitfall/Setup M5 Scene" oder headless via
    /// -executeMethod Pitfall.EditorTools.M5SceneSetup.Build
    /// </summary>
    public static class M5SceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/M5_Playground.unity";
        private const string GroundLayerName = "Ground";

        [MenuItem("Tools/Pitfall/Setup M5 Scene")]
        public static void Build()
        {
            int groundLayer = M1SceneSetup.EnsureLayer(GroundLayerName);
            Sprite square = M1SceneSetup.GetOrCreateSquareSprite();
            PlayerMovementConfig config = M1SceneSetup.GetOrCreateConfig();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            M1SceneSetup.CreateCameraRig(out CinemachineCamera vcam);
            CreateLevel(square, groundLayer);
            CreateTreasures(square);
            CreateRollingLog(square);
            M2SceneSetup.CreateDeathZone(square);

            GameObject player = M1SceneSetup.CreatePlayer(square, config, groundLayer);
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(-26f, 1.5f, 0f);
            player.transform.position = spawn.transform.position;

            vcam.Follow = player.transform;

            GameManager gm = CreateGameManager(player, spawn.transform, startingTime: 90f, haltOnEnd: true);
            CreateHud(gm);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            M1SceneSetup.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[M5SceneSetup] Szene erstellt: {ScenePath}");
        }

        private static void CreateLevel(Sprite square, int groundLayer)
        {
            var root = new GameObject("Level");
            Transform t = root.transform;

            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Floor",
                center: new Vector2(0f, -1f), size: new Vector2(64f, 2f));

            // Ein paar Plattformen in verschiedenen Höhen (Schätze erfordern Springen).
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Platform_A",
                center: new Vector2(-12f, 1f), size: new Vector2(4f, 0.5f));
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Platform_B",
                center: new Vector2(-4f, 2.5f), size: new Vector2(4f, 0.5f));
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Platform_C",
                center: new Vector2(12f, 3f), size: new Vector2(4f, 0.5f));
        }

        private static void CreateTreasures(Sprite square)
        {
            var root = new GameObject("Treasures");
            Transform t = root.transform;

            CreateTreasure(t, square, "Treasure_1", new Vector2(-20f, 0.9f), 1000);
            CreateTreasure(t, square, "Treasure_2", new Vector2(-12f, 1.9f), 1000);
            CreateTreasure(t, square, "Treasure_3", new Vector2(-4f, 3.4f), 1000);
            CreateTreasure(t, square, "Treasure_4", new Vector2(4f, 0.9f), 1000);
            CreateTreasure(t, square, "Treasure_5", new Vector2(12f, 3.9f), 1000);
            CreateTreasure(t, square, "Treasure_6", new Vector2(22f, 0.9f), 1000);
        }

        internal static void CreateTreasure(Transform parent, Sprite square, string name,
            Vector2 pos, int points)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(1f, 0.84f, 0.0f); // Gold
            sr.sortingOrder = 8;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            var treasure = go.AddComponent<Treasure>();
            var so = new SerializedObject(treasure);
            so.FindProperty("points").intValue = points;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateRollingLog(Sprite square)
        {
            var go = new GameObject("RollingLog");
            go.transform.position = new Vector3(28f, 0.5f, 0f);
            go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.5f, 0.32f, 0.16f);
            sr.sortingOrder = 5;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            var log = go.AddComponent<Pitfall.Hazards.RollingLog>();
            var so = new SerializedObject(log);
            so.FindProperty("speed").floatValue = 5f;
            so.FindProperty("minX").floatValue = 6f;
            so.FindProperty("maxX").floatValue = 28f;
            so.FindProperty("spinDegreesPerSecond").floatValue = 360f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static GameManager CreateGameManager(GameObject player, Transform spawnPoint,
            float startingTime, bool haltOnEnd)
        {
            var go = new GameObject("GameManager");
            var gm = go.AddComponent<GameManager>();

            var so = new SerializedObject(gm);
            so.FindProperty("player").objectReferenceValue = player.GetComponent<PlayerController>();
            so.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<PlayerHealth>();
            so.FindProperty("spawnPoint").objectReferenceValue = spawnPoint;
            so.FindProperty("startingLives").intValue = 3;
            so.FindProperty("respawnDelay").floatValue = 1f;
            so.FindProperty("startingTime").floatValue = startingTime; // 0 = kein Countdown
            so.FindProperty("haltOnEnd").boolValue = haltOnEnd;        // Game-Over/Win anhalten
            so.ApplyModifiedPropertiesWithoutUndo();
            return gm;
        }

        /// <summary>
        /// Baut das HUD samt Game-Over- und Win-Panel. <paramref name="winShowNext"/>:
        /// „Weiter"-Button (nächstes Level) auf dem Win-Screen (echte Level 1..9).
        /// <paramref name="winShowRestart"/>: Neuversuch auf dem Win-Screen
        /// (Playgrounds). Standard = Playground-Verhalten (Neuversuch + Hauptmenü).
        /// </summary>
        internal static void CreateHud(GameManager gm, bool winShowNext = false,
            bool winShowRestart = true, string winLabel = "GEWONNEN!")
        {
            UiSetup.EnsureEventSystem();
            Font font = UiSetup.Font();

            Canvas canvas = UiSetup.CreateCanvas("HUD");
            Transform c = canvas.transform;

            Color white = Color.white;
            Text lives = UiSetup.CreateText(c, "LivesText", font,
                new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(400f, 50f),
                36, TextAnchor.UpperLeft, white, "Leben: 3");
            Text score = UiSetup.CreateText(c, "ScoreText", font,
                new Vector2(0f, 1f), new Vector2(20f, -64f), new Vector2(400f, 50f),
                36, TextAnchor.UpperLeft, white, "Score: 0");
            Text treasures = UiSetup.CreateText(c, "TreasuresText", font,
                new Vector2(0f, 1f), new Vector2(20f, -108f), new Vector2(400f, 50f),
                36, TextAnchor.UpperLeft, white, "Schätze: 0/0");
            Text time = UiSetup.CreateText(c, "TimeText", font,
                new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(400f, 50f),
                36, TextAnchor.UpperRight, white, "Zeit: 1:30");

            GameObject gameOverPanel = CreateEndPanel(c, "GameOverPanel", font,
                "GAME OVER", new Color(1f, 0.4f, 0.4f),
                showRestart: true, showNext: false, showMenu: true);
            GameObject winPanel = CreateEndPanel(c, "WinPanel", font,
                winLabel, new Color(0.5f, 1f, 0.6f),
                showRestart: winShowRestart, showNext: winShowNext, showMenu: true);

            var hud = canvas.gameObject.AddComponent<HudController>();
            var so = new SerializedObject(hud);
            so.FindProperty("gameManager").objectReferenceValue = gm;
            so.FindProperty("livesText").objectReferenceValue = lives;
            so.FindProperty("scoreText").objectReferenceValue = score;
            so.FindProperty("timeText").objectReferenceValue = time;
            so.FindProperty("treasuresText").objectReferenceValue = treasures;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            so.FindProperty("winPanel").objectReferenceValue = winPanel;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// End-Screen-Panel (Game-Over/Win) mit Titel + den gewählten Buttons
        /// (Neuversuch / Weiter / Hauptmenü), vertikal gestapelt.
        /// </summary>
        private static GameObject CreateEndPanel(Transform parent, string name, Font font,
            string label, Color labelColor, bool showRestart, bool showNext, bool showMenu)
        {
            Image panel = UiSetup.CreatePanelImage(parent, name, new Color(0f, 0f, 0f, 0.72f));
            Transform p = panel.transform;

            UiSetup.CreateText(p, "Label", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 100f), new Vector2(900f, 200f),
                80, TextAnchor.MiddleCenter, labelColor, label);

            int slot = 0;
            Button restart = null, next = null, menu = null;
            if (showNext)
                next = UiSetup.CreateButton(p, "NextButton", font, "Weiter",
                    new Vector2(0f, -20f - 80f * slot++), new Vector2(340f, 64f));
            if (showRestart)
                restart = UiSetup.CreateButton(p, "RestartButton", font, "Neuer Versuch",
                    new Vector2(0f, -20f - 80f * slot++), new Vector2(340f, 64f));
            if (showMenu)
                menu = UiSetup.CreateButton(p, "MenuButton", font, "Hauptmenü",
                    new Vector2(0f, -20f - 80f * slot++), new Vector2(340f, 64f));

            var buttons = panel.gameObject.AddComponent<MenuButtons>();
            var so = new SerializedObject(buttons);
            if (restart != null) so.FindProperty("restartButton").objectReferenceValue = restart;
            if (next != null) so.FindProperty("nextButton").objectReferenceValue = next;
            if (menu != null) so.FindProperty("menuButton").objectReferenceValue = menu;
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.gameObject.SetActive(false); // HudController blendet bei Bedarf ein
            return panel.gameObject;
        }
    }
}
