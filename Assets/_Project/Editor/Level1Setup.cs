using System.IO;
using Pitfall.Core;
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
    /// Baut "Level1" – das erste echte Level (kein isolierter Playground): eine
    /// zusammenhängende Strecke, die alle Mechaniken kombiniert –
    /// Laufen/Springen, Schlange &amp; Feuer, ein Lianen-Pit, eine Teergrube, ein
    /// Untergrund-Abschnitt (Leiter + Skorpion + Bonus-Schatz), ein Krokodil und
    /// ein Levelziel (<see cref="LevelExit"/>) am Ende. 4 Schätze als Bonus-Score,
    /// 120-Sekunden-Timer, HUD. Ziel erreichen = Win.
    ///
    /// Menü "Tools/Pitfall/Setup Level1" oder headless via
    /// -executeMethod Pitfall.EditorTools.Level1Setup.Build
    /// </summary>
    public static class Level1Setup
    {
        private const string ScenePath = "Assets/_Project/Scenes/Level1.unity";
        private const string GroundLayerName = "Ground";

        [MenuItem("Tools/Pitfall/Setup Level1")]
        public static void Build()
        {
            int groundLayer = M1SceneSetup.EnsureLayer(GroundLayerName);
            Sprite square = M1SceneSetup.GetOrCreateSquareSprite();
            PlayerMovementConfig config = M1SceneSetup.GetOrCreateConfig();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            M1SceneSetup.CreateCameraRig(out CinemachineCamera vcam);

            BuildTerrain(square, groundLayer);

            // Abschnitt 1: Schlange überspringen (+ Schatz darüber), Feuer abpassen.
            M6SceneSetup.CreateSnake(square, new Vector2(-24f, 0.6f));
            M6SceneSetup.CreateFire(square, new Vector2(-16f, 1f));

            // Abschnitt 2: Lianen-Pit (zwei Lianen, bewährte M3-Konfiguration).
            M3SceneSetup.CreateVine("Vine_A", x: -9f, pivotY: 6.5f, length: 5.5f, grabWidth: 3f);
            M3SceneSetup.CreateVine("Vine_B", x: -5f, pivotY: 6.5f, length: 5.5f, grabWidth: 3f);

            // Abschnitt 3: Teergrube auf Floor_B.
            M6SceneSetup.CreateTarPit(square, new Vector2(6f, 0.3f));

            // Abschnitt 4: Untergrund (Leiter + Skorpion + Bonus-Schatz).
            M4SceneSetup.CreateLadder(square, ladderX: 16f, topY: 0.5f, bottomY: -8.5f);
            M4SceneSetup.CreateScorpion(square, new Vector2(20f, -8.5f), minX: 7f, maxX: 25f);

            // Abschnitt 5: Krokodil, dann das Levelziel.
            M6SceneSetup.CreateCrocodile(square, new Vector2(24f, 0.6f));
            CreateLevelExit(square, new Vector2(34f, 1f));

            CreateTreasures(square);
            M4SceneSetup.CreateDeathZone();

            GameObject player = M1SceneSetup.CreatePlayer(square, config, groundLayer);
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(-30f, 1.5f, 0f);
            player.transform.position = spawn.transform.position;

            vcam.Follow = player.transform;

            GameManager gm = M5SceneSetup.CreateGameManager(player, spawn.transform,
                startingTime: 120f, haltOnEnd: true);
            M5SceneSetup.CreateHud(gm);

            // Visuelles Polish: 2D-Beleuchtung (lit-Material auf alle Welt-Sprites
            // + Global-Light + Akzentlichter) und danach der Parallax-Hintergrund
            // (bleibt unbeleuchtet/hell, weil nach ApplyLighting erzeugt).
            VisualSetup.ApplyLighting(globalIntensity: 0.9f,
                ("FireGlow", new Vector2(-16f, 1.2f), new Color(1f, 0.6f, 0.2f), 1.4f, 6f),
                ("ExitGlow", new Vector2(34f, 2f), new Color(1f, 0.9f, 0.4f), 1.2f, 5f),
                ("UndergroundFill", new Vector2(16f, -6f), new Color(0.6f, 0.7f, 1f), 0.9f, 8f));
            VisualSetup.CreateParallaxBackground(square);

            // Audio: Level-Musik (Loop) + SFX, gekoppelt an State-Machine/GameSession.
            AudioSetup.CreateAudioManager(player, gm);

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            M1SceneSetup.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Level1Setup] Szene erstellt: {ScenePath}");
        }

        private static void BuildTerrain(Sprite square, int groundLayer)
        {
            var root = new GameObject("Level");
            Transform t = root.transform;

            // Oberfläche in drei Segmenten: Lücke (-12..-2) für die Lianen,
            // Schacht (14..18) für die Leiter in den Untergrund.
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Floor_A",
                center: new Vector2(-22f, -1f), size: new Vector2(20f, 2f)); // -32..-12
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Floor_B",
                center: new Vector2(6f, -1f), size: new Vector2(16f, 2f));   // -2..14
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Floor_C",
                center: new Vector2(27f, -1f), size: new Vector2(18f, 2f));  // 18..36

            // Untergrund-Kammer (Boden + Seitenwände), Oberkante y = -9.
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Underground_Floor",
                center: new Vector2(16f, -10f), size: new Vector2(24f, 2f)); // 4..28
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Wall_Left",
                center: new Vector2(5f, -5f), size: new Vector2(2f, 8f));
            M1SceneSetup.CreatePlatform(t, square, groundLayer, "Wall_Right",
                center: new Vector2(27f, -5f), size: new Vector2(2f, 8f));
        }

        private static void CreateTreasures(Sprite square)
        {
            var t = new GameObject("Treasures").transform;
            M5SceneSetup.CreateTreasure(t, square, "Treasure_1", new Vector2(-24f, 2.4f), 1000); // über der Schlange
            M5SceneSetup.CreateTreasure(t, square, "Treasure_2", new Vector2(-1f, 1.0f), 1000);  // Lianen-Landung
            M5SceneSetup.CreateTreasure(t, square, "Treasure_3", new Vector2(11f, 1.0f), 1000);  // nach der Teergrube
            M5SceneSetup.CreateTreasure(t, square, "Treasure_4", new Vector2(16f, -8.0f), 2000); // Untergrund-Bonus
        }

        private static void CreateLevelExit(Sprite square, Vector2 pos)
        {
            var go = new GameObject("LevelExit");
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = new Color(1f, 0.9f, 0.2f); // goldene Zielsäule
            sr.sortingOrder = 7;
            go.transform.localScale = new Vector3(0.6f, 4f, 1f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            go.AddComponent<LevelExit>();
        }
    }
}
