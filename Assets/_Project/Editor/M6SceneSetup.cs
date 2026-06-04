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
    /// Baut die M6-Test-Szene (Content): eine Strecke mit den neuen Hazards –
    /// Schlange (ortsfest), Feuer (lodert im Takt), Teergrube (pulsierende Breite)
    /// und Krokodil (Maul öffnet im Takt) – plus 4 Schätze und HUD. Alle Schätze
    /// einsammeln und die Gefahren passieren = Win.
    ///
    /// Menü "Tools/Pitfall/Setup M6 Scene" oder headless via
    /// -executeMethod Pitfall.EditorTools.M6SceneSetup.Build
    /// </summary>
    public static class M6SceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/M6_Playground.unity";
        private const string GroundLayerName = "Ground";

        [MenuItem("Tools/Pitfall/Setup M6 Scene")]
        public static void Build()
        {
            int groundLayer = M1SceneSetup.EnsureLayer(GroundLayerName);
            Sprite square = M1SceneSetup.GetOrCreateSquareSprite();
            PlayerMovementConfig config = M1SceneSetup.GetOrCreateConfig();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            M1SceneSetup.CreateCameraRig(out CinemachineCamera vcam);

            var level = new GameObject("Level");
            M1SceneSetup.CreatePlatform(level.transform, square, groundLayer, "Floor",
                center: new Vector2(3f, -1f), size: new Vector2(74f, 2f));

            CreateSnake(square, new Vector2(-16f, 0.6f));
            CreateFire(square, new Vector2(-8f, 1f));
            CreateTarPit(square, new Vector2(2f, 0.3f));
            CreateCrocodile(square, new Vector2(14f, 0.6f));

            var treasures = new GameObject("Treasures").transform;
            M5SceneSetup.CreateTreasure(treasures, square, "Treasure_1", new Vector2(-16f, 2.4f), 1000);
            M5SceneSetup.CreateTreasure(treasures, square, "Treasure_2", new Vector2(-2f, 1.0f), 1000);
            M5SceneSetup.CreateTreasure(treasures, square, "Treasure_3", new Vector2(8f, 1.0f), 1000);
            M5SceneSetup.CreateTreasure(treasures, square, "Treasure_4", new Vector2(22f, 1.0f), 1000);

            M2SceneSetup.CreateDeathZone(square);

            GameObject player = M1SceneSetup.CreatePlayer(square, config, groundLayer);
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(-28f, 1.5f, 0f);
            player.transform.position = spawn.transform.position;

            vcam.Follow = player.transform;

            GameManager gm = M5SceneSetup.CreateGameManager(player, spawn.transform,
                startingTime: 0f, haltOnEnd: true); // kein Countdown – Fokus Hazards
            M5SceneSetup.CreateHud(gm);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            M1SceneSetup.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[M6SceneSetup] Szene erstellt: {ScenePath}");
        }

        internal static void CreateSnake(Sprite square, Vector2 pos)
        {
            var go = new GameObject("Snake");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.2f, 0.5f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.3f, 0.6f, 0.25f);
            sr.sortingOrder = 5;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic; // rotiert -> Collider sauber getrackt

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            var snake = go.AddComponent<Snake>();
            var so = new SerializedObject(snake);
            so.FindProperty("swayDegrees").floatValue = 10f;
            so.FindProperty("swaySpeed").floatValue = 3f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CreateFire(Sprite square, Vector2 pos)
        {
            var go = new GameObject("Fire");
            go.transform.position = pos;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 2f); // Flammenraum y = 0..2 (Wurzel bei y=1)

            var flameGo = new GameObject("Flame");
            flameGo.transform.SetParent(go.transform, false);
            flameGo.transform.localScale = new Vector3(0.8f, 2f, 1f);
            var sr = flameGo.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(1f, 0.55f, 0.12f);
            sr.sortingOrder = 5;

            var fire = go.AddComponent<Fire>();
            var so = new SerializedObject(fire);
            so.FindProperty("activeDuration").floatValue = 1.0f;
            so.FindProperty("inactiveDuration").floatValue = 1.4f;
            so.FindProperty("startActive").boolValue = false;
            so.FindProperty("flame").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CreateTarPit(Sprite square, Vector2 pos)
        {
            var go = new GameObject("TarPit");
            go.transform.position = pos;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic; // Collider-Größe ändert sich -> getrackt

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(4f, 0.8f);

            var surfGo = new GameObject("Surface");
            surfGo.transform.SetParent(go.transform, false);
            surfGo.transform.localScale = new Vector3(4f, 0.8f, 1f);
            var sr = surfGo.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(0.1f, 0.08f, 0.05f);
            sr.sortingOrder = 4;

            var tar = go.AddComponent<TarPit>();
            var so = new SerializedObject(tar);
            so.FindProperty("minWidth").floatValue = 2f;
            so.FindProperty("maxWidth").floatValue = 6f;
            so.FindProperty("cycleSpeed").floatValue = 1.2f;
            so.FindProperty("surface").objectReferenceValue = sr;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void CreateCrocodile(Sprite square, Vector2 pos)
        {
            var go = new GameObject("Crocodile");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(1.6f, 0.7f, 1f); // breit, flach

            var body = go.AddComponent<SpriteRenderer>();
            body.sprite = square;
            body.color = new Color(0.2f, 0.45f, 0.2f);
            body.sortingOrder = 5;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            var mouthGo = new GameObject("Mouth");
            mouthGo.transform.SetParent(go.transform, false);
            mouthGo.transform.localPosition = new Vector3(0.32f, 0.1f, 0f);
            mouthGo.transform.localScale = new Vector3(0.4f, 0.5f, 1f);
            var mouth = mouthGo.AddComponent<SpriteRenderer>();
            mouth.sprite = square;
            mouth.color = new Color(0.85f, 0.15f, 0.15f);
            mouth.sortingOrder = 6;

            var croc = go.AddComponent<Crocodile>();
            var so = new SerializedObject(croc);
            so.FindProperty("activeDuration").floatValue = 1.0f;
            so.FindProperty("inactiveDuration").floatValue = 1.5f;
            so.FindProperty("startActive").boolValue = false;
            so.FindProperty("mouth").objectReferenceValue = mouth;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
