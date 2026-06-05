using UnityEngine;

namespace Pitfall.EditorTools
{
    /// <summary>
    /// Kleine Pixel-Mal-API für die prozedurale Sprite-Erzeugung. Arbeitet auf
    /// einem <see cref="Color32"/>-Puffer mit Alpha-Blending (straight alpha,
    /// „over"). Koordinaten sind <b>y-up</b> (y=0 unten) – passt zur Unity-
    /// Texturzeile-0-unten-Konvention. Leicht kantengeglättet, damit die
    /// Platzhalter trotz niedriger Auflösung weich wirken.
    ///
    /// Bewusst simpel und deterministisch (kein Random) – die Sprites sind
    /// Platzhalter und werden später durch echte Art ersetzt.
    /// </summary>
    internal sealed class PixelCanvas
    {
        public readonly int W;
        public readonly int H;
        private readonly Color[] _px; // lineare RGBA, 0..1

        public PixelCanvas(int w, int h)
        {
            W = w;
            H = h;
            _px = new Color[w * h]; // (0,0,0,0) = transparent
        }

        public Color[] PixelsLinear => _px;

        public Color32[] ToColor32()
        {
            var outp = new Color32[_px.Length];
            for (int i = 0; i < _px.Length; i++)
            {
                Color c = _px[i];
                outp[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255));
            }
            return outp;
        }

        // ---- Grund-Operationen ----

        /// <summary>Setzt einen Pixel mit Deckung <paramref name="coverage"/> (Alpha-Blend „over").</summary>
        public void Blend(int x, int y, Color c, float coverage = 1f)
        {
            if (x < 0 || x >= W || y < 0 || y >= H)
                return;
            float a = c.a * Mathf.Clamp01(coverage);
            if (a <= 0f)
                return;

            int i = y * W + x;
            Color dst = _px[i];
            float outA = a + dst.a * (1f - a);
            if (outA <= 1e-6f)
            {
                _px[i] = new Color(0, 0, 0, 0);
                return;
            }
            float r = (c.r * a + dst.r * dst.a * (1f - a)) / outA;
            float g = (c.g * a + dst.g * dst.a * (1f - a)) / outA;
            float b = (c.b * a + dst.b * dst.a * (1f - a)) / outA;
            _px[i] = new Color(r, g, b, outA);
        }

        public Color GetAlphaSafe(int x, int y)
        {
            if (x < 0 || x >= W || y < 0 || y >= H)
                return new Color(0, 0, 0, 0);
            return _px[y * W + x];
        }

        // ---- Formen ----

        public void Rect(float x0, float y0, float x1, float y1, Color c)
        {
            int xa = Mathf.FloorToInt(Mathf.Min(x0, x1));
            int xb = Mathf.CeilToInt(Mathf.Max(x0, x1));
            int ya = Mathf.FloorToInt(Mathf.Min(y0, y1));
            int yb = Mathf.CeilToInt(Mathf.Max(y0, y1));
            for (int y = ya; y <= yb; y++)
                for (int x = xa; x <= xb; x++)
                    Blend(x, y, c);
        }

        /// <summary>Gefülltes Rechteck mit vertikalem Helligkeits-/Farb-Verlauf (oben→unten).</summary>
        public void RectVGradient(float x0, float y0, float x1, float y1, Color top, Color bottom)
        {
            int xa = Mathf.FloorToInt(Mathf.Min(x0, x1));
            int xb = Mathf.CeilToInt(Mathf.Max(x0, x1));
            int ya = Mathf.FloorToInt(Mathf.Min(y0, y1));
            int yb = Mathf.CeilToInt(Mathf.Max(y0, y1));
            float span = Mathf.Max(1, yb - ya);
            for (int y = ya; y <= yb; y++)
            {
                float t = 1f - (y - ya) / span; // y oben (groß) -> top
                Color c = Color.Lerp(bottom, top, t);
                for (int x = xa; x <= xb; x++)
                    Blend(x, y, c);
            }
        }

