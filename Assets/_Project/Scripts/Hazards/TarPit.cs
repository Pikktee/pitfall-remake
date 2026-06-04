using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Teer-/Treibsandgrube: stets tödlich bei Kontakt (von <see cref="LethalHazard"/>
    /// geerbt). Die tödliche Breite pulsiert zwischen <c>minWidth</c> und
    /// <c>maxWidth</c> – nur wenn die Grube schmal ist, lässt sie sich überspringen.
    /// Wächst sie über einen stehenden Spieler, feuert der neue Trigger-Overlap.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class TarPit : LethalHazard
    {
        [Header("Pulsierende Breite")]
        [SerializeField] private float minWidth = 2f;
        [SerializeField] private float maxWidth = 6f;
        [Tooltip("Pulsgeschwindigkeit.")]
        [SerializeField] private float cycleSpeed = 1.2f;

        [Header("Optik")]
        [SerializeField] private SpriteRenderer surface;

        private BoxCollider2D _box;

        private void Awake()
        {
            _box = GetComponent<BoxCollider2D>();
            if (surface == null)
                surface = GetComponentInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            float t = (Mathf.Sin(Time.time * cycleSpeed) + 1f) * 0.5f;
            float width = Mathf.Lerp(minWidth, maxWidth, t);

            if (_box != null)
            {
                Vector2 size = _box.size;
                size.x = width;
                _box.size = size;
            }
            if (surface != null)
            {
                Vector3 s = surface.transform.localScale;
                s.x = width;
                surface.transform.localScale = s;
            }
        }
    }
}
