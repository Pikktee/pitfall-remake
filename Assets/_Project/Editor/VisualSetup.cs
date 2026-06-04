using System.IO;
using Pitfall.Visual;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal; // Light2D
using Object = UnityEngine.Object;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Wiederverwendbares visuelles Polish für Szenen: Parallax-Hintergrund
    /// (mehrere Ebenen mit unterschiedlichem Tempo) und URP-2D-Beleuchtung
    /// (Global-Light + Akzent-Punktlichter). Die Welt-Sprites bekommen dabei ein
    /// 2D-„Sprite-Lit"-Material, damit die Lichter sie überhaupt beeinflussen.
    /// Platzhalter-Optik aus dem Square-Sprite – später durch echte Art ersetzbar.
    /// </summary>
    internal static class VisualSetup
    {
        private const string LitMaterialPath = "Assets/_Project/Art/SpriteLit.mat";

        // ---------- Parallax ----------

        internal static void CreateParallaxBackground(Sprite square)
        {
            var root = new GameObject("Background");

            CreateSkyLayer(root.transform, square, "Sky", factor: 0.9f, order: -30,
                color: new Color(0.45f, 0.68f, 0.85f),
                size: new Vector2(220f, 60f), pos: new Vector2(0f, 8f));

            CreateScatterLayer(root.transform, square, "FarHills", factor: 0.6f, order: -20,
                color: new Color(0.22f, 0.38f, 0.24f), blockSize: new Vector2(10f, 6f),
                baseY: -1f, spacing: 9f, seed: 1);

            CreateScatterLayer(root.transform, square, "NearBushes", factor: 0.32f, order: -10,
                color: new Color(0.14f, 0.28f, 0.16f), blockSize: new Vector2(4f, 3f),
                baseY: -1.5f, spacing: 5f, seed: 2);
        }

        private static void CreateSkyLayer(Transform parent, Sprite square, string name,
            float factor, int order, Color color, Vector2 size, Vector2 pos)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent);
            layer.transform.position = pos;
            AddParallax(layer, factor);

            var sr = layer.AddComponent<SpriteRenderer>();
            sr.sprite = square;
            sr.color = color;
            sr.sortingOrder = order;
            layer.transform.localScale = new Vector3(size.x, size.y, 1f);
        }

        private static void CreateScatterLayer(Transform parent, Sprite square, string name,
            float factor, int order, Color color, Vector2 blockSize, float baseY, float spacing, int seed)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent);
            AddParallax(layer, factor);

            int count = Mathf.CeilToInt(220f / spacing);
            float startX = -110f;
            for (int i = 0; i < count; i++)
            {
                float x = startX + i * spacing;
                // Deterministische Höhenvariation (kein Random -> reproduzierbare Szene).
                float h = blockSize.y * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(i * 1.3f + seed)));

                var go = new GameObject($"{name}_{i}");
                go.transform.SetParent(layer.transform);
                go.transform.localPosition = new Vector3(x, baseY + h * 0.5f, 0f);
                go.transform.localScale = new Vector3(blockSize.x, h, 1f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = square;
                sr.color = color;
                sr.sortingOrder = order;
            }
        }

        private static void AddParallax(GameObject go, float factor)
        {
            var layer = go.AddComponent<ParallaxLayer>();
            var so = new SerializedObject(layer);
            so.FindProperty("parallaxFactor").floatValue = factor;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- 2D-Beleuchtung ----------

        /// <summary>
        /// Setzt allen aktuell vorhandenen Welt-Sprites ein 2D-Lit-Material und legt
        /// ein Global-Light plus die übergebenen Akzent-Punktlichter an. <b>Vor</b>
        /// dem Erzeugen des Parallax-Hintergrunds aufrufen, damit dieser unbeleuchtet
        /// (hell) bleibt.
        /// </summary>
        internal static void ApplyLighting(float globalIntensity, params (string name, Vector2 pos, Color color, float intensity, float radius)[] accents)
        {
            Material lit = GetOrCreateLitMaterial();
            if (lit != null)
            {
                foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                    sr.sharedMaterial = lit;
            }
            else
            {
                Debug.LogWarning("[VisualSetup] 2D-Lit-Shader nicht gefunden – Sprites bleiben unbeleuchtet.");
            }

            CreateGlobalLight("GlobalLight2D", new Color(1f, 0.97f, 0.9f), globalIntensity);
            foreach (var a in accents)
                CreatePointLight(a.name, a.pos, a.color, a.intensity, a.radius);
        }

        private static void CreateGlobalLight(string name, Color color, float intensity)
        {
            var go = new GameObject(name);
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = color;
            light.intensity = intensity;
        }

        private static void CreatePointLight(string name, Vector2 pos, Color color, float intensity, float outerRadius)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = outerRadius;
            light.pointLightInnerRadius = outerRadius * 0.3f;
        }

        private static Material GetOrCreateLitMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default");
            if (shader == null)
                return null;

            Directory.CreateDirectory(Path.GetDirectoryName(LitMaterialPath));
            var mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, LitMaterialPath);
            AssetDatabase.SaveAssets();
            return AssetDatabase.LoadAssetAtPath<Material>(LitMaterialPath);
        }
    }
}
