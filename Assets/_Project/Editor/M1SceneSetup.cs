using System.IO;
using Pitfall.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Baut die spielbare M1-Test-Szene programmatisch auf: Spieler mit
    /// Rigidbody2D/Collider/PlayerController, ein paar Boden-Plattformen zum
    /// Laufen/Springen und eine Cinemachine-Follow-Kamera.
    ///
    /// Aufruf über das Menü "Tools/Pitfall/Setup M1 Scene" oder headless via
    /// -executeMethod Pitfall.EditorTools.M1SceneSetup.Build
    /// </summary>
    public static class M1SceneSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/M1_Playground.unity";
        private const string SpritePath = "Assets/_Project/Art/Square.png";
        private const string ConfigPath = "Assets/_Project/ScriptableObjects/PlayerMovementConfig.asset";
        private const string FrictionlessPath = "Assets/_Project/Physics/Frictionless.physicsMaterial2D";
        private const string GroundLayerName = "Ground";

        [MenuItem("Tools/Pitfall/Setup M1 Scene")]
        public static void Build()
        {
            int groundLayer = EnsureLayer(GroundLayerName);
            Sprite square = GetOrCreateSquareSprite();
            PlayerMovementConfig config = GetOrCreateConfig();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateCameraRig(out CinemachineCamera vcam);
            CreateGround(square, groundLayer);
            GameObject player = CreatePlayer(square, config, groundLayer);

            vcam.Follow = player.transform;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[M1SceneSetup] Szene erstellt: {ScenePath}");
        }

        internal static void CreateCameraRig(out CinemachineCamera vcam)
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            cam.backgroundColor = new Color(0.16f, 0.18f, 0.25f);
            cam.transform.position = new Vector3(0f, 2f, -10f);
            // Post-Processing aktivieren -> das globale URP-Default-Volume-Profil greift
            // (Bloom/ColorAdjustments/Vignette, konfiguriert in PostFxSetup).
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cameraGo.AddComponent<CinemachineBrain>();
            // Ohne AudioListener gibt es keine Audioausgabe; AddComponent<Camera>()
            // legt ihn (anders als das GameObject-Menü) NICHT automatisch an.
            cameraGo.AddComponent<AudioListener>();

            var vcamGo = new GameObject("CM Follow Camera");
            vcam = vcamGo.AddComponent<CinemachineCamera>();
            vcam.Lens.OrthographicSize = 6f;
            // Sanftes 2D-Folgen mit Totzone.
            var composer = vcamGo.AddComponent<CinemachinePositionComposer>();
            composer.Damping = new Vector3(0.4f, 0.4f, 0f);
            composer.Composition.DeadZone.Enabled = true;
            vcam.transform.position = new Vector3(0f, 2f, -10f);
        }

        private static void CreateGround(Sprite square, int groundLayer)
        {
            var root = new GameObject("Ground");

            // Boden: breit, Oberkante bei y = 0.
            CreatePlatform(root.transform, square, groundLayer, "Floor",
                center: new Vector2(0f, -1f), size: new Vector2(60f, 2f));

            // Ein paar Stufen/Plattformen zum Springen.
            CreatePlatform(root.transform, square, groundLayer, "Platform_A",
                center: new Vector2(-6f, 1.5f), size: new Vector2(4f, 0.5f));
            CreatePlatform(root.transform, square, groundLayer, "Platform_B",
                center: new Vector2(2f, 3f), size: new Vector2(4f, 0.5f));
            CreatePlatform(root.transform, square, groundLayer, "Platform_C",
                center: new Vector2(9f, 4.5f), size: new Vector2(4f, 0.5f));
        }

        internal static void CreatePlatform(Transform parent, Sprite square, int groundLayer,
            string name, Vector2 center, Vector2 size, Sprite sprite = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.layer = groundLayer;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite != null ? sprite : PlaceholderArt.GroundTile(); // Default: Gras-Oberkante + Erde
            sr.color = Color.white;

            go.AddComponent<BoxCollider2D>();
        }

        internal static GameObject CreatePlayer(Sprite square, PlayerMovementConfig config, int groundLayer)
        {
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1f, 0f);

            // Sprite auf einem KIND-Objekt: die Wurzel spiegelt die Blickrichtung
            // (localScale.x), das Kind macht die Squash/Stretch-Animation -> kein Konflikt.
            var spriteGo = new GameObject("Sprite");
            spriteGo.transform.SetParent(player.transform);
            spriteGo.transform.localPosition = Vector3.zero;
            var sr = spriteGo.AddComponent<SpriteRenderer>();
            sr.sprite = PlaceholderArt.Player();
            sr.color = Color.white;
            sr.sortingOrder = 10;
            spriteGo.AddComponent<Pitfall.Player.PlayerAnimator>();

            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = config.baseGravityScale;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Kapsel (gerundet) + reibungsfreies Material -> kein "stick-slip"-Zittern.
            var capsule = player.AddComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.8f, 1f);
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.sharedMaterial = GetOrCreateFrictionlessMaterial();

            var groundCheck = new GameObject("GroundCheck");
            groundCheck.transform.SetParent(player.transform);
            groundCheck.transform.localPosition = new Vector3(0f, -0.55f, 0f);

            player.AddComponent<PlayerHealth>();
            var pc = player.AddComponent<PlayerController>();

            // Asset-Referenz direkt setzen (über SerializedObject ginge sie beim
            // SaveScene im Batch-Modus verloren). Szenen-Refs/Werte über SerializedObject.
            pc.EditorSetConfig(config);
            var so = new SerializedObject(pc);
            so.FindProperty("groundCheck").objectReferenceValue = groundCheck.transform;
            so.FindProperty("groundCheckRadius").floatValue = 0.15f;
            so.FindProperty("groundLayer").intValue = 1 << groundLayer;
            so.ApplyModifiedPropertiesWithoutUndo();
            UnityEditor.EditorUtility.SetDirty(pc);

            return player;
        }

        internal static Sprite GetOrCreateSquareSprite()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
            if (existing != null)
                return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));
            var tex = new Texture2D(4, 4);
            var pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(SpritePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 4f; // 4px / 4 PPU = 1x1 Welteinheit
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        internal static PlayerMovementConfig GetOrCreateConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(ConfigPath);
            if (existing != null)
                return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            var config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            // GUID flushen und kanonische Referenz laden, sonst serialisiert die
            // Szenen-Referenz auf das frische Asset als fileID 0 (null).
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<PlayerMovementConfig>(ConfigPath);
        }

        internal static PhysicsMaterial2D GetOrCreateFrictionlessMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(FrictionlessPath);
            if (existing != null)
                return existing;

            Directory.CreateDirectory(Path.GetDirectoryName(FrictionlessPath));
            var material = new PhysicsMaterial2D("Frictionless") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(material, FrictionlessPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(FrictionlessPath);
        }

        internal static int EnsureLayer(string layerName)
        {
            var tagManager = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");

            // Bereits vorhanden?
            for (int i = 8; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName)
                    return i;
            }
            // Ersten freien benutzerdefinierten Slot belegen.
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(slot.stringValue))
                {
                    slot.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return i;
                }
            }

            Debug.LogWarning($"[M1SceneSetup] Kein freier Layer-Slot für '{layerName}' – nutze Default.");
            return 0;
        }

        internal static void AddSceneToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(
                EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path))
                return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
