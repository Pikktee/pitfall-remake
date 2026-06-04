using System.IO;
using Pitfall.Hazards;
using Pitfall.Player;
using Pitfall.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Baut die M4-Test-Szene: zwei Ebenen. Oben die Oberfläche mit einem Loch,
    /// darunter eine Untergrund-Kammer (Boden + Seitenwände). Eine Leiter im
    /// Schacht verbindet beide Ebenen; unten patrouilliert ein Skorpion. Wer durch
    /// das Loch läuft, fällt in den Untergrund; mit "runter" greift man die Leiter
    /// und klettert kontrolliert. DeathZone + GameManager (Tod → Respawn) wie M2.
    ///
    /// Menü "Tools/Pitfall/Setup M4 Scene" oder headless via
    /// -executeMethod Pitfall.EditorTools.M4SceneSetup.Build
    /// </summary>
    public static class M4SceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/M4_Playground.unity";
        private const string GroundLayerName = "Ground";

        // Geometrie: Oberfläche-Oberkante y = 0 (Spieler-Ruhehöhe 0.5),
        // Untergrund-Boden-Oberkante y = -9 (Spieler-Ruhehöhe -8.5).
        private const float SurfaceTop = 0f;
        private const float UndergroundTop = -9f;
        private const float LadderX = 0f;
        private const float LadderTopY = 0.5f;
        private const float LadderBottomY = -8.5f;

        [MenuItem("Tools/Pitfall/Setup M4 Scene")]
        public static void Build()
        {
            int groundLayer = M1SceneSetup.EnsureLayer(GroundLayerName);
            Sprite square = M1SceneSetup.GetOrCreateSquareSprite();
            PlayerMovementConfig config = M1SceneSetup.GetOrCreateConfig();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            M1SceneSetup.CreateCameraRig(out CinemachineCamera vcam);
            CreateLevel(square, groundLayer);
            CreateLadder(square, LadderX, LadderTopY, LadderBottomY);
            CreateScorpion(square, new Vector2(6f, LadderBottomY), minX: -18f, maxX: 18f);
            CreateDeathZone();

            GameObject player = M1SceneSetup.CreatePlayer(square, config, groundLayer);
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(-16f, 1.5f, 0f);
            player.transform.position = spawn.transform.position;

            vcam.Follow = player.transform;

            M2SceneSetup.CreateGameManager(player, spawn.transform);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            M1SceneSetup.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[M4SceneSetup] Szene erstellt: {ScenePath}");
        }

        private static void CreateLevel(Sprite square, int groundLayer)
        {
            var root = new GameObject("Level");
            Transform t = root.transform;

            // Oberfläche mit Loch bei x = -1..1 (Leiterschacht).
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Surface_Left",
                center: new Vector2(-11f, SurfaceTop - 1f), size: new Vector2(20f, 2f));
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Surface_Right",
                center: new Vector2(11f, SurfaceTop - 1f), size: new Vector2(20f, 2f));

            // Eine erhöhte Plattform rechts zum Springen.
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Platform_A",
                center: new Vector2(8f, 2.5f), size: new Vector2(4f, 0.5f));

            // Untergrund-Boden (durchgehend) + Seitenwände der Kammer.
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Underground_Floor",
                center: new Vector2(0f, UndergroundTop - 1f), size: new Vector2(44f, 2f));
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Wall_Left",
                center: new Vector2(-21f, -5f), size: new Vector2(2f, 8f));
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Wall_Right",
                center: new Vector2(21f, -5f), size: new Vector2(2f, 8f));
        }

        internal static void CreateLadder(Sprite square, float ladderX, float topY, float bottomY)
        {
            float shaftHeight = topY - bottomY;
            float midY = (topY + bottomY) * 0.5f;

            var go = new GameObject("Ladder");
            go.transform.position = new Vector3(ladderX, midY, 0f);

            // Greifzone als Trigger entlang des Schachts. Etwas breiter als das
            // Loch (±1), damit man die Leiter noch vom festen Bodenrand greifen
            // kann (bewusstes Hinabklettern), statt erst beim Hineinfallen.
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.6f, shaftHeight);

            var ladder = go.AddComponent<Ladder>();
            var so = new SerializedObject(ladder);
            so.FindProperty("topY").floatValue = topY;
            so.FindProperty("bottomY").floatValue = bottomY;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Optik: zwei Holme + Sprossen (Platzhalter aus dem Square-Sprite).
            var railColor = new Color(0.55f, 0.38f, 0.2f);
            CreateBar(go.transform, square, "Rail_L", new Vector2(-0.4f, 0f), new Vector2(0.12f, shaftHeight), railColor);
            CreateBar(go.transform, square, "Rail_R", new Vector2(0.4f, 0f), new Vector2(0.12f, shaftHeight), railColor);
            int rungs = Mathf.RoundToInt(shaftHeight);
            for (int i = 0; i < rungs; i++)
            {
                float localY = -shaftHeight * 0.5f + 0.5f + i;
                CreateBar(go.transform, square, $"Rung_{i}", new Vector2(0f, localY), new Vector2(0.9f, 0.12f), railColor);
            }
        }

        private static void CreateBar(Transform parent, Sprite square, string name,
            Vector2 localPos, Vector2 size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.localPosition = localPos;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = 0; // hinter dem Spieler (sortingOrder 10)
        }

        internal static void CreateDeathZone()
        {
            // Tief unter dem Untergrund-Boden (-9), damit man dort NICHT stirbt;
            // fängt nur echtes Ins-Bodenlose-Fallen ab.
            var go = new GameObject("DeathZone");
            go.transform.position = new Vector3(0f, -20f, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(120f, 4f);

            go.AddComponent<DeathZone>();
        }

        internal static void CreateScorpion(Sprite square, Vector2 pos, float minX, float maxX)
        {
            var go = new GameObject("Scorpion");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1f, 0.6f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.15f, 0.12f, 0.12f);
            sr.sortingOrder = 6;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            var scorpion = go.AddComponent<Scorpion>();
            var so = new SerializedObject(scorpion);
            so.FindProperty("speed").floatValue = 2.5f;
            so.FindProperty("minX").floatValue = minX;
            so.FindProperty("maxX").floatValue = maxX;
            so.FindProperty("startDirection").intValue = -1;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
