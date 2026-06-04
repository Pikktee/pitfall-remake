using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Prozedurale Platzhalter-Sprites (Dschungel-Pitfall-Thema). Jeder Akteur wird
    /// deterministisch als PNG unter <c>Assets/_Project/Art/Generated/</c> gezeichnet
    /// (über <see cref="PixelCanvas"/>) und gecacht – kein Random, reproduzierbar,
    /// später durch echte Art ersetzbar. Vollfarbige Akteur-Sprites werden mit
    /// <c>SpriteRenderer.color = white</c> verwendet; tönbare Silhouetten (Hügel,
    /// Bäume, Sonne) werden je Parallax-Ebene eingefärbt.
    ///
    /// Farbcode (hart): Rot = Gefahr, Gold = Schatz/Ziel, Rosa+Ring = Extra-Leben,
    /// Gras-Oberkante = begehbarer Boden.
    /// </summary>
    internal static class PlaceholderArt
    {
        private const string Dir = "Assets/_Project/Art/Generated/";

        // ---- Palette (RGB 0..1, aus dem Design-Plan) ----
        private static class P
        {
            public static readonly Color Outline = new Color(0.10f, 0.08f, 0.06f);
            public static readonly Color Grass = new Color(0.36f, 0.66f, 0.23f);
            public static readonly Color GrassLight = new Color(0.46f, 0.78f, 0.30f);
            public static readonly Color GrassBlade = new Color(0.24f, 0.48f, 0.16f);
            public static readonly Color Dirt = new Color(0.42f, 0.29f, 0.17f);
            public static readonly Color DirtDark = new Color(0.26f, 0.18f, 0.10f);
            public static readonly Color PlayerShirt = new Color(0.91f, 0.70f, 0.23f);
            public static readonly Color PlayerSkin = new Color(0.85f, 0.63f, 0.40f);
            public static readonly Color PlayerPants = new Color(0.42f, 0.29f, 0.17f);
            public static readonly Color Hat = new Color(0.35f, 0.24f, 0.13f);
            public static readonly Color Gold = new Color(0.95f, 0.76f, 0.20f);
            public static readonly Color GoldShine = new Color(1f, 0.95f, 0.69f);
            public static readonly Color GoldDark = new Color(0.72f, 0.52f, 0.05f);
            public static readonly Color Danger = new Color(0.85f, 0.20f, 0.17f);
            public static readonly Color Heart = new Color(1f, 0.44f, 0.64f);
            public static readonly Color HeartLight = new Color(1f, 0.70f, 0.82f);
            public static readonly Color WarmLight = new Color(1f, 0.66f, 0.20f);
            public static readonly Color ScorpBody = new Color(0.35f, 0.23f, 0.13f);
            public static readonly Color ScorpDark = new Color(0.22f, 0.14f, 0.08f);
            public static readonly Color SnakeBody = new Color(0.30f, 0.60f, 0.27f);
            public static readonly Color SnakeDark = new Color(0.16f, 0.36f, 0.18f);
            public static readonly Color BatBody = new Color(0.16f, 0.10f, 0.21f);
            public static readonly Color CrocBody = new Color(0.22f, 0.46f, 0.24f);
            public static readonly Color CrocDark = new Color(0.13f, 0.30f, 0.16f);
            public static readonly Color Teeth = new Color(0.95f, 0.92f, 0.81f);
            public static readonly Color Tar = new Color(0.10f, 0.08f, 0.06f);
            public static readonly Color TarTop = new Color(0.17f, 0.13f, 0.09f);
            public static readonly Color TarSheen = new Color(0.30f, 0.22f, 0.34f);
            public static readonly Color Wood = new Color(0.50f, 0.35f, 0.19f);
            public static readonly Color WoodLight = new Color(0.64f, 0.47f, 0.26f);
            public static readonly Color WoodDark = new Color(0.32f, 0.22f, 0.12f);
            public static readonly Color Stone = new Color(0.60f, 0.63f, 0.65f);
            public static readonly Color StoneDark = new Color(0.40f, 0.43f, 0.46f);
            public static readonly Color White = Color.white;
        }

        // ---- Cache + Import-Infrastruktur ----

        private static Sprite Make(string name, int w, int h, float ppu, System.Action<PixelCanvas> draw,
            FilterMode filter = FilterMode.Point)
        {
            string path = Dir + name + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
                return existing;

            Directory.CreateDirectory(Dir);
            var canvas = new PixelCanvas(w, h);
            draw(canvas);

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(canvas.ToColor32());
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = ppu;
            imp.filterMode = filter; // Verläufe (Himmel/Vignette) glätten -> Bilinear
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ================= AKTEUR-SPRITES (vollfarbig) =================

        /// <summary>Abenteurer ~1×1 Welteinheit (Pivot Mitte).</summary>
        public static Sprite Player() => Make("player", 32, 32, 32f, c =>
        {
            // Beine/Stiefel
            c.Rect(11, 2, 15, 8, P.PlayerPants);
            c.Rect(17, 2, 21, 8, P.PlayerPants);
            c.Rect(11, 2, 15, 4, P.DirtDark); // Stiefel
            c.Rect(17, 2, 21, 4, P.DirtDark);
            // Hemd/Oberkörper (Volumen via Gradient)
            c.RectVGradient(9, 8, 23, 21, P.PlayerShirt, new Color(0.7f, 0.52f, 0.16f));
            // Arme
            c.Rect(7, 10, 9, 18, P.PlayerSkin);
            c.Rect(23, 10, 25, 18, P.PlayerSkin);
            // Kopf
            c.Disc(16, 24, 4.2f, P.PlayerSkin);
            // Augen
            c.Rect(14, 24, 14, 24, P.Outline);
            c.Rect(18, 24, 18, 24, P.Outline);
            // Hut: Krempe + Krone + Band
            c.Rect(8, 27, 24, 28, P.Hat);
            c.Rect(12, 28, 20, 31, P.Hat);
            c.Rect(12, 28, 20, 28, P.PlayerShirt); // Hutband
            c.Outline(P.Outline, 1);
        });

        /// <summary>Schatz (goldene Edelstein-Raute).</summary>
        public static Sprite Treasure() => Make("treasure", 28, 28, 28f, c =>
        {
            var top = new Vector2(14, 26);
            var bottom = new Vector2(14, 2);
            var left = new Vector2(3, 16);
            var right = new Vector2(25, 16);
            c.Triangle(top, right, bottom, P.Gold);
            c.Triangle(top, bottom, left, P.Gold);
            // untere Facetten dunkler
            c.Triangle(left, right, bottom, P.GoldDark);
            // Glanz oben links
            c.Triangle(top, new Vector2(8, 19), left, P.GoldShine);
            c.Outline(P.Outline, 1);
        });

        /// <summary>Extra-Leben (rosa Herz mit weißem Ring + Gold-Outline). 32x32, damit
        /// der Ring an den Rändern nicht clippt; PPU 32 -> weiterhin ~1x1 Welteinheit.</summary>
        public static Sprite Heart() => Make("heart", 32, 32, 32f, c =>
        {
            c.Disc(11, 20, 6.5f, P.Heart);
            c.Disc(21, 20, 6.5f, P.Heart);
            c.Triangle(new Vector2(4, 20), new Vector2(28, 20), new Vector2(16, 4), P.Heart);
            // Glanz
            c.Disc(10, 22, 2.3f, P.HeartLight);
            // weißer Ring + Gold-Außenlinie
            c.Outline(P.White, 2);
            c.Outline(P.Gold, 1);
        });

        /// <summary>Bodenkachel: Gras-Oberkante + Erde. Reine Horizontalbänder, damit
        /// sie sich beim Strecken (localScale) ohne hässliche Streifen verhält.</summary>
        public static Sprite GroundTile() => Make("ground", 32, 32, 32f, c =>
        {
            c.RectVGradient(0, 0, 31, 22, P.DirtDark, P.Dirt); // Erde, unten dunkler
            // dünne, weiche Erdtextur (horizontal -> beim Strecken Schlieren = Erdschichten)
            c.Speckle(0, 2, 31, 20, P.DirtDark, 0.08f, 11);
            // Gras-Band oben mit Übergangskante
            c.Rect(0, 22, 31, 23, P.GrassBlade); // dunkler Übergang Erde->Gras
            c.RectVGradient(0, 24, 31, 31, P.Grass, P.GrassLight);
            c.Rect(0, 0, 31, 0, P.Outline); // dunkle Unterkante
        });

        /// <summary>Fels/Wand-Kachel (Untergrund, in beide Richtungen streckbar).</summary>
        public static Sprite RockTile() => Make("rock", 32, 32, 32f, c =>
        {
            c.RectVGradient(0, 0, 31, 31, P.DirtDark, new Color(0.34f, 0.24f, 0.15f));
            c.Speckle(0, 0, 31, 31, P.Outline, 0.08f, 31);
            c.Speckle(0, 0, 31, 31, P.Wood, 0.05f, 37);
        });

        /// <summary>Skorpion (zeigt nach rechts; Scorpion spiegelt per localScale.x).</summary>
        public static Sprite Scorpion() => Make("scorpion", 40, 24, 24f, c =>
        {
            // Körper
            c.Ellipse(17, 9, 9f, 4.5f, P.ScorpBody);
            c.Ellipse(17, 9, 9f, 4.5f, P.ScorpBody);
            c.Ellipse(12, 9, 4f, 3f, P.ScorpDark); // Segmentschatten
            // Beine
            for (int i = 0; i < 4; i++)
                c.Line(new Vector2(12 + i * 3, 6), new Vector2(11 + i * 3, 2), 1.2f, P.ScorpDark);
            // Scheren vorn (rechts)
            c.Triangle(new Vector2(26, 11), new Vector2(33, 13), new Vector2(33, 9), P.ScorpBody);
            c.Triangle(new Vector2(26, 7), new Vector2(33, 9), new Vector2(33, 5), P.ScorpBody);
            // Schwanz (nach hinten-oben gebogen) + roter Stachel
            c.Disc(9, 12, 2.6f, P.ScorpBody);
            c.Disc(7, 16, 2.2f, P.ScorpBody);
            c.Disc(8, 20, 1.8f, P.ScorpBody);
            c.Triangle(new Vector2(6, 21), new Vector2(10, 21), new Vector2(8, 24), P.Danger); // Stachel
            c.Outline(P.Outline, 1);
        });

        /// <summary>Schlange (liegendes S; Kopf rechts mit rotem Auge).</summary>
        public static Sprite Snake() => Make("snake", 48, 24, 24f, c =>
        {
            for (int x = 5; x <= 40; x++)
            {
                float y = 12f + Mathf.Sin((x - 5) / 35f * Mathf.PI * 2f) * 5f;
                c.Disc(x, y, 4.2f, P.SnakeBody);
            }
            // Flecken
            c.Speckle(5, 4, 40, 20, P.SnakeDark, 0.10f, 5);
            // Kopf rechts
            float hy = 12f + Mathf.Sin(35f / 35f * Mathf.PI * 2f) * 5f;
            c.Triangle(new Vector2(40, hy - 4), new Vector2(40, hy + 4), new Vector2(47, hy), P.SnakeBody);
            c.Rect(43, (int)hy + 1, 44, (int)hy + 2, P.Danger); // Auge
            c.Line(new Vector2(47, hy), new Vector2(48, hy), 1f, P.Danger); // Zunge
            c.Outline(P.Outline, 1);
        });

        /// <summary>Fledermaus (dunkle Silhouette, rote Augen). localScale=1 lassen (Bat staucht selbst).</summary>
        public static Sprite Bat() => Make("bat", 32, 20, 22f, c =>
        {
            c.Ellipse(16, 10, 3.2f, 5f, P.BatBody); // Körper
            // Flügel
            c.Triangle(new Vector2(16, 13), new Vector2(2, 17), new Vector2(5, 8), P.BatBody);
            c.Triangle(new Vector2(16, 13), new Vector2(30, 17), new Vector2(27, 8), P.BatBody);
            // Ohren
            c.Triangle(new Vector2(13, 14), new Vector2(15, 14), new Vector2(13, 18), P.BatBody);
            c.Triangle(new Vector2(19, 14), new Vector2(17, 14), new Vector2(19, 18), P.BatBody);
            // Augen
            c.Rect(14, 10, 14, 10, P.Danger);
            c.Rect(18, 10, 18, 10, P.Danger);
            c.Outline(P.Outline, 1);
        });

        /// <summary>Krokodil-Körper (zeigt nach rechts; Kopf rechts).</summary>
        public static Sprite CrocodileBody() => Make("croc_body", 64, 28, 28f, c =>
        {
            c.RectVGradient(4, 6, 58, 18, P.CrocBody, P.CrocDark);
            c.Ellipse(56, 12, 8f, 7f, P.CrocBody); // Kopf rechts
            // Schwanz links
            c.Triangle(new Vector2(4, 8), new Vector2(4, 16), new Vector2(-2, 12), P.CrocBody);
            // Rückenzacken
            for (int x = 10; x < 54; x += 7)
                c.Triangle(new Vector2(x, 18), new Vector2(x + 5, 18), new Vector2(x + 2, 23), P.CrocDark);
            // Augenhöcker
            c.Disc(54, 19, 2.5f, P.CrocBody);
            c.Rect(54, 19, 54, 19, P.Danger);
            c.Outline(P.Outline, 1);
        });

        /// <summary>Krokodil-Maul (rot + Zähne); nur in der Tötungsphase sichtbar.</summary>
        public static Sprite CrocodileMouth() => Make("croc_mouth", 24, 24, 28f, c =>
        {
            c.Triangle(new Vector2(2, 12), new Vector2(22, 20), new Vector2(22, 12), P.Danger); // oben
            c.Triangle(new Vector2(2, 12), new Vector2(22, 12), new Vector2(22, 4), P.Danger);  // unten
            // Zähne
            for (int i = 0; i < 4; i++)
            {
                int x = 6 + i * 4;
                c.Triangle(new Vector2(x, 12), new Vector2(x + 3, 12), new Vector2(x + 1, 9), P.Teeth);
                c.Triangle(new Vector2(x, 12), new Vector2(x + 3, 12), new Vector2(x + 1, 15), P.Teeth);
            }
            c.Outline(P.Outline, 1);
        });

        /// <summary>Feuer-Flamme (vollfarbig; Fire tönt aktiv=weiß, Glut=dunkel).</summary>
        public static Sprite Flame() => Make("flame", 24, 48, 24f, c =>
        {
            c.Triangle(new Vector2(2, 6), new Vector2(22, 6), new Vector2(12, 46), P.Danger);
            c.Disc(12, 8, 10f, P.Danger);
            c.Triangle(new Vector2(5, 8), new Vector2(19, 8), new Vector2(12, 38), P.WarmLight);
            c.Disc(12, 9, 6.5f, P.WarmLight);
            c.Triangle(new Vector2(8, 10), new Vector2(16, 10), new Vector2(12, 30), P.Gold);
            c.Disc(12, 11, 3.5f, P.Gold);
            // flackernde Außenkante
            c.Speckle(2, 20, 22, 46, P.WarmLight, 0.10f, 9);
        });

        /// <summary>Teer-Oberfläche (~1×0.8; in X gestreckt). Dunkel, absorbiert Licht.</summary>
        public static Sprite TarSurface() => Make("tar", 32, 26, 32f, c =>
        {
            c.RectVGradient(0, 0, 31, 25, P.Tar, P.TarTop);
            c.Disc(8, 16, 4f, new Color(0.20f, 0.15f, 0.10f));
            c.Disc(22, 13, 5f, new Color(0.20f, 0.15f, 0.10f));
            c.Rect(7, 18, 7, 18, P.White); // Blasen-Glanz
            c.Rect(21, 16, 21, 16, P.White);
            c.Speckle(0, 8, 31, 25, P.TarSheen, 0.05f, 13);
        });

        /// <summary>Rollender Baumstamm (Stirnholz mit Jahresringen) ~1×1.</summary>
        public static Sprite Log() => Make("log", 40, 40, 40f, c =>
        {
            c.Disc(20, 20, 18f, P.Wood);
            c.Disc(20, 20, 13f, P.WoodLight);
            c.Disc(20, 20, 9f, P.Wood);
            c.Disc(20, 20, 5f, P.WoodLight);
            c.Disc(20, 20, 2.2f, P.WoodDark);
            // radiale Maserung (macht den Spin sichtbar)
            c.Line(new Vector2(20, 20), new Vector2(20, 38), 1f, P.WoodDark);
            c.Line(new Vector2(20, 20), new Vector2(36, 28), 1f, P.WoodDark);
            c.Outline(P.Outline, 1);
        });

        /// <summary>Levelziel: Stein-Tempeltor mit goldener Glyphe.</summary>
        public static Sprite ExitTotem() => Make("exit_totem", 48, 64, 32f, c =>
        {
            c.Disc(24, 50, 21f, P.StoneDark); // Bogen-Dom
            c.RectVGradient(4, 2, 44, 50, P.Stone, P.StoneDark);
            // Durchgang
            c.Rect(16, 2, 32, 46, new Color(0.10f, 0.08f, 0.05f));
            c.Disc(24, 46, 8f, new Color(0.10f, 0.08f, 0.05f));
            // goldene Glyphe
            c.Triangle(new Vector2(24, 38), new Vector2(30, 30), new Vector2(18, 30), P.Gold);
            c.Triangle(new Vector2(24, 22), new Vector2(30, 30), new Vector2(18, 30), P.Gold);
            // Stein-Fugen
            c.Rect(4, 24, 44, 24, P.StoneDark);
            c.Outline(P.Outline, 1);
        });

        // ================= HINTERGRUND-SPRITES =================

        /// <summary>Vertikaler Himmel-Verlauf (oben→unten), benannt nach Tageszeit, getönt nicht.</summary>
        public static Sprite SkyGradient(string id, Color top, Color bottom) =>
            Make("sky_" + id, 16, 96, 16f, c => c.RectVGradient(0, 0, 15, 95, top, bottom), FilterMode.Bilinear);

        /// <summary>Holzschild für Menü-/End-Screen-Buttons (gestreckt nutzbar).</summary>
        public static Sprite Sign() => Make("ui_sign", 64, 24, 32f, c =>
        {
            c.RectVGradient(0, 0, 63, 23, P.WoodDark, P.Wood);
            c.Speckle(2, 3, 61, 20, P.WoodDark, 0.05f, 17);
            // Rahmen
            c.Rect(0, 0, 63, 1, P.Outline);
            c.Rect(0, 22, 63, 23, P.Outline);
            c.Rect(0, 0, 1, 23, P.Outline);
            c.Rect(62, 0, 63, 23, P.Outline);
            // Nieten in den Ecken
            c.Disc(5, 5, 1.6f, P.WoodLight);
            c.Disc(58, 5, 1.6f, P.WoodLight);
            c.Disc(5, 18, 1.6f, P.WoodLight);
            c.Disc(58, 18, 1.6f, P.WoodLight);
        });

        /// <summary>Vollbild-Vignette (transparent in der Mitte, dunkel zu den Rändern).</summary>
        public static Sprite Vignette() => Make("ui_vignette", 64, 64, 64f, c =>
        {
            var black = new Color(0f, 0f, 0f, 1f);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 31.5f;
                    float dy = (y - 31.5f) / 31.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((d - 0.55f) / 0.45f);
                    a = a * a * 0.8f;
                    if (a > 0f)
                        c.Blend(x, y, black, a);
                }
        }, FilterMode.Bilinear);

        /// <summary>Weiße runde Sonnen-/Mondscheibe mit weichem Halo (wird getönt).</summary>
        public static Sprite Disc() => Make("disc", 48, 48, 48f, c =>
        {
            c.Disc(24, 24, 22f, new Color(1f, 1f, 1f, 0.25f)); // Halo
            c.Disc(24, 24, 14f, Color.white);
        });

        /// <summary>Weiße runde Hügel-/Kronen-Silhouette (wird je Ebene getönt).</summary>
        public static Sprite Blob() => Make("blob", 64, 48, 16f, c =>
        {
            c.Disc(20, 18, 18f, Color.white);
            c.Disc(40, 22, 22f, Color.white);
            c.Disc(54, 16, 14f, Color.white);
            c.Rect(0, 0, 63, 16, Color.white); // flache Basis
        });

        /// <summary>Weiße Baum-Silhouette (Stamm + Krone), wird getönt.</summary>
        public static Sprite Tree() => Make("tree", 48, 80, 16f, c =>
        {
            c.Rect(21, 0, 27, 42, Color.white); // Stamm
            c.Disc(24, 56, 20f, Color.white);   // Krone
            c.Disc(12, 50, 12f, Color.white);
            c.Disc(36, 50, 12f, Color.white);
        });

        /// <summary>Weißes Blatt-Dreieck (Vordergrund-Rahmen), wird dunkel getönt.</summary>
        public static Sprite Leaf() => Make("leaf", 48, 48, 16f, c =>
        {
            c.Triangle(new Vector2(0, 24), new Vector2(48, 40), new Vector2(40, 4), Color.white);
            c.Triangle(new Vector2(0, 24), new Vector2(40, 4), new Vector2(20, 2), Color.white);
        });
    }
}
