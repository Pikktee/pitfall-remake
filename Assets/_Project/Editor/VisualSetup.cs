using System.IO;
using Pitfall.Visual;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal; // Light2D
using Object = UnityEngine.Object;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Wiederverwendbares visuelles Polish: ein mehrlagiger Dschungel-Parallax-
    /// Hintergrund (Himmel-Verlauf, Sonne/Mond, ferne Berge, Nebel, Baumkronen,
    /// Bäume, Büsche, Vordergrund-Laub, nachts Glühwürmchen) und URP-2D-Beleuchtung
    /// (Global-Light je Tageszeit + Akzent-Punktlichter mit Flackern/Glühen).
    /// Welt-Sprites bekommen ein 2D-„Sprite-Lit"-Material, damit die Lichter wirken;
    /// der Hintergrund wird <b>nach</b> <see cref="ApplyLighting"/> erzeugt und bleibt
    /// dadurch unbeleuchtet/hell. Alle Sprites stammen aus <see cref="PlaceholderArt"/>.
    /// </summary>
    internal static class VisualSetup
    {
        private const string LitMaterialPath = "Assets/_Project/Art/SpriteLit.mat";

        // ---------- Tageszeit-Themen ----------

        /// <summary>
        /// Eine Stimmung/Gegend: Himmel, Sonne/Mond, Global-Light und die Tönungen
        /// der Parallax-Silhouetten (die Sprites sind weiß und werden je Ebene
        /// eingefärbt – so entstehen ganz unterschiedliche Biome ohne neue Sprites).
        /// </summary>
        internal struct Theme
        {
            public string Id;
            public Color SkyTop;
            public Color SkyBottom;
            public Color SunMoon;
            public Color GlobalColor;
            public float GlobalIntensity;
            public bool Night;
            public bool Stars;          // Sternenfeld am Himmel
            // Parallax-Tönungen (fern -> nah)
            public Color TintFar;
            public Color TintFog;
            public Color TintCanopy;
            public Color TintTrees;
            public Color TintBushes;
            public Color TintLeaves;
        }

        // Dschungel-Tag (Referenz-Tönungen, von den anderen Biomen variiert).
        internal static Theme Day => new Theme
        {
            Id = "day",
            SkyTop = new Color(0.49f, 0.78f, 0.89f),
            SkyBottom = new Color(0.75f, 0.90f, 0.94f),
            SunMoon = new Color(1f, 0.95f, 0.75f),
            GlobalColor = new Color(1f, 0.97f, 0.90f),
            GlobalIntensity = 0.95f,
            Night = false, Stars = false,
            TintFar = new Color(0.24f, 0.36f, 0.29f, 0.95f),
            TintFog = new Color(0.62f, 0.69f, 0.75f, 0.30f),
            TintCanopy = new Color(0.18f, 0.42f, 0.24f, 0.95f),
            TintTrees = new Color(0.12f, 0.30f, 0.17f, 1f),
            TintBushes = new Color(0.11f, 0.27f, 0.15f, 1f),
            TintLeaves = new Color(0.06f, 0.16f, 0.10f, 0.55f),
        };

        // Morgendämmerung: weiches Rosa/Pfirsich, sanftes Licht.
        internal static Theme Sunrise => new Theme
        {
            Id = "sunrise",
            SkyTop = new Color(0.45f, 0.52f, 0.72f),
            SkyBottom = new Color(1f, 0.78f, 0.62f),
            SunMoon = new Color(1f, 0.86f, 0.62f),
            GlobalColor = new Color(1f, 0.90f, 0.80f),
            GlobalIntensity = 0.85f,
            Night = false, Stars = false,
            TintFar = new Color(0.40f, 0.39f, 0.46f, 0.95f),
            TintFog = new Color(1f, 0.82f, 0.74f, 0.32f),
            TintCanopy = new Color(0.26f, 0.40f, 0.30f, 0.95f),
            TintTrees = new Color(0.18f, 0.30f, 0.22f, 1f),
            TintBushes = new Color(0.15f, 0.28f, 0.18f, 1f),
            TintLeaves = new Color(0.12f, 0.16f, 0.12f, 0.5f),
        };

        internal static Theme Dusk => new Theme
        {
            Id = "dusk",
            SkyTop = new Color(0.16f, 0.18f, 0.33f),
            SkyBottom = new Color(0.88f, 0.54f, 0.36f),
            SunMoon = new Color(1f, 0.72f, 0.42f),
            GlobalColor = new Color(1f, 0.85f, 0.63f),
            GlobalIntensity = 0.72f,
            Night = false, Stars = false,
            TintFar = new Color(0.28f, 0.24f, 0.34f, 0.95f),
            TintFog = new Color(0.85f, 0.55f, 0.45f, 0.30f),
            TintCanopy = new Color(0.20f, 0.26f, 0.26f, 0.95f),
            TintTrees = new Color(0.14f, 0.18f, 0.20f, 1f),
            TintBushes = new Color(0.12f, 0.16f, 0.16f, 1f),
            TintLeaves = new Color(0.07f, 0.10f, 0.11f, 0.55f),
        };

        internal static Theme Night => new Theme
        {
            Id = "night",
            SkyTop = new Color(0.06f, 0.08f, 0.16f),
            SkyBottom = new Color(0.14f, 0.18f, 0.30f),
            SunMoon = new Color(0.87f, 0.90f, 0.94f),
            GlobalColor = new Color(0.46f, 0.55f, 0.72f),
            GlobalIntensity = 0.48f,
            Night = true, Stars = true,
            TintFar = new Color(0.14f, 0.18f, 0.28f, 0.95f),
            TintFog = new Color(0.40f, 0.46f, 0.62f, 0.22f),
            TintCanopy = new Color(0.10f, 0.18f, 0.20f, 0.95f),
            TintTrees = new Color(0.07f, 0.12f, 0.16f, 1f),
            TintBushes = new Color(0.06f, 0.10f, 0.14f, 1f),
            TintLeaves = new Color(0.04f, 0.07f, 0.10f, 0.6f),
        };

        // Sumpf: trübes Grün, dichter Dunst, kühl-grünes Licht.
        internal static Theme Swamp => new Theme
        {
            Id = "swamp",
            SkyTop = new Color(0.30f, 0.40f, 0.36f),
            SkyBottom = new Color(0.55f, 0.62f, 0.46f),
            SunMoon = new Color(0.85f, 0.90f, 0.68f),
            GlobalColor = new Color(0.78f, 0.92f, 0.78f),
            GlobalIntensity = 0.78f,
            Night = false, Stars = false,
            TintFar = new Color(0.20f, 0.30f, 0.26f, 0.95f),
            TintFog = new Color(0.55f, 0.66f, 0.50f, 0.42f),
            TintCanopy = new Color(0.16f, 0.32f, 0.22f, 0.95f),
            TintTrees = new Color(0.12f, 0.24f, 0.16f, 1f),
            TintBushes = new Color(0.10f, 0.22f, 0.14f, 1f),
            TintLeaves = new Color(0.06f, 0.14f, 0.10f, 0.6f),
        };

        // Schlucht/Wüste: warmes Orange/Sand, sparsam, trocken.
        internal static Theme Canyon => new Theme
        {
            Id = "canyon",
            SkyTop = new Color(0.55f, 0.66f, 0.84f),
            SkyBottom = new Color(0.96f, 0.78f, 0.55f),
            SunMoon = new Color(1f, 0.92f, 0.70f),
            GlobalColor = new Color(1f, 0.92f, 0.80f),
            GlobalIntensity = 0.92f,
            Night = false, Stars = false,
            TintFar = new Color(0.55f, 0.40f, 0.34f, 0.95f),
            TintFog = new Color(0.92f, 0.78f, 0.62f, 0.28f),
            TintCanopy = new Color(0.62f, 0.45f, 0.32f, 0.95f),
            TintTrees = new Color(0.48f, 0.34f, 0.24f, 1f),
            TintBushes = new Color(0.40f, 0.30f, 0.22f, 1f),
            TintLeaves = new Color(0.30f, 0.22f, 0.14f, 0.5f),
        };

        // Höhle/Untergrund-Stimmung: dunkles Blaugrau, glitzernde Kristalle (Sterne).
        internal static Theme Cave => new Theme
        {
            Id = "cave",
            SkyTop = new Color(0.05f, 0.06f, 0.10f),
            SkyBottom = new Color(0.12f, 0.12f, 0.18f),
            SunMoon = new Color(0.55f, 0.75f, 0.95f),
            GlobalColor = new Color(0.42f, 0.50f, 0.66f),
            GlobalIntensity = 0.42f,
            Night = true, Stars = true,
            TintFar = new Color(0.16f, 0.16f, 0.22f, 0.97f),
            TintFog = new Color(0.30f, 0.36f, 0.48f, 0.20f),
            TintCanopy = new Color(0.14f, 0.15f, 0.22f, 0.97f),
            TintTrees = new Color(0.12f, 0.13f, 0.18f, 1f),
            TintBushes = new Color(0.10f, 0.11f, 0.16f, 1f),
            TintLeaves = new Color(0.07f, 0.08f, 0.12f, 0.6f),
        };

        /// <summary>Biom je Level – maximale Abwechslung über die 10-Level-Kette.</summary>
        internal static Theme ThemeFor(int levelNumber)
        {
            switch (levelNumber)
            {
                case 1: return Day;
                case 2: return Sunrise;
                case 3: return Canyon;
                case 4: return Dusk;
                case 5: return Swamp;
                case 6: return Day;
                case 7: return Night;
                case 8: return Cave;
                case 9: return Dusk;
                case 10: return Night;
                default: return Day;
            }
        }

        // ---------- 2D-Beleuchtung ----------

        internal enum LightFx { None, Flicker, Pulse }

        /// <summary>
        /// Setzt allen aktuell vorhandenen Welt-Sprites das 2D-Lit-Material und legt
        /// das Global-Light der Tageszeit an. <b>Vor</b> dem Parallax-Hintergrund
        /// aufrufen (der bleibt dann unbeleuchtet/hell).
        /// </summary>
        internal static void ApplyLighting(Theme theme)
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

            var go = new GameObject("GlobalLight2D");
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.color = theme.GlobalColor;
            light.intensity = theme.GlobalIntensity;
        }

        /// <summary>Akzent-Punktlicht (optional flackernd/glühend) – z. B. Feuer, Schatz, Ziel.</summary>
        internal static Light2D AddPointLight(string name, Vector2 pos, Color color,
            float intensity, float radius, LightFx fx = LightFx.None)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            var light = go.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.3f;

            if (fx == LightFx.Flicker)
                go.AddComponent<LightFlicker>();
            else if (fx == LightFx.Pulse)
                go.AddComponent<GlowPulse>();
            return light;
        }

        // ---------- Parallax ----------

        /// <summary>
        /// Baut den geschichteten Dschungel-Hintergrund über die Levelbreite
        /// [<paramref name="minX"/>, <paramref name="maxX"/>].
        /// </summary>
        internal static void CreateParallaxBackground(Theme theme, float minX, float maxX)
        {
            var root = new GameObject("Background").transform;
            float centerX = (minX + maxX) * 0.5f;
            float width = (maxX - minX) + 240f;

            // Himmel-Verlauf (bewegt mit Kamera -> deckt immer).
            var sky = NewLayer(root, "Sky", 1.0f);
            sky.transform.position = new Vector3(centerX, 6f, 0f);
            var skySr = sky.AddComponent<SpriteRenderer>();
            skySr.sprite = PlaceholderArt.SkyGradient(theme.Id, theme.SkyTop, theme.SkyBottom);
            skySr.sortingOrder = -60;
            sky.transform.localScale = new Vector3(width, 40f, 1f);

            // Sternenfeld (Nacht/Höhle): weit hinten, kaum Parallax, glitzert leicht.
            if (theme.Stars)
                CreateStars(root, theme, minX, maxX);

            // Sonne / Mond mit weichem Halo
            var sun = NewLayer(root, theme.Night ? "Moon" : "Sun", 0.95f);
            sun.transform.position = new Vector3(centerX + 10f, 13f, 0f);
            var sunSr = sun.AddComponent<SpriteRenderer>();
            sunSr.sprite = PlaceholderArt.Disc();
            sunSr.color = theme.SunMoon;
            sunSr.sortingOrder = -58;
            sun.transform.localScale = new Vector3(4.5f, 4.5f, 1f);

            // Ferne Berge
            TileBlobs(root, "FarMountains", 0.82f, -52, theme.TintFar,
                minX, maxX, spacing: 16f, baseY: -2.5f, scaleX: 12f, scaleY: 6f, seed: 1);
            // Nebelband
            TileBlobs(root, "Fog", 0.70f, -48, theme.TintFog,
                minX, maxX, spacing: 20f, baseY: 1.5f, scaleX: 14f, scaleY: 3f, seed: 2);
            // Ferne Baumkronen
            TileBlobs(root, "FarCanopy", 0.55f, -42, theme.TintCanopy,
                minX, maxX, spacing: 11f, baseY: 0.5f, scaleX: 7f, scaleY: 4f, seed: 3);
            // Mittlere Bäume
            TileTrees(root, "MidTrees", 0.40f, -32, theme.TintTrees,
                minX, maxX, spacing: 15f, baseY: -1.5f, scale: 1.4f, seed: 4);
            // Nahe Büsche
            TileBlobs(root, "NearBushes", 0.20f, -10, theme.TintBushes,
                minX, maxX, spacing: 6f, baseY: -1.5f, scaleX: 4f, scaleY: 2.5f, seed: 5);
            // Vordergrund-Laub (vor dem Spieler, sparsam, rahmt nur)
            TileLeaves(root, theme.TintLeaves, minX, maxX);

            if (theme.Night)
                CreateFireflies(root, minX, maxX);
        }

        private static GameObject NewLayer(Transform parent, string name, float factor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            var layer = go.AddComponent<ParallaxLayer>();
            var so = new SerializedObject(layer);
            so.FindProperty("parallaxFactor").floatValue = factor;
            so.ApplyModifiedPropertiesWithoutUndo();
            return go;
        }

        private static void TileBlobs(Transform parent, string name, float factor, int order, Color color,
            float minX, float maxX, float spacing, float baseY, float scaleX, float scaleY, int seed)
        {
            var layer = NewLayer(parent, name, factor).transform;
            for (float x = minX - 30f; x <= maxX + 30f; x += spacing)
            {
                float jitter = (PixelCanvas.Hash01(Mathf.RoundToInt(x), 0, seed) - 0.5f) * spacing * 0.6f;
                float hMul = 0.75f + 0.5f * PixelCanvas.Hash01(Mathf.RoundToInt(x), 1, seed);
                var go = new GameObject($"{name}_x{Mathf.RoundToInt(x)}");
                go.transform.SetParent(layer);
                go.transform.position = new Vector3(x + jitter, baseY, 0f);
                go.transform.localScale = new Vector3(scaleX, scaleY * hMul, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PlaceholderArt.Blob();
                sr.color = color;
                sr.sortingOrder = order;
            }
        }

        private static void TileTrees(Transform parent, string name, float factor, int order, Color color,
            float minX, float maxX, float spacing, float baseY, float scale, int seed)
        {
            var layer = NewLayer(parent, name, factor).transform;
            for (float x = minX - 20f; x <= maxX + 20f; x += spacing)
            {
                float jitter = (PixelCanvas.Hash01(Mathf.RoundToInt(x), 0, seed) - 0.5f) * spacing * 0.5f;
                float s = scale * (0.85f + 0.4f * PixelCanvas.Hash01(Mathf.RoundToInt(x), 2, seed));
                var go = new GameObject($"{name}_x{Mathf.RoundToInt(x)}");
                go.transform.SetParent(layer);
                go.transform.position = new Vector3(x + jitter, baseY, 0f);
                go.transform.localScale = new Vector3(s, s, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PlaceholderArt.Tree();
                sr.color = color;
                sr.sortingOrder = order;
            }
        }

        private static void TileLeaves(Transform parent, Color color, float minX, float maxX)
        {
            // Nur hängendes Laub OBEN (rahmt die Szene), hoch genug + halbtransparent,
            // damit es die Lauf-/Sprunglinie des Spielers nie verdeckt.
            var layer = NewLayer(parent, "ForegroundLeaves", 0.08f).transform;
            int i = 0;
            for (float x = minX; x <= maxX; x += 20f)
            {
                var go = new GameObject($"Leaf_{i}");
                go.transform.SetParent(layer);
                go.transform.position = new Vector3(x, 10.5f, 0f);
                go.transform.localScale = new Vector3(3f, -3f, 1f); // gespiegelt -> hängt herab
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PlaceholderArt.Leaf();
                sr.color = color;
                sr.sortingOrder = 50;
                i++;
            }
        }

        /// <summary>Statisches Sternenfeld (Nacht/Höhle): viele kleine, leicht pulsierende Punkte weit hinten.</summary>
        private static void CreateStars(Transform parent, Theme theme, float minX, float maxX)
        {
            var layer = NewLayer(parent, "Stars", 0.98f).transform;
            int count = Mathf.Clamp(Mathf.RoundToInt((maxX - minX) / 3.5f), 12, 90);
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(minX - 20f, maxX + 20f, PixelCanvas.Hash01(i, 11, 21));
                float y = 5f + PixelCanvas.Hash01(i, 22, 23) * 16f;
                float s = 0.05f + PixelCanvas.Hash01(i, 33, 24) * 0.12f;
                var go = new GameObject($"Star_{i}");
                go.transform.SetParent(layer);
                go.transform.position = new Vector3(x, y, 0f);
                go.transform.localScale = Vector3.one * s;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PlaceholderArt.Disc();
                sr.color = new Color(1f, 1f, 0.95f, 0.5f + 0.5f * PixelCanvas.Hash01(i, 44, 25));
                sr.sortingOrder = -59;
                // Funkeln rein über Sprite-Alpha (KEIN Licht) -> keine hunderten Punktlichter.
                var tw = go.AddComponent<Pitfall.Visual.Twinkle>();
                var gso = new SerializedObject(tw);
                var ph = gso.FindProperty("phase");
                if (ph != null) ph.floatValue = i * 0.7f;
                gso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void CreateFireflies(Transform parent, float minX, float maxX)
        {
            var layer = new GameObject("Fireflies");
            layer.transform.SetParent(parent);
            int count = Mathf.Clamp(Mathf.RoundToInt((maxX - minX) / 30f), 3, 10);
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Lerp(minX, maxX, (i + 0.5f) / count);
                float y = 1.5f + PixelCanvas.Hash01(i, 9, 6) * 4f;
                var go = new GameObject($"Firefly_{i}");
                go.transform.SetParent(layer.transform);
                go.transform.position = new Vector3(x, y, 0f);
                go.transform.localScale = Vector3.one * 0.18f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = PlaceholderArt.Disc();
                sr.color = new Color(1f, 0.92f, 0.6f);
                sr.sortingOrder = 15;
                var light = go.AddComponent<Light2D>();
                light.lightType = Light2D.LightType.Point;
                light.color = new Color(1f, 0.92f, 0.6f);
                light.intensity = 0.4f;
                light.pointLightOuterRadius = 1.2f;
                var w = go.AddComponent<FireflyWander>();
                var so = new SerializedObject(w);
                so.FindProperty("phase").floatValue = i * 1.3f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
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
