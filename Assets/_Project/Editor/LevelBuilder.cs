using System.IO;
using Pitfall.Collectibles;
using Pitfall.Core;
using Pitfall.Hazards;
using Pitfall.Player;
using Pitfall.Visual;
using Pitfall.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Datengetriebener Level-Generator: verkettet wiederverwendbare
    /// Section-Archetypen entlang eines X-Cursors zu einem zusammenhängenden,
    /// garantiert begehbaren Level. Geometrie hält die Sprung-Grenzen ein
    /// (Stufe ≤2.4u, Lücke ≤3.8u, Lianen-Pit ≤10u, Untergrund-Oberkante y=−9).
    /// Alle Akteure/Boden nutzen <see cref="PlaceholderArt"/>-Sprites (Direkt-
    /// Zuweisung -> überlebt SaveScene), Werttyp-Felder via SerializedObject.
    /// Optik/Audio/HUD/Kamera setzt <see cref="Finish"/>.
    /// </summary>
    internal sealed class LevelBuilder
    {
        public readonly int Level;
        public readonly VisualSetup.Theme Theme;

        private readonly int _groundLayer;
        private readonly Sprite _square;
        private readonly PlayerMovementConfig _config;
        private readonly Transform _terrain;
        private readonly Transform _hazards;
        private readonly Transform _pickups;

        /// <summary>Rechte Kante des bisher gebauten Bodens (nächste Section beginnt hier).</summary>
        public float Cursor;
        private float _minX, _maxX;

        private const float SurfaceTop = 0f;        // Boden-Oberkante (Spieler-Ruhe ~0.5)
        private const float TunnelTop = -9f;         // Untergrund-Oberkante
        private const float TunnelBottomY = -8.5f;   // Ruhehöhe im Tunnel

        public LevelBuilder(int level)
        {
            Level = level;
            Theme = VisualSetup.ThemeFor(level);
            _groundLayer = M1SceneSetup.EnsureLayer("Ground");
            _square = M1SceneSetup.GetOrCreateSquareSprite();
            _config = M1SceneSetup.GetOrCreateConfig();
            _terrain = new GameObject("Level").transform;
            _hazards = new GameObject("Hazards").transform;
            _pickups = new GameObject("Pickups").transform;
            Cursor = 0f;
            _minX = 0f;
            _maxX = 0f;
        }

        // ============ Geometrie-Bausteine ============

        private void Track(float fromX, float toX)
        {
            _minX = Mathf.Min(_minX, fromX);
            _maxX = Mathf.Max(_maxX, toX);
        }

        /// <summary>Boden-Segment mit Oberkante <paramref name="top"/> (Standard 0).</summary>
        private void Floor(float fromX, float toX, float top = SurfaceTop)
        {
            float w = toX - fromX;
            if (w <= 0f) return;
            M1SceneSetup.CreatePlatform(_terrain, _square, _groundLayer, $"Floor_{Mathf.RoundToInt(fromX)}",
                new Vector2((fromX + toX) * 0.5f, top - 1f), new Vector2(w, 2f));
            Track(fromX, toX);
        }

        private void Platform(float centerX, float top, float width, float thickness = 0.6f)
        {
            M1SceneSetup.CreatePlatform(_terrain, _square, _groundLayer, $"Plat_{Mathf.RoundToInt(centerX)}_{Mathf.RoundToInt(top)}",
                new Vector2(centerX, top - thickness * 0.5f), new Vector2(width, thickness));
            Track(centerX - width * 0.5f, centerX + width * 0.5f);
        }

        private void Block(float centerX, float centerY, float width, float height, string name)
        {
            // Untergrund/Wände: Fels-Sprite (kein Gras unter der Erde).
            M1SceneSetup.CreatePlatform(_terrain, _square, _groundLayer, name,
                new Vector2(centerX, centerY), new Vector2(width, height), PlaceholderArt.RockTile());
        }

        // ============ Akteure (themengerecht) ============

        private SpriteRenderer NewSprite(Transform parent, string name, Vector2 pos, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;     // direkte Asset-Zuweisung -> überlebt SaveScene
            sr.color = Color.white;
            sr.sortingOrder = order;
            return sr;
        }

        private void Scorpion(float x, float minX, float maxX, float y = 0.5f)
        {
            var sr = NewSprite(_hazards, "Scorpion", new Vector2(x, y), PlaceholderArt.Scorpion(), 6);
            var rb = sr.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.3f, 0.6f);
            // Krabbel-Frame-Animation (läuft parallel zum Scuttle/Facing des Scorpion-Skripts).
            var anim = sr.gameObject.AddComponent<Pitfall.Visual.SpriteFrameAnimator>();
            anim.EditorConfigure(PlaceholderArt.ScorpionFrames(), null, 8f, ping: false, unscaled: false, autoPlay: true);
            var s = sr.gameObject.AddComponent<Pitfall.Hazards.Scorpion>();
            var so = new SerializedObject(s);
            so.FindProperty("speed").floatValue = 2.5f + Level * 0.2f;
            so.FindProperty("minX").floatValue = minX;
            so.FindProperty("maxX").floatValue = maxX;
            so.FindProperty("startDirection").intValue = -1;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Snake(float x)
        {
            var sr = NewSprite(_hazards, "Snake", new Vector2(x, 0.5f), PlaceholderArt.Snake(), 5);
            var rb = sr.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.6f, 0.6f);
            // Schlängel-Frame-Animation (läuft parallel zum Sway des Snake-Skripts).
            var anim = sr.gameObject.AddComponent<Pitfall.Visual.SpriteFrameAnimator>();
            anim.EditorConfigure(PlaceholderArt.SnakeFrames(), null, 5f, ping: false, unscaled: false, autoPlay: true);
            var s = sr.gameObject.AddComponent<Pitfall.Hazards.Snake>();
            var so = new SerializedObject(s);
            so.FindProperty("swayDegrees").floatValue = 10f;
            so.FindProperty("swaySpeed").floatValue = 3f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void RollingLog(float x, float minX, float maxX, float speed)
        {
            var go = NewSprite(_hazards, "RollingLog", new Vector2(x, 0.5f), PlaceholderArt.Log(), 5).gameObject;
            go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            var log = go.AddComponent<Pitfall.Hazards.RollingLog>();
            var so = new SerializedObject(log);
            so.FindProperty("speed").floatValue = speed;
            so.FindProperty("minX").floatValue = minX;
            so.FindProperty("maxX").floatValue = maxX;
            so.FindProperty("spinDegreesPerSecond").floatValue = 360f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Fire(float x, float activeDur, float inactiveDur)
        {
            var go = new GameObject("Fire");
            go.transform.SetParent(_hazards);
            go.transform.position = new Vector2(x, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(0.9f, 2f);

            var flame = NewSprite(go.transform, "Flame", new Vector2(x, 1f), PlaceholderArt.Flame(), 5);
            flame.transform.localScale = Vector3.one; // Sprite ist bereits 1x2

            // Frame-Animator: lodernde Frames als Loop, Glut als Ruhe-Sprite. Die Sprite-
            // Arrays sind Asset-Referenzen -> per direkter Feldzuweisung (EditorConfigure)
            // setzen, da SerializedObject-Asset-Refs den Batch-Mode-SaveScene nicht überleben.
            var anim = flame.gameObject.AddComponent<Pitfall.Visual.SpriteFrameAnimator>();
            anim.EditorConfigure(PlaceholderArt.FlameFrames(), PlaceholderArt.FlameEmber(),
                12f, ping: false, unscaled: false, autoPlay: false);

            var fire = go.AddComponent<Pitfall.Hazards.Fire>();
            var so = new SerializedObject(fire);
            so.FindProperty("activeDuration").floatValue = activeDur;
            so.FindProperty("inactiveDuration").floatValue = inactiveDur;
            so.FindProperty("startActive").boolValue = false;
            so.FindProperty("flame").objectReferenceValue = flame;        // Szenen-Ref ist ok
            so.FindProperty("flameAnimator").objectReferenceValue = anim; // Szenen-Ref ist ok
            so.FindProperty("activeColor").colorValue = Color.white;             // voller Flammen-Sprite
            so.FindProperty("emberColor").colorValue = new Color(0.45f, 0.18f, 0.08f);
            so.ApplyModifiedPropertiesWithoutUndo();

            VisualSetup.AddPointLight("FireGlow", new Vector2(x, 1.3f),
                new Color(1f, 0.55f, 0.18f), 1.4f, 3.2f, VisualSetup.LightFx.Flicker);
        }

        private void TarPit(float x, float minWidth, float maxWidth, float cycleSpeed)
        {
            var go = new GameObject("TarPit");
            go.transform.SetParent(_hazards);
            go.transform.position = new Vector2(x, 0.3f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(maxWidth, 0.8f);

            var surf = NewSprite(go.transform, "Surface", new Vector2(x, 0.3f), PlaceholderArt.TarSurface(), 4);
            surf.transform.localScale = new Vector3(maxWidth, 1f, 1f);

            var tar = go.AddComponent<Pitfall.Hazards.TarPit>();
            var so = new SerializedObject(tar);
            so.FindProperty("minWidth").floatValue = minWidth;
            so.FindProperty("maxWidth").floatValue = maxWidth;
            so.FindProperty("cycleSpeed").floatValue = cycleSpeed;
            so.FindProperty("surface").objectReferenceValue = surf;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Crocodile(float x, float activeDur, float inactiveDur)
        {
            // Y so gewählt, dass der gezeichnete Krokodil-Bauch auf dem Boden (y=0)
            // aufsitzt (CrocodileBody hat ~0.2u leere Zeilen unten) – kein Schweben.
            var body = NewSprite(_hazards, "Crocodile", new Vector2(x, 0.35f), PlaceholderArt.CrocodileBody(), 5);
            var go = body.gameObject;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(2.0f, 0.9f); col.offset = new Vector2(0f, 0.1f);

            var mouth = NewSprite(go.transform, "Mouth", new Vector2(x + 0.85f, 0.4f), PlaceholderArt.CrocodileMouth(), 6);

            var croc = go.AddComponent<Pitfall.Hazards.Crocodile>();
            var so = new SerializedObject(croc);
            so.FindProperty("activeDuration").floatValue = activeDur;
            so.FindProperty("inactiveDuration").floatValue = inactiveDur;
            so.FindProperty("startActive").boolValue = false;
            so.FindProperty("mouth").objectReferenceValue = mouth;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Bat(float x, float minX, float maxX, float speed, float amp, float freq, float phase)
        {
            var sr = NewSprite(_hazards, "Bat", new Vector2(x, 3.2f), PlaceholderArt.Bat(), 7);
            var rb = sr.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            var col = sr.gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.0f, 0.6f);
            // Flügelschlag-Frame-Animation (Bat.cs spiegelt nur noch die Blickrichtung).
            var anim = sr.gameObject.AddComponent<Pitfall.Visual.SpriteFrameAnimator>();
            anim.EditorConfigure(PlaceholderArt.BatFrames(), null, 10f, ping: false, unscaled: false, autoPlay: true);
            var bat = sr.gameObject.AddComponent<Pitfall.Hazards.Bat>();
            var so = new SerializedObject(bat);
            so.FindProperty("speed").floatValue = speed;
            so.FindProperty("minX").floatValue = minX;
            so.FindProperty("maxX").floatValue = maxX;
            so.FindProperty("bobAmplitude").floatValue = amp;
            so.FindProperty("bobFrequency").floatValue = freq;
            so.FindProperty("startPhase").floatValue = phase;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private void Treasure(float x, float y, int points = 1000)
        {
            var sr = NewSprite(_pickups, "Treasure", new Vector2(x, y), PlaceholderArt.Treasure(), 8);
            var go = sr.gameObject;
            go.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            var t = go.AddComponent<Pitfall.Collectibles.Treasure>();
            var so = new SerializedObject(t);
            so.FindProperty("points").intValue = points;
            so.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<CollectibleBob>();
            AttachGlow(go.transform, new Color(1f, 0.66f, 0.20f), 0.9f, 2.2f);
        }

        private void ExtraLifeAt(float x, float y)
        {
            var sr = NewSprite(_pickups, "ExtraLife", new Vector2(x, y), PlaceholderArt.Heart(), 9);
            var go = sr.gameObject;
            go.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            go.AddComponent<ExtraLife>(); // lives=1 (Default)
            go.AddComponent<CollectibleBob>();
            go.AddComponent<Pulse>();
            AttachGlow(go.transform, new Color(1f, 0.44f, 0.64f), 1.1f, 2.6f);
        }

        private void AttachGlow(Transform parent, Color color, float intensity, float radius)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.3f;
            go.AddComponent<GlowPulse>();
        }

        // ============ Section-Archetypen ============

        /// <summary>Eröffnung: flacher Boden, Atempause.</summary>
        public void Intro(float length, int treasures = 1)
        {
            float x0 = Cursor;
            Floor(x0, x0 + length);
            for (int i = 0; i < treasures; i++)
                Treasure(x0 + length * (i + 1f) / (treasures + 1f), 1.1f);
            Cursor += length;
        }

        /// <summary>Sprung-Lücken über DeathZone; Schatz über der mittleren Lücke.</summary>
        public void GapHops(int count, float gapWidth, float segWidth = 3.5f, bool treasureOverGap = true)
        {
            gapWidth = Mathf.Min(gapWidth, 3.6f);
            float x = Cursor;
            for (int i = 0; i < count; i++)
            {
                Floor(x, x + segWidth);
                if (treasureOverGap && i == count / 2)
                    Treasure(x + segWidth + gapWidth * 0.5f, 2.2f);
                x += segWidth + gapWidth;
            }
            Floor(x, x + segWidth); // Landeplattform
            Cursor = x + segWidth;
        }

        /// <summary>Skorpion-Patrouille (+ optional ortsfeste Schlange, Schatz darüber).</summary>
        public void Patrol(float length, int scorpions, bool snake = false)
        {
            float x0 = Cursor;
            Floor(x0, x0 + length);
            for (int i = 0; i < scorpions; i++)
            {
                float seg = length / (scorpions + 1f);
                float cx = x0 + seg * (i + 1f);
                Scorpion(cx, cx - seg * 0.45f, cx + seg * 0.45f);
            }
            if (snake)
            {
                float sx = x0 + length * 0.5f;
                Snake(sx);
                Treasure(sx, 2.4f);
            }
            Cursor += length;
        }

        /// <summary>Korridor mit entgegenkommenden Baumstämmen.</summary>
        public void Logs(float length, int logs, float speed)
        {
            float x0 = Cursor;
            Floor(x0, x0 + length);
            for (int i = 0; i < logs; i++)
                RollingLog(x0 + length * (i + 0.5f) / logs, x0 + 0.5f, x0 + length - 0.5f, speed);
            Cursor += length;
        }

        /// <summary>Lianen-Pit (DeathZone unten); Schwingen hinüber, Bonus-Schatz mittig.</summary>
        public void Vines(float pitWidth, int vineCount, bool treasureMid = true)
        {
            pitWidth = Mathf.Min(pitWidth, 10f);
            const float pivotY = 6.5f;
            const float vineLen = 5.5f;
            float x0 = Cursor; // Kante des Anlaufbodens
            // Pit [x0, x0+pitWidth] bleibt offen (DeathZone fängt Sturz).
            float firstVx = x0 + pitWidth * 1f / (vineCount + 1f);
            for (int i = 0; i < vineCount; i++)
            {
                float vx = x0 + pitWidth * (i + 1f) / (vineCount + 1f);
                M3SceneSetup.CreateVine($"Vine_{Mathf.RoundToInt(vx)}", vx, pivotY, vineLen, 3f);
            }
            // Schatz auf der ECHTEN Hängehöhe (pivot - Länge) und unter einer Liane,
            // damit der Spieler ihn beim Schwingen am Bogen-Tiefpunkt mitnimmt –
            // bzw. per Klettern am Seil erreicht. (Vorher schwebte er unerreichbar mittig.)
            if (treasureMid)
                Treasure(firstVx, pivotY - vineLen + 0.5f);
            Floor(x0 + pitWidth, x0 + pitWidth + 4f); // Landeplattform
            Cursor = x0 + pitWidth + 4f;
        }

        /// <summary>Getaktete Feuer (+ optional Krokodil) mit sicheren Standflächen dazwischen.</summary>
        public void Rhythm(int count, float activeDur, float inactiveDur, bool includeCroc = false)
        {
            float spacing = 3.2f;
            float length = spacing * (count + 1) + 2f;
            float x0 = Cursor;
            Floor(x0, x0 + length);
            for (int i = 0; i < count; i++)
            {
                float fx = x0 + spacing * (i + 1);
                if (includeCroc && i % 2 == 1)
                    Crocodile(fx, activeDur, inactiveDur + 0.3f);
                else
                    Fire(fx, activeDur, inactiveDur);
            }
            Cursor += length;
        }

        /// <summary>Teergrube (pulsierend, schmal überspringbar) gefolgt von einem Krokodil.</summary>
        public void TarCroc(float activeDur, float inactiveDur, float tarMin = 2.5f, float tarMax = 5f)
        {
            float x0 = Cursor;
            float length = 16f;
            Floor(x0, x0 + length);
            TarPit(x0 + 4f, tarMin, tarMax, 1.2f);
            Crocodile(x0 + 11f, activeDur, inactiveDur);
            Cursor += length;
        }

        /// <summary>Offener Lauf mit Lücken; Fledermäuse kreuzen die Sprungbögen.</summary>
        public void Flyers(float length, int bats, float batSpeed, float batAmp, float batFreq, int gaps = 1)
        {
            float x0 = Cursor;
            // Boden mit gleichmäßigen, springbaren Lücken
            float seg = (length - gaps * 3.2f) / (gaps + 1);
            float x = x0;
            for (int i = 0; i <= gaps; i++)
            {
                Floor(x, x + seg);
                x += seg + (i < gaps ? 3.2f : 0f);
            }
            for (int i = 0; i < bats; i++)
            {
                float bx = x0 + length * (i + 0.5f) / bats;
                Bat(bx, x0 + 1f, x0 + length - 1f, batSpeed, batAmp, batFreq, i * 1.7f);
            }
            Cursor = x;
        }

        /// <summary>
        /// PFLICHT-Verzweigung: über einen tödlichen Pit. OBEN per Lianen,
        /// UNTEN per Leiter → Tunnel (Skorpion + Bonus) → Leiter zurück hoch.
        /// Beide münden in dieselbe Anschlussplattform.
        /// </summary>
        public void Branch(float pitWidth, int vineCount, bool tunnelGuard = true, int bonusPoints = 2000)
        {
            pitWidth = Mathf.Clamp(pitWidth, 6f, 10f);
            float x0 = Cursor;            // rechte Kante des Anlaufbodens
            float x1 = x0 + pitWidth;     // Beginn der Anschlussplattform

            // OBEN: Lianen über den offenen Pit.
            for (int i = 0; i < vineCount; i++)
            {
                float vx = x0 + pitWidth * (i + 1f) / (vineCount + 1f);
                M3SceneSetup.CreateVine($"BranchVine_{Mathf.RoundToInt(vx)}", vx, 6.5f, 5.5f, 3f);
            }

            // UNTEN: Tunnel unter dem Pit. Boden [x0-2, x1+2]; Wände an den Enden,
            // 2u außerhalb der Leitern (x0/x1), damit diese frei bleiben.
            Block((x0 + x1) * 0.5f, TunnelTop - 1f, pitWidth + 4f, 2f, "Tunnel_Floor"); // Oberkante -9
            Block(x0 - 2f, -5f, 1f, 8.5f, "Tunnel_Wall_L");
            Block(x1 + 2f, -5f, 1f, 8.5f, "Tunnel_Wall_R");
            M4SceneSetup.CreateLadder(_square, x0, 0.5f, TunnelBottomY);   // hinab
            M4SceneSetup.CreateLadder(_square, x1, 0.5f, TunnelBottomY);   // hinauf
            if (tunnelGuard)
                Scorpion((x0 + x1) * 0.5f, x0, x1, TunnelBottomY); // im Tunnel, nicht an der Oberfläche
            Treasure((x0 + x1) * 0.5f, TunnelTop + 1f, bonusPoints); // Bonus für den Umweg
            VisualSetup.AddPointLight("TunnelFill", new Vector2((x0 + x1) * 0.5f, -7f),
                new Color(0.37f, 0.82f, 1f), 0.8f, 9f);
            Track(x0 - 2f, x1 + 2f);

            // Anschlussplattform.
            Floor(x1, x1 + 6f);
            Cursor = x1 + 6f;
        }

        /// <summary>
        /// LANGER Ober-/Untergrund-Abschnitt mit echter Routenwahl über die ganze
        /// Strecke: OBEN die durchgehende Oberfläche (schneller, aber mit Hindernis-
        /// Gauntlet), UNTEN ein paralleler, unterirdischer Tunnel (sicherer Umweg mit
        /// Schätzen, leicht bewacht). Ein-/Ausstieg über Leitern an kleinen Löchern
        /// am Anfang/Ende; beide Routen münden in dieselbe Anschlussplattform.
        /// </summary>
        public void OverUnder(float length, int bonusTreasures = 2, bool extraLife = false)
        {
            length = Mathf.Clamp(length, 18f, 60f);
            float x0 = Cursor;
            float x1 = x0 + length;
            float downX = x0 + 4f;       // Einstiegsschacht (mit Anlauf)
            float upX = x1 - 4f;         // Ausstiegsschacht
            const float hole = 0.9f;     // halbe Lochbreite (~1.8u Loch, überspringbar)

            // OBERFLÄCHE: durchgehender Boden mit zwei kleinen Schacht-Löchern.
            Floor(x0, downX - hole);
            Floor(downX + hole, upX - hole);
            Floor(upX + hole, x1);

            // Oberflächen-Hindernisse (der „direkte, riskante" Weg).
            int hz = Mathf.Max(1, Mathf.RoundToInt(length / 14f));
            for (int i = 0; i < hz; i++)
            {
                float hx = Mathf.Lerp(downX + 2f, upX - 2f, (i + 0.5f) / hz);
                if (i % 2 == 0) Scorpion(hx, hx - 2.5f, hx + 2.5f);
                else Fire(hx, 1.0f, 1.5f);
            }

            // UNTERGRUND: paralleler Tunnel (der „belohnende" Umweg).
            Block((x0 + x1) * 0.5f, TunnelTop - 1f, length, 2f, "OU_Tunnel_Floor"); // Oberkante -9
            M4SceneSetup.CreateLadder(_square, downX, 0.5f, TunnelBottomY);
            M4SceneSetup.CreateLadder(_square, upX, 0.5f, TunnelBottomY);
            int t = Mathf.Max(2, bonusTreasures);
            for (int i = 0; i < t; i++)
                Treasure(Mathf.Lerp(downX + 1.5f, upX - 1.5f, (i + 0.5f) / t), TunnelTop + 1f, 1500);
            Scorpion((x0 + x1) * 0.5f, downX + 0.5f, upX - 0.5f, TunnelBottomY);
            if (extraLife)
                ExtraLifeAt(upX - 1.5f, TunnelTop + 1.2f);
            VisualSetup.AddPointLight("OU_TunnelFill", new Vector2((x0 + x1) * 0.5f, -7f),
                new Color(0.40f, 0.78f, 1f), 0.7f, length * 0.6f + 6f);
            Track(x0, x1);

            Cursor = x1;
        }

        /// <summary>
        /// Extra-Leben-Tresor: optionaler Aufstieg über versetzte Plattformen am
        /// Sprunglimit zu einem Herz, bewacht (Fledermäuse/Skorpion). Der Hauptboden
        /// läuft darunter durch – kein Soft-Lock, ein Fehlsprung kostet nur Zeit.
        /// </summary>
        public void Vault(int steps, int guardBats, bool guardScorpion)
        {
            float length = 4f + steps * 3f + 4f;
            float x0 = Cursor;
            Floor(x0, x0 + length);
            if (guardScorpion)
                Scorpion(x0 + length * 0.5f, x0 + 1f, x0 + length - 1f);

            // Aufstiegs-Plattformen (Stufe 2.2u, am Sprunglimit) zum Herz.
            float px = x0 + 4f;
            float py = SurfaceTop;
            for (int i = 0; i < steps; i++)
            {
                py += 2.2f;
                Platform(px, py, 1.8f);
                px += 2.6f;
            }
            ExtraLifeAt(px - 1.3f, py + 1.4f);
            for (int i = 0; i < guardBats; i++)
                Bat(x0 + 4f + i * 3f, x0 + 3f, x0 + length - 1f, 3.2f + Level * 0.15f, 1.4f, 4.5f, i * 1.7f);

            Cursor += length;
        }

        /// <summary>Kurzer Auslauf zum Levelziel-Totem.</summary>
        public void Final(float length)
        {
            float x0 = Cursor;
            Floor(x0, x0 + length);
            Treasure(x0 + length * 0.45f, 1.1f);
            float ex = x0 + length - 1.5f;
            CreateExit(ex);
            Cursor += length;
        }

        private void CreateExit(float x)
        {
            var sr = NewSprite(_terrain, "LevelExit", new Vector2(x, 1f), PlaceholderArt.ExitTotem(), 3);
            var go = sr.gameObject;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true; col.size = new Vector2(1.2f, 2f);
            go.AddComponent<LevelExit>();
            VisualSetup.AddPointLight("ExitGlow", new Vector2(x, 1.6f),
                new Color(0.95f, 0.76f, 0.20f), 1.3f, 4f, VisualSetup.LightFx.Pulse);
        }

        // ============ Abschluss ============

        public void Finish(string scenePath, float timer)
        {
            M1SceneSetup.CreateCameraRig(out CinemachineCamera vcam);

            GameObject player = M1SceneSetup.CreatePlayer(_square, _config, _groundLayer);
            var spawn = new GameObject("SpawnPoint");
            spawn.transform.position = new Vector3(3f, 1.5f, 0f);
            player.transform.position = spawn.transform.position;
            vcam.Follow = player.transform;

            CreateDeathZone();

            GameManager gm = M5SceneSetup.CreateGameManager(player, spawn.transform,
                startingTime: timer, haltOnEnd: true);

            if (Level >= SceneNavigator.LevelCount)
                M5SceneSetup.CreateHud(gm, winShowNext: false, winShowRestart: false, winLabel: "DURCHGESPIELT!");
            else
                M5SceneSetup.CreateHud(gm, winShowNext: true, winShowRestart: false, winLabel: "LEVEL GESCHAFFT!");

            // Beleuchtung (lit-Material + Global-Light) VOR dem Hintergrund.
            VisualSetup.ApplyLighting(Theme);
            VisualSetup.CreateParallaxBackground(Theme, _minX - 8f, _maxX + 8f);

            AudioSetup.CreateAudioManager(player, gm);

            // Konfetti-Effekt fürs Levelende (vom GameManager bei Win ausgelöst).
            new GameObject("Confetti").AddComponent<Confetti>();

            Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), scenePath);
            M1SceneSetup.AddSceneToBuildSettings(scenePath);
            AssetDatabase.SaveAssets();
        }

        private void CreateDeathZone()
        {
            var go = new GameObject("DeathZone");
            float cx = (_minX + _maxX) * 0.5f;
            float w = (_maxX - _minX) + 80f;
            go.transform.position = new Vector3(cx, -20f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(w, 4f);
            go.AddComponent<DeathZone>();
        }
    }
}