        public void Disc(float cx, float cy, float r, Color c)
        {
            Ellipse(cx, cy, r, r, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color c)
        {
            int xa = Mathf.FloorToInt(cx - rx - 1);
            int xb = Mathf.CeilToInt(cx + rx + 1);
            int ya = Mathf.FloorToInt(cy - ry - 1);
            int yb = Mathf.CeilToInt(cy + ry + 1);
            for (int y = ya; y <= yb; y++)
            {
                for (int x = xa; x <= xb; x++)
                {
                    float nx = (x - cx) / Mathf.Max(1e-4f, rx);
                    float ny = (y - cy) / Mathf.Max(1e-4f, ry);
                    float d = Mathf.Sqrt(nx * nx + ny * ny); // 1 = Rand
                    // weiche Kante ~1px
                    float edge = Mathf.Max(rx, ry);
                    float cov = Mathf.Clamp01((1f - d) * edge + 0.5f);
                    if (cov > 0f)
                        Blend(x, y, c, cov);
                }
            }
        }

        public void Triangle(Vector2 a, Vector2 b, Vector2 cc, Color col)
        {
            int xa = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, cc.x)));
            int xb = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, cc.x)));
            int ya = Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, cc.y)));
            int yb = Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, cc.y)));
            float area = Edge(a, b, cc);
            if (Mathf.Abs(area) < 1e-6f)
                return;
            for (int y = ya; y <= yb; y++)
            {
                for (int x = xa; x <= xb; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float w0 = Edge(b, cc, p) / area;
                    float w1 = Edge(cc, a, p) / area;
                    float w2 = Edge(a, b, p) / area;
                    if (w0 >= -0.01f && w1 >= -0.01f && w2 >= -0.01f)
                        Blend(x, y, col);
                }
            }
        }

        private static float Edge(Vector2 a, Vector2 b, Vector2 p)
            => (p.x - a.x) * (b.y - a.y) - (p.y - a.y) * (b.x - a.x);

        public void Line(Vector2 a, Vector2 b, float thickness, Color c)
        {
            float half = thickness * 0.5f;
            int xa = Mathf.FloorToInt(Mathf.Min(a.x, b.x) - half - 1);
            int xb = Mathf.CeilToInt(Mathf.Max(a.x, b.x) + half + 1);
            int ya = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - half - 1);
            int yb = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + half + 1);
            Vector2 ab = b - a;
            float len2 = Mathf.Max(1e-6f, ab.sqrMagnitude);
            for (int y = ya; y <= yb; y++)
            {
                for (int x = xa; x <= xb; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    Vector2 proj = a + t * ab;
                    float dist = Vector2.Distance(p, proj);
                    float cov = Mathf.Clamp01((half - dist) + 0.5f);
                    if (cov > 0f)
                        Blend(x, y, c, cov);
                }
            }
        }

        /// <summary>Streut deterministische „Speckle"-Punkte in einen Bereich (Textur/Variation).</summary>
        public void Speckle(float x0, float y0, float x1, float y1, Color c, float density, int seed)
        {
            int xa = Mathf.FloorToInt(Mathf.Min(x0, x1));
            int xb = Mathf.CeilToInt(Mathf.Max(x0, x1));
            int ya = Mathf.FloorToInt(Mathf.Min(y0, y1));
            int yb = Mathf.CeilToInt(Mathf.Max(y0, y1));
            for (int y = ya; y <= yb; y++)
                for (int x = xa; x <= xb; x++)
                    if (Hash01(x, y, seed) < density && GetAlphaSafe(x, y).a > 0.5f)
                        Blend(x, y, c, 0.5f);
        }

        /// <summary>Zeichnet eine dunkle Outline um alle deckenden Pixel (Lesbarkeit).</summary>
        public void Outline(Color color, int thickness = 1)
        {
            for (int pass = 0; pass < thickness; pass++)
            {
                // Maske der aktuell deckenden Pixel kopieren.
                var opaque = new bool[_px.Length];
                for (int i = 0; i < _px.Length; i++)
                    opaque[i] = _px[i].a > 0.3f;

                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        if (opaque[i])
                            continue;
                        bool nearOpaque =
                            Op(opaque, x - 1, y) || Op(opaque, x + 1, y) ||
                            Op(opaque, x, y - 1) || Op(opaque, x, y + 1);
                        if (nearOpaque)
                            _px[i] = color; // setzt Outline (überschreibt Transparenz)
                    }
                }
            }
        }

        private bool Op(bool[] mask, int x, int y)
        {
            if (x < 0 || x >= W || y < 0 || y >= H)
                return false;
            return mask[y * W + x];
        }

        // ---- Stil-Helfer (Isaac/Brotato-Look: Cel-Shading, Rim-Light, Körnung, Glüh) ----

        /// <summary>
        /// Radialer Farbverlauf (Mitte → Rand) mit weicher ~1px-Kante. Für Glüh-/Feuerkerne
        /// und runde Volumen-Akzente.
        /// </summary>
        public void RadialGradient(float cx, float cy, float r, Color inner, Color outer)
        {
            int xa = Mathf.FloorToInt(cx - r - 1);
            int xb = Mathf.CeilToInt(cx + r + 1);
            int ya = Mathf.FloorToInt(cy - r - 1);
            int yb = Mathf.CeilToInt(cy + r + 1);
            float rr = Mathf.Max(1e-4f, r);
            for (int y = ya; y <= yb; y++)
            {
                for (int x = xa; x <= xb; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / rr; // 0 = Mitte, 1 = Rand
                    if (d > 1f)
                        continue;
                    Color c = Color.Lerp(inner, outer, d);
                    float cov = Mathf.Clamp01((1f - d) * rr + 0.5f);
                    Blend(x, y, c, cov);
                }
            }
        }

        /// <summary>
        /// Zieht bereits <b>deckende</b> Pixel in einem Rechteck hart Richtung
        /// <paramref name="target"/> (Cel-Schatten- bzw. -Lichtzone). Transparente Pixel
        /// bleiben unberührt → harte Kante folgt der Form-Silhouette. <paramref name="strength"/>
        /// 0..1 = wie weit zum Zielton gezogen wird.
        /// </summary>
        public void ShadeRect(float x0, float y0, float x1, float y1, Color target, float strength)
        {
            int xa = Mathf.FloorToInt(Mathf.Min(x0, x1));
            int xb = Mathf.CeilToInt(Mathf.Max(x0, x1));
            int ya = Mathf.FloorToInt(Mathf.Min(y0, y1));
            int yb = Mathf.CeilToInt(Mathf.Max(y0, y1));
            float k = Mathf.Clamp01(strength);
            for (int y = Mathf.Max(0, ya); y <= Mathf.Min(H - 1, yb); y++)
            {
                for (int x = Mathf.Max(0, xa); x <= Mathf.Min(W - 1, xb); x++)
                {
                    int i = y * W + x;
                    Color dst = _px[i];
                    if (dst.a <= 0.5f)
                        continue; // nur deckende Pixel einfärben
                    _px[i] = new Color(
                        Mathf.Lerp(dst.r, target.r, k),
                        Mathf.Lerp(dst.g, target.g, k),
                        Mathf.Lerp(dst.b, target.b, k),
                        dst.a);
                }
            }
        }

        /// <summary>
        /// Färbt den/die oberste(n) deckenden Pixel jeder Spalte (Lichtkante oben) ein –
        /// heller Cel-Saum, Gegenstück zu <see cref="Outline"/>. <b>Vor</b> der Outline
        /// aufrufen, damit die dunkle Kontur darüber liegt.
        /// </summary>
        public void RimLight(Color color, int thickness = 1)
        {
            for (int x = 0; x < W; x++)
            {
                int painted = 0;
                for (int y = H - 1; y >= 0 && painted < thickness; y--)
                {
                    int i = y * W + x;
                    if (_px[i].a > 0.5f)
                    {
                        _px[i] = new Color(color.r, color.g, color.b, _px[i].a);
                        painted++;
                    }
                }
            }
        }

        /// <summary>
        /// Streut zwei Töne (dunkel/hell) deterministisch in bereits deckende Pixel –
        /// handgemalte „grungy" Textur (Isaac-Anmutung). Clippt auf Deckung.
        /// </summary>
        public void Grain(float x0, float y0, float x1, float y1, Color darkSpeck, Color lightSpeck,
            float density, int seed)
        {
            int xa = Mathf.FloorToInt(Mathf.Min(x0, x1));
            int xb = Mathf.CeilToInt(Mathf.Max(x0, x1));
            int ya = Mathf.FloorToInt(Mathf.Min(y0, y1));
            int yb = Mathf.CeilToInt(Mathf.Max(y0, y1));
            float half = Mathf.Clamp01(density) * 0.5f;
            for (int y = ya; y <= yb; y++)
                for (int x = xa; x <= xb; x++)
                {
                    if (GetAlphaSafe(x, y).a <= 0.5f)
                        continue;
                    float h = Hash01(x, y, seed);
                    if (h < half)
                        Blend(x, y, darkSpeck, 0.5f);
                    else if (h > 1f - half)
                        Blend(x, y, lightSpeck, 0.45f);
                }
        }

        public static float Hash01(int x, int y, int seed)
        {
            unchecked
            {
                int h = seed;
                h = h * 73856093 ^ x * 19349663 ^ y * 83492791;
                h &= 0x7fffffff;
                return (h % 100000) / 100000f;
            }
        }
    }
}
