using System.Collections.Generic;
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

        /// <summary>
        /// Wenn true, zeichnet <see cref="Make"/> jeden Sprite einmal pro Lauf neu und
        /// überschreibt die PNG <b>in-place</b> (Datei-Inhalt neu, <c>.meta</c>/GUID bleiben
        /// erhalten) – statt aus dem Cache zu laden. So werden Stil-Änderungen wirksam, ohne
        /// die PNGs zu löschen (kein leerer Zwischenzustand) und ohne Asset-Referenzen zu
        /// brechen (GUIDs bleiben). Von <c>ArtTools.RegenerateArt</c> gesetzt.
        /// </summary>
        internal static bool ForceRedraw;

        // Verhindert mehrfaches Neu-Zeichnen desselben Sprites in einem Force-Lauf
        // (SceneSetupAll ruft jede Sprite-Methode vielfach auf -> sonst sehr langsam).
        private static readonly HashSet<string> _redrawnThisRun = new HashSet<string>();

        /// <summary>Setzt die „schon neu gezeichnet"-Markierung zurück (vor einem Force-Lauf aufrufen).</summary>
        internal static void ClearRedrawTracking() => _redrawnThisRun.Clear();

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

            // ---- Cel-Shading-Ramps (M9: Isaac/Brotato-Look, sattes Dschungel-Setting) ----
            // Je Material ein Shadow/Mid/Light-Triplett mit kräftigem Kontrast. Die alten
            // Einzelfarben oben bleiben als Mid-Referenz erhalten; neue Sprites nutzen die Ramps.
            // Lichtrichtung: oben-links (Light), Schatten unten-rechts.

            // Spieler – Abenteurer in sattem Gold-Hemd.
            public static readonly Color ShirtShadow = new Color(0.72f, 0.46f, 0.10f);
            public static readonly Color ShirtMid = new Color(0.96f, 0.72f, 0.18f);
            public static readonly Color ShirtLight = new Color(1.00f, 0.89f, 0.44f);
            public static readonly Color SkinShadow = new Color(0.62f, 0.40f, 0.24f);
            public static readonly Color SkinMid = new Color(0.88f, 0.64f, 0.41f);
            public static readonly Color SkinLight = new Color(1.00f, 0.83f, 0.62f);
            public static readonly Color PantsShadow = new Color(0.24f, 0.15f, 0.08f);
            public static readonly Color PantsMid = new Color(0.44f, 0.30f, 0.17f);
            public static readonly Color PantsLight = new Color(0.60f, 0.43f, 0.26f);
            public static readonly Color HatShadow = new Color(0.20f, 0.12f, 0.06f);
            public static readonly Color HatMid = new Color(0.40f, 0.27f, 0.14f);
            public static readonly Color HatLight = new Color(0.56f, 0.41f, 0.23f);
            public static readonly Color BootMid = new Color(0.32f, 0.20f, 0.11f);
            public static readonly Color BootLight = new Color(0.46f, 0.31f, 0.18f);

            // Feuer – heißer Kern (fast weiß) bis kühler roter Rand; Glut für die Aus-Phase.
            public static readonly Color FireCore = new Color(1.00f, 0.96f, 0.66f);
            public static readonly Color FireMid = new Color(1.00f, 0.62f, 0.16f);
            public static readonly Color FireOuter = new Color(0.92f, 0.27f, 0.12f);
            public static readonly Color FireDeep = new Color(0.62f, 0.13f, 0.08f);
            public static readonly Color Ember = new Color(0.46f, 0.16f, 0.07f);
            public static readonly Color EmberGlow = new Color(0.96f, 0.46f, 0.16f);

            // Gegner-Ramps (sattes Setting, Lichtrichtung oben-links). Stachel/Augen = Danger.
            public static readonly Color ScorpShadow = new Color(0.22f, 0.13f, 0.06f);
            public static readonly Color ScorpMid = new Color(0.44f, 0.27f, 0.13f);
            public static readonly Color ScorpLight = new Color(0.60f, 0.40f, 0.21f);
            public static readonly Color SnakeShadow = new Color(0.13f, 0.34f, 0.16f);
            public static readonly Color SnakeMid = new Color(0.30f, 0.62f, 0.27f);
            public static readonly Color SnakeLight = new Color(0.52f, 0.82f, 0.38f);
            public static readonly Color SnakeBelly = new Color(0.80f, 0.85f, 0.52f);
            public static readonly Color BatShadow = new Color(0.10f, 0.07f, 0.16f);
            public static readonly Color BatMid = new Color(0.22f, 0.14f, 0.30f);
            public static readonly Color BatLight = new Color(0.38f, 0.27f, 0.48f);
            public static readonly Color CrocShadow = new Color(0.11f, 0.28f, 0.15f);
            public static readonly Color CrocMid = new Color(0.26f, 0.52f, 0.27f);
            public static readonly Color CrocLight = new Color(0.44f, 0.70f, 0.36f);
            public static readonly Color CrocBelly = new Color(0.78f, 0.82f, 0.50f);
            public static readonly Color MawRed = new Color(0.72f, 0.13f, 0.16f);

            // Umwelt-Ramps (Boden/Fels/Stein/Holz/Gold) – satt, kontrastreich.
            public static readonly Color GrassShadow = new Color(0.20f, 0.42f, 0.16f);
            public static readonly Color GrassMid = new Color(0.34f, 0.64f, 0.24f);
            public static readonly Color GrassHi = new Color(0.54f, 0.84f, 0.34f);
            public static readonly Color DirtShadow = new Color(0.22f, 0.14f, 0.08f);
            public static readonly Color DirtMid = new Color(0.46f, 0.31f, 0.18f);
            public static readonly Color DirtHi = new Color(0.60f, 0.44f, 0.27f);
            public static readonly Color StoneShadow = new Color(0.34f, 0.37f, 0.40f);
            public static readonly Color StoneMid = new Color(0.56f, 0.60f, 0.63f);
            public static readonly Color StoneHi = new Color(0.74f, 0.78f, 0.80f);
            public static readonly Color WoodShadow = new Color(0.30f, 0.20f, 0.10f);
            public static readonly Color WoodMid = new Color(0.52f, 0.36f, 0.20f);
            public static readonly Color WoodHi = new Color(0.70f, 0.52f, 0.31f);
            public static readonly Color GoldHi = new Color(1f, 0.96f, 0.66f);
        }

        // ---- Cache + Import-Infrastruktur ----

        private static Sprite Make(string name, int w, int h, float ppu, System.Action<PixelCanvas> draw,
            FilterMode filter = FilterMode.Point)
        {
            string path = Dir + name + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            // Aus Cache laden – außer im Force-Lauf den Sprite einmalig in-place neu zeichnen.
            if (existing != null && !(ForceRedraw && !_redrawnThisRun.Contains(name)))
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
            _redrawnThisRun.Add(name);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ================= AKTEUR-SPRITES (vollfarbig) =================

        /// <summary>
        /// Abenteurer ~1×1 Welteinheit (Pivot Mitte). M9-Stil: 64 px/Unit (höhere Pixeldichte
        /// bei gleicher Welt-Größe), runde knubbelige Formen, Cel-Shading (Licht oben-links),
        /// Rim-Light, grungy Körnung und dicke Outline – Isaac/Brotato-Anmutung.
        /// </summary>
        public static Sprite Player() => Make("player", 64, 64, 64f, c =>
        {
            // ----- Beine: zwei klar getrennte Säulen mit Lücke (Outline füllt den Spalt),
            //       ragen deutlich unter dem Körper hervor -----
            c.Rect(23f, 4f, 30f, 21f, P.PantsMid);     // linkes Bein
            c.Rect(34f, 4f, 41f, 21f, P.PantsMid);     // rechtes Bein
            c.Rect(23f, 6f, 25f, 20f, P.PantsLight);   // Bein-Licht links
            c.Rect(39f, 6f, 41f, 20f, P.PantsShadow);  // Bein-Schatten rechts
            // Stiefel: abgesetzt (dunkler), nach vorn ragend, mit hellerer Sohle
            c.Rect(21f, 2f, 31f, 8f, P.BootMid);       // linker Stiefel (Fuß nach links/vorn)
            c.Rect(33f, 2f, 43f, 8f, P.BootMid);       // rechter Stiefel
            c.Rect(21f, 2f, 31f, 3f, P.BootLight);     // Sohle links
            c.Rect(33f, 2f, 43f, 3f, P.BootLight);     // Sohle rechts

            // ----- Arme + Hände (hinter dem Körper) -----
            c.Ellipse(15f, 31f, 4.5f, 8f, P.ShirtMid);
            c.Ellipse(49f, 31f, 4.5f, 8f, P.ShirtMid);
            c.Disc(13f, 24f, 3.6f, P.SkinMid);
            c.Disc(51f, 24f, 3.6f, P.SkinMid);

            // ----- Oberkörper (rundes Hemd): sitzt klar auf den Beinen (Unterrand ~y20) -----
            c.Ellipse(32f, 32f, 14f, 12f, P.ShirtMid);
            c.Rect(28f, 42f, 36f, 46f, P.SkinMid);     // Hals
            c.Disc(32f, 50f, 11f, P.SkinMid);          // großer runder Kopf

            // ----- Cel-Licht (oben-links) -----
            c.Ellipse(27f, 35f, 9f, 8f, P.ShirtLight);
            c.Disc(28f, 53f, 6.5f, P.SkinLight);

            // ----- Cel-Schatten (unten-rechts) -----
            c.Ellipse(39f, 27f, 8f, 7f, P.ShirtShadow);
            c.Disc(37f, 46f, 5.5f, P.SkinShadow);

            // ----- Gesicht: große Augen + Glanz -----
            c.Disc(29f, 51f, 2.2f, P.Outline);
            c.Disc(36f, 51f, 2.2f, P.Outline);
            c.Disc(29.6f, 51.7f, 0.8f, P.White);
            c.Disc(36.6f, 51.7f, 0.8f, P.White);

            // ----- Hut (Schlapphut) -----
            c.Ellipse(32f, 58f, 17f, 3.6f, P.HatMid);    // Krempe
            c.Ellipse(32f, 61f, 9f, 5.5f, P.HatMid);     // Krone
            c.Ellipse(32f, 59.5f, 9f, 1.4f, P.ShirtMid); // goldenes Hutband
            c.Ellipse(28f, 62f, 4.5f, 3.5f, P.HatLight); // Kronen-Licht
            c.ShadeRect(33f, 55f, 50f, 60f, P.HatShadow, 0.5f); // Krempen-Schatten rechts

            // ----- Stil-Finish -----
            c.Grain(8f, 2f, 56f, 63f, new Color(0f, 0f, 0f), new Color(1f, 1f, 1f), 0.05f, 7);
            c.RimLight(new Color(1f, 0.97f, 0.85f), 1); // zarte Sonnen-Lichtkante oben
            c.Outline(P.Outline, 2);                     // dicke Kontur
        });

        /// <summary>Schatz (goldene Edelstein-Raute). M9-Stil: 56px @56 (gleiche Welt-Größe),
        /// facettiertes Cel-Shading (obere Hälfte hell, untere dunkel), Glanzpunkt, dicke Outline.</summary>
        public static Sprite Treasure() => Make("treasure", 56, 56, 56f, c =>
        {
            var top = new Vector2(28f, 50f);
            var bottom = new Vector2(28f, 6f);
            var left = new Vector2(6f, 30f);
            var right = new Vector2(50f, 30f);
            var center = new Vector2(28f, 30f);
            // Grundraute
            c.Triangle(top, right, bottom, P.Gold);
            c.Triangle(top, bottom, left, P.Gold);
            // untere Facetten dunkler (Cel-Schatten)
            c.Triangle(left, center, bottom, P.GoldDark);
            c.Triangle(right, center, bottom, P.GoldDark);
            // obere Facetten heller (Cel-Licht)
            c.Triangle(top, center, left, P.GoldShine);
            c.Triangle(top, center, right, P.GoldHi);
            // Tafel-Glanz
            c.Disc(20f, 40f, 3f, P.White);
            c.Outline(P.Outline, 2);
        });

        /// <summary>Extra-Leben (rosa Herz mit weißem Ring + Gold-Outline). M9-Stil: 64px @64
        /// (gleiche Welt-Größe), Cel-Licht/-Schatten, Glanzpunkt; Ring clippt nicht.</summary>
        public static Sprite Heart() => Make("heart", 64, 64, 64f, c =>
        {
            c.Disc(22f, 40f, 13f, P.Heart);
            c.Disc(42f, 40f, 13f, P.Heart);
            c.Triangle(new Vector2(8f, 40f), new Vector2(56f, 40f), new Vector2(32f, 8f), P.Heart);
            // Cel-Schatten unten-rechts, Cel-Licht oben-links
            c.ShadeRect(33f, 8f, 58f, 40f, new Color(0.80f, 0.28f, 0.48f), 0.32f);
            c.Disc(20f, 44f, 6f, P.HeartLight);
            c.Disc(18f, 46f, 3f, P.White); // Glanzpunkt
            // weißer Ring + Gold-Außenlinie
            c.Outline(P.White, 3);
            c.Outline(P.Gold, 2);
        });

        /// <summary>
        /// Bodenkachel: Gras-Oberkante + Erde. M9-Stil: 64px @64, Cel-Schichten. Bewusst nur
        /// HORIZONTALE Bänder + Körnung (keine vertikalen Features, keine seitlichen Outlines),
        /// damit sie sich beim Strecken (localScale.x) ohne Streifen verhält – die Körnung wird
        /// zu Erdschicht-Schlieren.
        /// </summary>
        public static Sprite GroundTile() => Make("ground", 64, 64, 64f, c =>
        {
            // Erde (unten) – Cel-Schichten
            c.Rect(0f, 0f, 63f, 47f, P.DirtMid);
            c.Rect(0f, 0f, 63f, 8f, P.DirtShadow);   // dunkle Basis
            c.Rect(0f, 26f, 63f, 34f, P.DirtHi);     // helle Erdschicht
            c.Rect(0f, 41f, 63f, 45f, P.DirtShadow); // dunkles Band
            c.Grain(0f, 2f, 63f, 46f, P.DirtShadow, P.DirtHi, 0.08f, 11);
            // Übergang Erde -> Gras
            c.Rect(0f, 47f, 63f, 50f, P.GrassShadow);
            // Gras (oben) – Cel
            c.Rect(0f, 50f, 63f, 63f, P.GrassMid);
            c.Rect(0f, 56f, 63f, 60f, P.GrassHi);    // helles Gras-Band
            c.Grain(0f, 50f, 63f, 62f, P.GrassShadow, P.GrassHi, 0.07f, 12);
            c.Rect(0f, 62f, 63f, 63f, P.GrassHi);    // heller Saum an der begehbaren Oberkante
            c.Rect(0f, 0f, 63f, 1f, P.Outline);      // dunkle Unterkante
        });

        /// <summary>
        /// Fels/Wand-Kachel (Untergrund, in BEIDE Richtungen streckbar). Daher nur körnige
        /// Textur ohne geformte Features (sonst Verzerrung) – dunkler als die Oberflächen-Erde.
        /// </summary>
        public static Sprite RockTile() => Make("rock", 64, 64, 64f, c =>
        {
            c.Rect(0f, 0f, 63f, 63f, P.DirtShadow);
            c.Grain(0f, 0f, 63f, 63f, P.Outline, P.DirtMid, 0.12f, 31);
            c.Grain(0f, 0f, 63f, 63f, P.DirtShadow, P.DirtHi, 0.06f, 37);
        });

        /// <summary>Anzahl der Krabbel-Frames des Skorpions.</summary>
        public const int ScorpionFrameCount = 4;

        /// <summary>
        /// Skorpion (zeigt nach rechts; <c>Scorpion</c> spiegelt per localScale.x). M9-Stil:
        /// 80×48 @ 48 px/Unit (verdoppelte Auflösung, exakt gleiche Welt-Größe 1.667×1),
        /// runde Segmente, Cel-Shading, dicke Outline. <paramref name="frame"/> animiert
        /// Beine/Schwanz/Scheren → echtes Krabbeln.
        /// </summary>
        public static Sprite Scorpion(int frame, int total) =>
            Make("scorpion_" + frame, 80, 48, 48f, c => DrawScorpion(c, frame, total));

        /// <summary>Rückwärtskompatibler Einzel-Frame.</summary>
        public static Sprite Scorpion() => Scorpion(0, ScorpionFrameCount);

        /// <summary>Alle Krabbel-Frames als Array (für den SpriteFrameAnimator).</summary>
        public static Sprite[] ScorpionFrames()
        {
            var arr = new Sprite[ScorpionFrameCount];
            for (int i = 0; i < ScorpionFrameCount; i++)
                arr[i] = Scorpion(i, ScorpionFrameCount);
            return arr;
        }

        private static void DrawScorpion(PixelCanvas c, int frame, int total)
        {
            float phase = (total > 0 ? (float)frame / total : 0f) * Mathf.PI * 2f;
            float legSwing = Mathf.Sin(phase) * 3f;            // Beine vor/zurück
            float tailLift = Mathf.Cos(phase) * 2.5f;          // Schwanz/Stachel auf-ab
            float clawOpen = (Mathf.Sin(phase) * 0.5f + 0.5f) * 3f;

            // Beine: 4 Paare mit Knick, deutlich unter dem Körper hervor (dunkel, dick).
            for (int i = 0; i < 4; i++)
            {
                float bx = 26f + i * 6f;
                float sw = (i % 2 == 0) ? legSwing : -legSwing;
                var knee = new Vector2(bx + sw * 0.6f, 9f);
                c.Line(new Vector2(bx, 16f), knee, 2.8f, P.ScorpShadow);          // Oberschenkel
                c.Line(knee, new Vector2(bx + sw, 2f), 2.4f, P.ScorpShadow);      // Unterschenkel zum Boden
            }

            // Körper: straffe segmentierte Reihe (hinten schmal -> vorn breiter).
            c.Ellipse(24f, 20f, 6f, 6.5f, P.ScorpMid);
            c.Ellipse(31f, 20f, 7f, 7.5f, P.ScorpMid);
            c.Ellipse(39f, 20f, 8f, 8.5f, P.ScorpMid);
            c.Ellipse(48f, 20f, 9f, 8f, P.ScorpMid);   // Kopf/Panzer vorn
            // Cel-Licht (oben-links) + Schatten (unten)
            c.Ellipse(33f, 24f, 11f, 4f, P.ScorpLight);
            c.ShadeRect(18f, 11f, 57f, 17f, P.ScorpShadow, 0.4f);
            for (int sx = 27; sx <= 44; sx += 8)
                c.Line(new Vector2(sx, 13f), new Vector2(sx, 27f), 1.4f, P.ScorpShadow);

            // Arme + Scheren: über dünne Arme klar vom Körper abgesetzt, mit Klauenspalt.
            c.Line(new Vector2(55f, 22f), new Vector2(64f, 27f + clawOpen), 2.4f, P.ScorpMid);
            c.Line(new Vector2(55f, 18f), new Vector2(64f, 13f - clawOpen), 2.4f, P.ScorpMid);
            // obere Schere
            c.Ellipse(67f, 27f + clawOpen, 5.5f, 3.4f, P.ScorpMid);
            c.Triangle(new Vector2(70f, 27f + clawOpen), new Vector2(75f, 29.5f + clawOpen),
                new Vector2(75f, 24.5f + clawOpen), P.ScorpLight);
            // untere Schere
            c.Ellipse(67f, 13f - clawOpen, 5.5f, 3.4f, P.ScorpMid);
            c.Triangle(new Vector2(70f, 13f - clawOpen), new Vector2(75f, 15.5f - clawOpen),
                new Vector2(75f, 10.5f - clawOpen), P.ScorpLight);

            // Schwanz hinten links, nach oben gebogen + roter Stachel.
            c.Disc(20f, 24f, 4.5f, P.ScorpMid);
            c.Disc(15f, 30f + tailLift, 4f, P.ScorpMid);
            c.Disc(13f, 36f + tailLift, 3.5f, P.ScorpMid);
            c.Disc(16f, 42f + tailLift, 3f, P.ScorpLight);
            c.Triangle(new Vector2(14f, 44f + tailLift), new Vector2(19f, 44f + tailLift),
                new Vector2(16.5f, 48f + tailLift), P.Danger);

            // Augen am Kopf
            c.Disc(50f, 22f, 1.6f, P.Outline);
            c.Disc(50f, 18f, 1.6f, P.Outline);

            c.Grain(14f, 2f, 74f, 30f, P.ScorpShadow, P.ScorpLight, 0.04f, 21 + frame);
            c.Outline(P.Outline, 2);
        }

        /// <summary>Anzahl der Schlängel-Frames der Schlange.</summary>
        public const int SnakeFrameCount = 4;

        /// <summary>
        /// Schlange (liegendes S; Kopf rechts mit rotem Auge + gespaltener Zunge). M9-Stil:
        /// 96×48 @ 48 px/Unit (verdoppelte Auflösung, gleiche Welt-Größe 2×1), Cel-Shading,
        /// dicke Outline. <paramref name="frame"/> lässt die S-Welle wandern (Schlängeln).
        /// </summary>
        public static Sprite Snake(int frame, int total) =>
            Make("snake_" + frame, 96, 48, 48f, c => DrawSnake(c, frame, total));

        /// <summary>Rückwärtskompatibler Einzel-Frame.</summary>
        public static Sprite Snake() => Snake(0, SnakeFrameCount);

        /// <summary>Alle Schlängel-Frames als Array (für den SpriteFrameAnimator).</summary>
        public static Sprite[] SnakeFrames()
        {
            var arr = new Sprite[SnakeFrameCount];
            for (int i = 0; i < SnakeFrameCount; i++)
                arr[i] = Snake(i, SnakeFrameCount);
            return arr;
        }

        private static void DrawSnake(PixelCanvas c, int frame, int total)
        {
            float shift = (total > 0 ? (float)frame / total : 0f) * Mathf.PI * 2f;

            float Wave(float x) => 24f + Mathf.Sin((x - 8f) / 74f * Mathf.PI * 2.4f - shift) * 9f;

            // Körper-Grundkette
            for (float x = 8f; x <= 82f; x += 1.5f)
                c.Disc(x, Wave(x), 7.5f, P.SnakeMid);
            // Cel-Licht (nach oben versetzte, dünnere Kette)
            for (float x = 8f; x <= 82f; x += 1.5f)
                c.Disc(x, Wave(x) + 2.6f, 4f, P.SnakeLight);
            // dunkle Rückenflecken
            for (float x = 12f; x <= 78f; x += 8f)
                c.Disc(x, Wave(x), 2.6f, P.SnakeShadow);

            // Kopf rechts (größer) + Cel
            float hy = Wave(82f);
            c.Ellipse(86f, hy, 8f, 6.5f, P.SnakeMid);
            c.Disc(84f, hy + 2f, 4f, P.SnakeLight);
            // Auge (rot) + gespaltene Zunge
            c.Disc(88f, hy + 1.5f, 1.9f, P.Danger);
            c.Line(new Vector2(93f, hy), new Vector2(96f, hy + 2f), 1.3f, P.Danger);
            c.Line(new Vector2(93f, hy), new Vector2(96f, hy - 2f), 1.3f, P.Danger);

            c.Outline(P.Outline, 2);
        }

        /// <summary>Anzahl der Flügelschlag-Frames der Fledermaus.</summary>
        public const int BatFrameCount = 4;

        /// <summary>
        /// Fledermaus (dunkle Silhouette, rote Augen). M9-Stil: 64×40 @ 44 px/Unit
        /// (verdoppelte Auflösung, exakt gleiche Welt-Größe ~1.45×0.91), Cel-Shading,
        /// dicke Outline. <paramref name="frame"/> animiert den Flügelschlag.
        /// </summary>
        public static Sprite Bat(int frame, int total) =>
            Make("bat_" + frame, 64, 40, 44f, c => DrawBat(c, frame, total));

        /// <summary>Rückwärtskompatibler Einzel-Frame.</summary>
        public static Sprite Bat() => Bat(0, BatFrameCount);

        /// <summary>Alle Flügelschlag-Frames als Array (für den SpriteFrameAnimator).</summary>
        public static Sprite[] BatFrames()
        {
            var arr = new Sprite[BatFrameCount];
            for (int i = 0; i < BatFrameCount; i++)
                arr[i] = Bat(i, BatFrameCount);
            return arr;
        }

        private static void DrawBat(PixelCanvas c, int frame, int total)
        {
            float phase = (total > 0 ? (float)frame / total : 0f) * Mathf.PI * 2f;
            float flap = Mathf.Sin(phase);     // +1 Flügel oben, -1 unten
            float tipY = 22f + flap * 11f;     // äußere Flügelspitze
            float midY = 18f + flap * 5f;      // mittlere Membrankante

            // Körper (rund) + Cel-Shading
            c.Ellipse(32f, 15f, 5.5f, 7.5f, P.BatMid);
            c.Disc(30f, 18f, 3.5f, P.BatLight);
            c.ShadeRect(33f, 8f, 39f, 22f, P.BatShadow, 0.4f);

            // Ohren
            c.Triangle(new Vector2(28f, 20f), new Vector2(31f, 21f), new Vector2(28.5f, 26f), P.BatMid);
            c.Triangle(new Vector2(36f, 20f), new Vector2(33f, 21f), new Vector2(35.5f, 26f), P.BatMid);

            // Linker Flügel (Membran als Fächer von der Schulter; Spitze schlägt auf/ab)
            c.Triangle(new Vector2(28f, 17f), new Vector2(3f, tipY), new Vector2(7f, midY - 4f), P.BatMid);
            c.Triangle(new Vector2(28f, 17f), new Vector2(7f, midY - 4f), new Vector2(20f, midY), P.BatMid);
            c.Triangle(new Vector2(28f, 17f), new Vector2(20f, midY), new Vector2(28f, 12f), P.BatMid);
            // Rechter Flügel (um x=32 gespiegelt)
            c.Triangle(new Vector2(36f, 17f), new Vector2(61f, tipY), new Vector2(57f, midY - 4f), P.BatMid);
            c.Triangle(new Vector2(36f, 17f), new Vector2(57f, midY - 4f), new Vector2(44f, midY), P.BatMid);
            c.Triangle(new Vector2(36f, 17f), new Vector2(44f, midY), new Vector2(36f, 12f), P.BatMid);
            // Cel-Licht auf der linken oberen Membran
            c.Triangle(new Vector2(28f, 17f), new Vector2(10f, tipY - 1f), new Vector2(18f, midY - 1f), P.BatLight);

            // Augen (rot)
            c.Disc(30f, 16f, 1.7f, P.Danger);
            c.Disc(34f, 16f, 1.7f, P.Danger);

            c.Grain(4f, 6f, 60f, 30f, P.BatShadow, P.BatLight, 0.035f, 31 + frame);
            c.Outline(P.Outline, 2);
        }

        /// <summary>
        /// Krokodil-Körper (zeigt nach rechts; Kopf rechts). M9-Stil: 128×56 @ 56 px/Unit
        /// (verdoppelte Auflösung, gleiche Welt-Größe ~2.29×1), Cel-Shading (heller Bauch,
        /// dunkler Rücken-Schatten), Rückenzacken, dicke Outline.
        /// </summary>
        public static Sprite CrocodileBody() => Make("croc_body", 128, 56, 56f, c =>
        {
            // Grundkörper (Rumpf + Kopf-Ellipse + Schnauze)
            c.Rect(14f, 14f, 110f, 34f, P.CrocMid);
            c.Ellipse(106f, 24f, 17f, 12f, P.CrocMid);
            c.Rect(118f, 20f, 127f, 29f, P.CrocMid);     // Schnauze
            // Schwanz links (spitz)
            c.Triangle(new Vector2(14f, 16f), new Vector2(14f, 32f), new Vector2(1f, 24f), P.CrocMid);

            // Cel: heller Bauch unten, helles Rückenband oben, Schatten unten-rechts
            c.Rect(16f, 14f, 118f, 19f, P.CrocBelly);
            c.Rect(20f, 30f, 96f, 34f, P.CrocLight);
            c.ShadeRect(64f, 14f, 124f, 23f, P.CrocShadow, 0.32f);

            // Rückenzacken (oben entlang des Rückens)
            for (float x = 18f; x < 100f; x += 12f)
                c.Triangle(new Vector2(x, 33f), new Vector2(x + 8f, 33f), new Vector2(x + 4f, 43f), P.CrocLight);

            // Kurze Beine unten
            c.Rect(30f, 6f, 42f, 15f, P.CrocShadow);
            c.Rect(82f, 6f, 94f, 15f, P.CrocShadow);

            // Augenhöcker + rotes Auge, Nasenloch
            c.Disc(104f, 37f, 5f, P.CrocMid);
            c.Disc(104f, 38f, 2.3f, P.Danger);
            c.Disc(125f, 27f, 1.6f, P.CrocShadow);

            c.Grain(6f, 8f, 122f, 40f, P.CrocShadow, P.CrocLight, 0.04f, 41);
            c.Outline(P.Outline, 2);
        });

        /// <summary>
        /// Krokodil-Maul (rote Höhle + weiße Zähne); nur in der Tötungsphase sichtbar.
        /// M9-Stil: 48×48 @ 56 px/Unit (gleiche Welt-Größe ~0.857²), dicke Outline.
        /// </summary>
        public static Sprite CrocodileMouth() => Make("croc_mouth", 48, 48, 56f, c =>
        {
            // Offene Maulhöhle (rot, keilförmig)
            c.Triangle(new Vector2(4f, 24f), new Vector2(45f, 41f), new Vector2(45f, 24f), P.MawRed);
            c.Triangle(new Vector2(4f, 24f), new Vector2(45f, 24f), new Vector2(45f, 7f), P.MawRed);
            // dunkler Rachen hinten
            c.Disc(11f, 24f, 6f, new Color(0.40f, 0.06f, 0.08f));
            // Zähne oben (nach unten) + unten (nach oben)
            for (int i = 0; i < 6; i++)
            {
                float x = 11f + i * 5.5f;
                c.Triangle(new Vector2(x, 30f), new Vector2(x + 4f, 30f), new Vector2(x + 2f, 24f), P.Teeth);
                c.Triangle(new Vector2(x, 18f), new Vector2(x + 4f, 18f), new Vector2(x + 2f, 24f), P.Teeth);
            }
            c.Outline(P.Outline, 2);
        });

        /// <summary>Anzahl der lodernden Flammen-Frames für die Loop-Animation.</summary>
        public const int FlameFrameCount = 6;

        /// <summary>
        /// Ein lodernder Flammen-Frame (~1×2 Welt, 64 px/Unit). Die Frames variieren in
        /// Höhe, seitlichem Züngeln und Funken über <paramref name="frame"/>; zusammen
        /// ergeben sie eine echte Loop-Animation (statt nur Y-Skalierung). Heißer Kern
        /// (fast weiß) → orange → roter Rand, Glut-Basis am Boden.
        /// </summary>
        public static Sprite Flame(int frame, int total) =>
            Make("flame_" + frame, 64, 128, 64f, c => DrawFlame(c, frame, total));

        /// <summary>Rückwärtskompatibler Einzel-Frame (z. B. statische Verwendung).</summary>
        public static Sprite Flame() => Flame(0, FlameFrameCount);

        /// <summary>Alle lodernden Flammen-Frames als Array (für den SpriteFrameAnimator).</summary>
        public static Sprite[] FlameFrames()
        {
            var arr = new Sprite[FlameFrameCount];
            for (int i = 0; i < FlameFrameCount; i++)
                arr[i] = Flame(i, FlameFrameCount);
            return arr;
        }

        /// <summary>Glut-Frame (Aus-Phase): niedrige, dunkelrot glühende Kohlen am Boden.</summary>
        public static Sprite FlameEmber() => Make("flame_ember", 64, 128, 64f, c =>
        {
            c.Ellipse(32, 16, 16f, 7f, P.Ember);
            c.Ellipse(32, 15, 12f, 5f, P.FireDeep);
            c.RadialGradient(27, 16, 5f, P.EmberGlow, P.Ember);
            c.RadialGradient(38, 15, 4f, P.EmberGlow, P.Ember);
            c.Disc(32, 21, 3f, P.FireOuter); // letztes Züngeln
            c.Grain(16, 10, 48, 26, P.FireDeep, P.EmberGlow, 0.12f, 99);
        });

        private static void DrawFlame(PixelCanvas c, int frame, int total)
        {
            float phase = (total > 0 ? (float)frame / total : 0f) * Mathf.PI * 2f;
            const float bx = 32f;                       // Basis-Mitte
            float sway = Mathf.Sin(phase) * 5f;          // seitliches Züngeln
            float tipY = 100f + Mathf.Cos(phase) * 14f;  // züngelnde Höhe (86..114)
            float tipX = bx + sway;

            // Glut-Basis (immer vorhanden, sitzt am Boden)
            c.Ellipse(bx, 16f, 16f, 8f, P.FireDeep);
            c.Ellipse(bx, 14f, 12f, 6f, P.FireOuter);

            // Äußere Flamme (rot): breiter Tropfen Basis -> Spitze
            c.Triangle(new Vector2(bx - 16f, 18f), new Vector2(bx + 16f, 18f), new Vector2(tipX, tipY), P.FireOuter);
            c.Ellipse(bx, 28f, 16f, 15f, P.FireOuter);

            // Mittlere Flamme (orange)
            float midTip = Mathf.Lerp(20f, tipY, 0.78f);
            c.Triangle(new Vector2(bx - 11f, 18f), new Vector2(bx + 11f, 18f),
                new Vector2(bx + sway * 0.6f, midTip), P.FireMid);
            c.Ellipse(bx, 26f, 11f, 12f, P.FireMid);

            // Heißer Kern (gelb-weiß) mit radialem Glühen
            c.RadialGradient(bx, 27f, 9f, P.FireCore, P.FireMid);
            float coreTip = Mathf.Lerp(22f, tipY, 0.5f);
            c.Triangle(new Vector2(bx - 5f, 20f), new Vector2(bx + 5f, 20f),
                new Vector2(bx + sway * 0.3f, coreTip), P.FireCore);

            // Funken/abgelöste Zungen oben (frame-abhängig)
            float spark = 1f - (frame % 3) / 3f;
            c.Disc(tipX + 3f, tipY + 6f, 1.5f + 2f * spark, P.FireMid);
            c.Disc(bx - 8f - sway, tipY * 0.7f, 2f, P.FireOuter);

            // grungy Kanten-Körnung (Isaac-Anmutung)
            c.Grain(bx - 18f, 16f, bx + 18f, tipY, P.FireDeep, P.FireCore, 0.05f, 13 + frame);
        }

        /// <summary>Teer-Oberfläche (~1×0.8; in X gestreckt). M9-Stil: 64×52 @64 (gleiche
        /// Welt-Größe). Wie der Boden nur horizontale Bänder + organische Blasen, KEINE
        /// seitliche Outline (wird gestreckt). Dunkel, mit hellem Oberflächen-Saum.</summary>
        public static Sprite TarSurface() => Make("tar", 64, 52, 64f, c =>
        {
            c.Rect(0f, 0f, 63f, 51f, P.Tar);
            c.Rect(0f, 42f, 63f, 51f, P.TarTop);            // helleres oberes Band
            // organische Blasen (beim Strecken zu breiten Blasen -> ok)
            c.Disc(16f, 32f, 7f, new Color(0.20f, 0.15f, 0.10f));
            c.Disc(45f, 26f, 9f, new Color(0.20f, 0.15f, 0.10f));
            c.Disc(14f, 36f, 2f, P.TarSheen);               // Glanz
            c.Disc(43f, 31f, 2.5f, P.TarSheen);
            c.Grain(0f, 14f, 63f, 50f, P.Tar, P.TarSheen, 0.05f, 13);
            c.Rect(0f, 50f, 63f, 51f, P.TarSheen);          // heller Oberflächen-Saum
        });

        /// <summary>Rollender Baumstamm (Stirnholz mit Jahresringen) ~1×1. M9-Stil: 80px @80
        /// (gleiche Welt-Größe), Cel-Ringe + radiale Maserung (macht den Spin sichtbar), Outline.</summary>
        public static Sprite Log() => Make("log", 80, 80, 80f, c =>
        {
            c.Disc(40f, 40f, 36f, P.WoodMid);
            c.Disc(40f, 40f, 27f, P.WoodHi);
            c.Disc(40f, 40f, 19f, P.WoodMid);
            c.Disc(40f, 40f, 11f, P.WoodHi);
            c.Disc(40f, 40f, 5f, P.WoodShadow);
            // Cel-Schatten unten-rechts (Volumen)
            c.ShadeRect(40f, 4f, 76f, 40f, P.WoodShadow, 0.22f);
            // radiale Maserung -> sichtbare Rotation
            c.Line(new Vector2(40f, 40f), new Vector2(40f, 76f), 2.4f, P.WoodShadow);
            c.Line(new Vector2(40f, 40f), new Vector2(72f, 56f), 2.4f, P.WoodShadow);
            c.Line(new Vector2(40f, 40f), new Vector2(56f, 12f), 2.4f, P.WoodShadow);
            c.Outline(P.Outline, 2);
        });

        /// <summary>Levelziel: Stein-Tempeltor mit goldener Glyphe. M9-Stil: 96×128 @64
        /// (gleiche Welt-Größe 1.5×2), Cel-Shading (Licht links, Schatten rechts), Fugen,
        /// leuchtende Glyphe, dicke Outline.</summary>
        public static Sprite ExitTotem() => Make("exit_totem", 96, 128, 64f, c =>
        {
            // Stein-Torbogen
            c.Disc(48f, 98f, 42f, P.StoneShadow);          // Bogen-Dom (dunkel)
            c.Rect(8f, 4f, 88f, 98f, P.StoneMid);
            c.Disc(48f, 98f, 36f, P.StoneMid);
            // Cel-Licht (links) + Schatten (rechts)
            c.Rect(8f, 4f, 30f, 98f, P.StoneHi);
            c.ShadeRect(58f, 4f, 88f, 100f, P.StoneShadow, 0.32f);
            // Durchgang (dunkel)
            c.Rect(32f, 4f, 64f, 90f, new Color(0.08f, 0.06f, 0.05f));
            c.Disc(48f, 90f, 16f, new Color(0.08f, 0.06f, 0.05f));
            // leuchtende goldene Glyphe (Doppel-Dreieck)
            c.Triangle(new Vector2(48f, 74f), new Vector2(60f, 58f), new Vector2(36f, 58f), P.Gold);
            c.Triangle(new Vector2(48f, 42f), new Vector2(60f, 58f), new Vector2(36f, 58f), P.GoldHi);
            c.Disc(48f, 58f, 3f, P.White);
            // Stein-Fugen (horizontal)
            c.Rect(8f, 46f, 88f, 48f, P.StoneShadow);
            c.Rect(8f, 70f, 88f, 72f, P.StoneShadow);
            c.Grain(8f, 4f, 88f, 98f, P.StoneShadow, P.StoneHi, 0.05f, 41);
            c.Outline(P.Outline, 2);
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

        /// <summary>Weiße runde Sonnen-/Mondscheibe mit weichem mehrstufigem Halo (wird getönt).
        /// M9-Stil: 64px @64 (gleiche Welt-Größe), Bilinear für glatte Kanten.</summary>
        public static Sprite Disc() => Make("disc", 64, 64, 64f, c =>
        {
            c.Disc(32f, 32f, 30f, new Color(1f, 1f, 1f, 0.16f)); // äußerer Halo
            c.Disc(32f, 32f, 24f, new Color(1f, 1f, 1f, 0.38f)); // mittlerer Halo
            c.Disc(32f, 32f, 18f, Color.white);                  // Kern
        }, FilterMode.Bilinear);

        /// <summary>Weiße runde Hügel-/Kronen-Silhouette (wird je Ebene getönt + stark skaliert).
        /// M9-Stil: 128×96 @32 (gleiche Welt-Basis 4×3), rundere knubbelige Form, Bilinear für
        /// glatte Kanten bei Skalierung. Reine Form (Tönung) – keine Outline.</summary>
        public static Sprite Blob() => Make("blob", 128, 96, 32f, c =>
        {
            c.Rect(0f, 0f, 127f, 34f, Color.white);  // flache Basis
            c.Disc(22f, 32f, 24f, Color.white);
            c.Disc(48f, 40f, 36f, Color.white);
            c.Disc(80f, 46f, 42f, Color.white);
            c.Disc(108f, 32f, 26f, Color.white);
        }, FilterMode.Bilinear);

        /// <summary>Weiße Baum-Silhouette (Stamm + rundliche Krone), wird getönt.
        /// M9-Stil: 96×160 @32 (gleiche Welt-Größe 3×5), Bilinear.</summary>
        public static Sprite Tree() => Make("tree", 96, 160, 32f, c =>
        {
            c.Rect(42f, 0f, 54f, 90f, Color.white);   // Stamm
            c.Disc(48f, 118f, 40f, Color.white);       // Hauptkrone
            c.Disc(24f, 102f, 26f, Color.white);
            c.Disc(72f, 102f, 26f, Color.white);
            c.Disc(48f, 142f, 28f, Color.white);
        }, FilterMode.Bilinear);

        /// <summary>Weißes Blatt-Dreieck (Vordergrund-Rahmen), wird dunkel getönt.</summary>
        public static Sprite Leaf() => Make("leaf", 48, 48, 16f, c =>
        {
            c.Triangle(new Vector2(0, 24), new Vector2(48, 40), new Vector2(40, 4), Color.white);
            c.Triangle(new Vector2(0, 24), new Vector2(40, 4), new Vector2(20, 2), Color.white);
        });
    }
}
