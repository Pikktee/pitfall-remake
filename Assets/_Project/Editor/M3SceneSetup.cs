using System.IO;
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
    /// Baut die M3-Test-Szene: zwei Plattformen mit breiter Lücke, über der zwei
    /// Lianen hängen. Der Spieler springt von links, greift eine Liane, schwingt
    /// und lässt mit Schwung wieder los, um die rechte Seite zu erreichen.
    /// DeathZone + GameManager (Tod → Respawn) wie in M2.
    ///
    /// Menü "Tools/Pitfall/Setup M3 Scene" oder headless via
    /// -executeMethod Pitfall.EditorTools.M3SceneSetup.Build
    /// </summary>
    public static class M3SceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/M3_Playground.unity";
        private const string GroundLayerName = "Ground";

        [MenuItem("Tools/Pitfall/Setup M3 Scene")]
        public static void Build()
        {
            int groundLayer = M1SceneSetup.EnsureLayer(GroundLayerName);
            Sprite square = M1SceneSetup.GetOrCreateSquareSprite();
            PlayerMovementConfig config = M1SceneSetup.GetOrCreateConfig();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            M1SceneSetup.CreateCameraRig(out CinemachineCamera vcam);

            var ground = new GameObject("Ground");
            // Lücke zwischen x = 0 und x = 10.
            M1SceneSetup.CreatePlatform(ground.transform, square, groundLayer, "Floor_Left",
                center: new Vector2(-8f, -1f), size: new Vector2(16f, 2f));
            M1SceneSetup.CreatePlatform(ground.transform, square, groundLayer, "Floor_Right",
                center: new Vector2(18f, -1f), size: new Vector2(16f, 2f));

            M2SceneSetup.CreateDeathZone(square);

            CreateVine("Vine_A", x: 3f, pivotY: 6.5f, length: 5.5f, grabWidth: 3f);
            CreateVine("Vine_B", x: 7f, pivotY: 6.5f, length: 5.5f, grabWidth: 3f);

            GameObject player = M1SceneSetup.CreatePlayer(square, config, groundLayer);
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(-12f, 1.5f, 0f);
            player.transform.position = spawn.transform.position;

            vcam.Follow = player.transform;

            M2SceneSetup.CreateGameManager(player, spawn.transform);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            M1SceneSetup.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[M3SceneSetup] Szene erstellt: {ScenePath}");
        }

        internal static void CreateVine(string name, float x, float pivotY,
            float length, float grabWidth)
        {
            var go = new GameObject(name);
            go.transform.position = new Vector3(x, pivotY, 0f);

            // Greifzone als Trigger entlang des Seils.
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(grabWidth, length);
            col.offset = new Vector2(0f, -length * 0.5f);

            // Das sichtbare (gebogene) Seil rendert die Vine selbst über einen LineRenderer.
            go.AddComponent<LineRenderer>();

            var vine = go.AddComponent<Vine>();
            var so = new SerializedObject(vine);
            so.FindProperty("length").floatValue = length;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
