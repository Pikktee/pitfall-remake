using System.Collections.Generic;
using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Kleiner, eigenständiger Konfetti-Effekt für das Levelende. <see cref="Play"/>
    /// lässt einen Schwung bunter Schnipsel aus einem Ursprung aufsteigen und
    /// herabtaumeln. Läuft bewusst in <b>Echtzeit</b> (<c>unscaledDeltaTime</c>),
    /// damit es auch dann spielt, wenn die Runde bei Win eingefroren ist
    /// (<c>Time.timeScale == 0</c>). Erzeugt sein 2×2-Sprite selbst – keine Assets nötig.
    /// </summary>
    public class Confetti : MonoBehaviour
    {
        [SerializeField] private int count = 90;
        [SerializeField] private float gravity = 9f;
        [SerializeField] private float lifetime = 2.6f;
        [SerializeField] private float spread = 7f;

        private static readonly Color[] Palette =
        {
            new Color(1f, 0.85f, 0.2f),   // Gold
            new Color(1f, 0.42f, 0.42f),  // Rot
            new Color(0.45f, 0.85f, 1f),  // Hellblau
            new Color(0.55f, 1f, 0.55f),  // Grün
            new Color(1f, 0.6f, 0.85f),   // Rosa
            new Color(1f, 1f, 1f),        // Weiß
        };

        private struct Bit
        {
            public Transform t;
            public Vector2 vel;
            public float spin;
            public float age;
            public SpriteRenderer sr;
            public Color color;
        }

        private readonly List<Bit> _bits = new();
        private static Sprite _sprite;
        private bool _running;

        private static Sprite ChipSprite()
        {
            if (_sprite != null)
                return _sprite;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var w = new Color32(255, 255, 255, 255);
            tex.SetPixels32(new[] { w, w, w, w });
            tex.Apply();
            _sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);
            return _sprite;
        }

        /// <summary>Lässt einen Konfetti-Schwung aus <paramref name="origin"/> aufsteigen.</summary>
        public void Play(Vector3 origin)
        {
            ChipSprite();
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("Chip");
                go.transform.SetParent(transform, false);
                go.transform.position = origin + new Vector3((Frac(i, 1) - 0.5f) * 0.8f, (Frac(i, 2) - 0.5f) * 0.4f, 0f);
                float s = 0.10f + Frac(i, 5) * 0.12f;
                go.transform.localScale = new Vector3(s, s * 0.6f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _sprite;
                Color col = Palette[i % Palette.Length];
                sr.color = col;
                sr.sortingOrder = 60;

                float ang = (Frac(i, 3) * 2f - 1f) * 0.9f + Mathf.PI * 0.5f; // überwiegend nach oben
                float speed = spread * (0.5f + Frac(i, 4));
                _bits.Add(new Bit
                {
                    t = go.transform,
                    sr = sr,
                    color = col,
                    vel = new Vector2(Mathf.Cos(ang) * speed * 0.7f, Mathf.Sin(ang) * speed),
                    spin = (Frac(i, 7) * 2f - 1f) * 540f,
                    age = 0f,
                });
            }
            _running = true;
        }

        private void Update()
        {
            if (!_running)
                return;
            float dt = Time.unscaledDeltaTime;
            bool anyAlive = false;
            for (int i = 0; i < _bits.Count; i++)
            {
                Bit b = _bits[i];
                if (b.t == null)
                    continue;
                b.age += dt;
                if (b.age >= lifetime)
                {
                    if (b.t != null) b.t.gameObject.SetActive(false);
                    _bits[i] = b;
                    continue;
                }
                anyAlive = true;
                b.vel.y -= gravity * dt;
                b.t.position += (Vector3)(b.vel * dt);
                b.t.Rotate(0f, 0f, b.spin * dt);
                // Flattern (Breite pulsiert) + Ausblenden zum Ende.
                float flutter = 0.5f + 0.5f * Mathf.Sin((b.age + i) * 12f);
                float fade = 1f - Mathf.Clamp01((b.age - (lifetime - 0.6f)) / 0.6f);
                Vector3 sc = b.t.localScale;
                b.t.localScale = new Vector3(Mathf.Abs(sc.x) * (0.4f + 0.6f * flutter), sc.y, 1f);
                Color c = b.color; c.a = fade;
                b.sr.color = c;
                _bits[i] = b;
            }
            if (!anyAlive)
                _running = false;
        }

        // Deterministischer Pseudo-Zufall (kein Math.Random im Editor/Build nötig, reproduzierbar).
        private static float Frac(int i, int salt)
        {
            float v = Mathf.Sin((i + 1) * 12.9898f + salt * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }
    }
}
