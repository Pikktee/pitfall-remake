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

            // Halbtransparente Kopfleiste, in die sich die HUD-Werte integrieren.
            CreateHudBar(c);

            Color cream = new Color(1f, 0.97f, 0.88f);
            Color gold = new Color(1f, 0.86f, 0.35f);
            Text lives = HudText(c, "LivesText", font, new Vector2(0f, 1f), new Vector2(28f, -16f),
                new Vector2(420f, 46f), 34, TextAnchor.UpperLeft, cream, "Leben: 3");
            Text score = HudText(c, "ScoreText", font, new Vector2(0f, 1f), new Vector2(28f, -56f),
                new Vector2(420f, 46f), 34, TextAnchor.UpperLeft, gold, "Score: 0");
            Text level = HudText(c, "LevelText", font, new Vector2(0.5f, 1f), new Vector2(0f, -16f),
                new Vector2(520f, 46f), 36, TextAnchor.UpperCenter, cream, "Level 1/10");
            Text treasures = HudText(c, "TreasuresText", font, new Vector2(1f, 1f), new Vector2(-28f, -56f),
                new Vector2(420f, 46f), 34, TextAnchor.UpperRight, gold, "Schätze: 0/0");
            Text time = HudText(c, "TimeText", font, new Vector2(1f, 1f), new Vector2(-28f, -16f),
                new Vector2(420f, 46f), 34, TextAnchor.UpperRight, cream, "Zeit: 1:30");

            GameObject gameOverPanel = CreateEndPanel(c, "GameOverPanel", font,
                "GAME OVER", new Color(1f, 0.45f, 0.45f),
                showRestart: true, showNext: false, showMenu: true,
                subtitle: "Schade – versuch es noch einmal!", showScore: false, scoreText: out _);

            // Letztes Level (kein Weiter/Neuversuch) -> festlicher Abschluss-Screen.
            bool isFinal = !winShowNext && !winShowRestart;
            Color winColor = isFinal ? new Color(1f, 0.84f, 0.32f) : new Color(0.55f, 1f, 0.65f);
            string winSub = isFinal
                ? "Glückwunsch! Du hast alle " + SceneNavigator.LevelCount + " Level gemeistert!"
                : "Stark gemacht – weiter geht's!";
            GameObject winPanel = CreateEndPanel(c, "WinPanel", font,
                winLabel, winColor,
                showRestart: winShowRestart, showNext: winShowNext, showMenu: true,
                subtitle: winSub, showScore: true, scoreText: out Text winScore);

            var hud = canvas.gameObject.AddComponent<HudController>();
            var so = new SerializedObject(hud);
            so.FindProperty("gameManager").objectReferenceValue = gm;
            so.FindProperty("livesText").objectReferenceValue = lives;
            so.FindProperty("scoreText").objectReferenceValue = score;
            so.FindProperty("timeText").objectReferenceValue = time;
            so.FindProperty("treasuresText").objectReferenceValue = treasures;
            so.FindProperty("levelText").objectReferenceValue = level;
            so.FindProperty("winScoreText").objectReferenceValue = winScore;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            so.FindProperty("winPanel").objectReferenceValue = winPanel;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>HUD-Text mit dunkler Outline (auf hellem wie dunklem Hintergrund lesbar).</summary>
        private static Text HudText(Transform parent, string name, Font font, Vector2 anchor,
            Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color, string initial)
        {
            Text t = UiSetup.CreateText(parent, name, font, anchor, pos, size, fontSize, align, color, initial);
            t.fontStyle = FontStyle.Bold;
            var o = t.gameObject.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(2f, -2f);
            return t;
        }

        /// <summary>Halbtransparente Kopfleiste hinter den HUD-Werten.</summary>
        private static void CreateHudBar(Transform parent)
        {
            var go = new GameObject("HudBar");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -118f);
            rt.offsetMax = new Vector2(0f, 0f);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.05f, 0.06f, 0.09f, 0.42f);
            img.raycastTarget = false;
        }

        /// <summary>
        /// End-Screen-Panel (Game-Over/Win) mit Titel + den gewählten Buttons
        /// (Neuversuch / Weiter / Hauptmenü), vertikal gestapelt.
        /// </summary>
        private static GameObject CreateEndPanel(Transform parent, string name, Font font,
            string label, Color labelColor, bool showRestart, bool showNext, bool showMenu,
            string subtitle, bool showScore, out Text scoreText)
        {
            Image panel = UiSetup.CreatePanelImage(parent, name, new Color(0f, 0f, 0f, 0.74f));
            Transform p = panel.transform;

            Text title = UiSetup.CreateText(p, "Label", font,
                new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1100f, 200f),
                86, TextAnchor.MiddleCenter, labelColor, label);
            title.fontStyle = FontStyle.Bold;
            var tOutline = title.gameObject.AddComponent<UnityEngine.UI.Outline>();
            tOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            tOutline.effectDistance = new Vector2(3f, -3f);

            if (!string.IsNullOrEmpty(subtitle))
            {
                Text sub = UiSetup.CreateText(p, "Subtitle", font,
                    new Vector2(0.5f, 0.5f), new Vector2(0f, 118f), new Vector2(1300f, 70f),
                    38, TextAnchor.MiddleCenter, new Color(0.96f, 0.94f, 0.86f), subtitle);
                var sOutline = sub.gameObject.AddComponent<UnityEngine.UI.Outline>();
                sOutline.effectColor = new Color(0f, 0f, 0f, 0.8f);
                sOutline.effectDistance = new Vector2(2f, -2f);
            }

            scoreText = null;
            if (showScore)
            {
                scoreText = UiSetup.CreateText(p, "WinScoreText", font,
                    new Vector2(0.5f, 0.5f), new Vector2(0f, 56f), new Vector2(1300f, 60f),
                    40, TextAnchor.MiddleCenter, new Color(1f, 0.86f, 0.4f), "Punkte: 0");
                var scOutline = scoreText.gameObject.AddComponent<UnityEngine.UI.Outline>();
                scOutline.effectColor = new Color(0f, 0f, 0f, 0.85f);
                scOutline.effectDistance = new Vector2(2f, -2f);
            }

            int slot = 0;
            Button restart = null, next = null, menu = null;
            if (showNext)
                next = UiSetup.CreateButton(p, "NextButton", font, "Weiter",
                    new Vector2(0f, -40f - 84f * slot++), new Vector2(360f, 70f));
            if (showRestart)
                restart = UiSetup.CreateButton(p, "RestartButton", font, "Neuer Versuch",
                    new Vector2(0f, -40f - 84f * slot++), new Vector2(360f, 70f));
            if (showMenu)
                menu = UiSetup.CreateButton(p, "MenuButton", font, "Hauptmenü",
                    new Vector2(0f, -40f - 84f * slot++), new Vector2(360f, 70f));

            var buttons = panel.gameObject.AddComponent<MenuButtons>();
            var so = new SerializedObject(buttons);
            if (restart != null) so.FindProperty("restartButton").objectReferenceValue = restart;
            if (next != null) so.FindProperty("nextButton").objectReferenceValue = next;
            if (menu != null) so.FindProperty("menuButton").objectReferenceValue = menu;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Tastatur-/Gamepad-Fokus beim Einblenden auf den ersten Button setzen.
            Button first = next != null ? next : (restart != null ? restart : menu);
            if (first != null)
            {
                var focus = panel.gameObject.AddComponent<Pitfall.UI.MenuFocus>();
                focus.EditorSetTarget(first.gameObject);
            }

            panel.gameObject.SetActive(false); // HudController blendet bei Bedarf ein
            return panel.gameObject;
        }
    }
}
