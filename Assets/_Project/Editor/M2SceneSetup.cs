using System.IO;
using Pitfall.Core;
using Pitfall.Hazards;
using Pitfall.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Baut die M2-Test-Szene: wie M1, aber mit einer Lücke im Boden (Loch),
    /// einer DeathZone darunter, einem rollenden Baumstamm, einem Spawn-Point
    /// und einem GameManager (3 Leben, Tod → Respawn).
    ///
    /// Menü "Tools/Pitfall/Setup M2 Scene" oder headless via
    /// -executeMethod Pitfall.EditorTools.M2SceneSetup.Build
    /// </summary>
    public static class M2SceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/M2_Playground.unity";
        private const string GroundLayerName = "Ground";

        [MenuItem("Tools/Pitfall/Setup M2 Scene")]
        public static void Build()
        {
            int groundLayer = M1SceneSetup.EnsureLayer(GroundLayerName);
            Sprite square = M1SceneSetup.GetOrCreateSquareSprite();
            PlayerMovementConfig config = M1SceneSetup.GetOrCreateConfig();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            M1SceneSetup.CreateCameraRig(out CinemachineCamera vcam);
            CreateGroundWithGap(square, groundLayer);
            CreateDeathZone(square);
            CreateRollingLog(square);

            GameObject player = M1SceneSetup.CreatePlayer(square, config, groundLayer);
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(-12f, 1.5f, 0f);
            player.transform.position = spawn.transform.position;

            vcam.Follow = player.transform;

            CreateGameManager(player, spawn.transform);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            M1SceneSetup.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[M2SceneSetup] Szene erstellt: {ScenePath}");
        }

        private static void CreateGroundWithGap(Sprite square, int groundLayer)
        {
            var root = new GameObject("Ground");

            // Zwei Bodensegmente mit einer ~3 Einheiten breiten Lücke bei x = -1..2.
            M1SceneSetup.CreatePlatform(root.transform, square, groundLayer, "Floor_Left",
                center: new Vector2(-15f, -1f), size: new Vector2(28f, 2f));
            M1SceneSetup.CreatePlatform(root.transform, square, groundLayer, "Floor_Right",
                center: new Vector2(16f, -1f), size: new Vector2(28f, 2f));

            // Eine erhöhte Plattform zum Springen.
            M1SceneSetup.CreatePlatform(root.transform, square, groundLayer, "Platform_A",
                center: new Vector2(6f, 2.5f), size: new Vector2(4f, 0.5f));
        }

        internal static void CreateDeathZone(Sprite square)
        {
            var go = new GameObject("DeathZone");
            go.transform.position = new Vector3(0f, -8f, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(120f, 4f);

            go.AddComponent<DeathZone>();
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

            var log = go.AddComponent<RollingLog>();
            var so = new SerializedObject(log);
            so.FindProperty("speed").floatValue = 4f;
            so.FindProperty("minX").floatValue = 3f;
            so.FindProperty("maxX").floatValue = 28f;
            so.FindProperty("spinDegreesPerSecond").floatValue = 360f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CreateGameManager(GameObject player, Transform spawnPoint)
        {
            var go = new GameObject("GameManager");
            var gm = go.AddComponent<GameManager>();

            var so = new SerializedObject(gm);
            so.FindProperty("player").objectReferenceValue = player.GetComponent<PlayerController>();
            so.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<PlayerHealth>();
            so.FindProperty("spawnPoint").objectReferenceValue = spawnPoint;
            so.FindProperty("startingLives").intValue = 3;
            so.FindProperty("respawnDelay").floatValue = 1f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
