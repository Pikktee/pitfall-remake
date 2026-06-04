using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Skorpion: patrouilliert auf dem Untergrund-Boden zwischen zwei Grenzen hin
    /// und her und kehrt an den Rändern um (anders als der durchlaufende
    /// <see cref="RollingLog"/>). Tötet den Spieler bei Kontakt (von
    /// <see cref="LethalHazard"/> geerbt). Kinematischer Rigidbody2D, damit
    /// Trigger-Kollisionen während der Bewegung sicher feuern.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Scorpion : LethalHazard
    {
        [Header("Bewegung")]
        [Tooltip("Geschwindigkeit in Einheiten/Sekunde.")]
        [SerializeField] private float speed = 2.5f;
        [Tooltip("Linke Umkehrgrenze.")]
        [SerializeField] private float minX = -6f;
        [Tooltip("Rechte Umkehrgrenze.")]
        [SerializeField] private float maxX = 6f;
        [Tooltip("Startrichtung: +1 nach rechts, -1 nach links.")]
        [SerializeField] private int startDirection = 1;

        private Rigidbody2D _body;
        private int _dir;
        private float _baseScaleX = 1f;
        private float _baseScaleY = 1f;

        protected override void Reset()
        {
            base.Reset();
            GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _dir = startDirection >= 0 ? 1 : -1;
            _baseScaleX = Mathf.Abs(transform.localScale.x);
            _baseScaleY = Mathf.Abs(transform.localScale.y);
            ApplyFacing();
        }

        private void FixedUpdate()
        {
            Vector2 pos = _body.position;
            pos.x += _dir * speed * Time.fixedDeltaTime;

            if (pos.x >= maxX) { pos.x = maxX; _dir = -1; ApplyFacing(); }
            else if (pos.x <= minX) { pos.x = minX; _dir = 1; ApplyFacing(); }

            _body.MovePosition(pos);
        }

        /// <summary>Krabbel-Animation: leichtes Auf-/Ab-Stauchen synchron zum Tempo (rein kosmetisch).</summary>
        private void Update()
        {
            float scuttle = 1f + Mathf.Sin(Time.time * (6f + speed * 1.5f)) * 0.10f;
            transform.localScale = new Vector3(_baseScaleX * _dir, _baseScaleY * scuttle, transform.localScale.z);
        }

        /// <summary>Spiegelt das Sprite in Laufrichtung (rein kosmetisch).</summary>
        private void ApplyFacing()
        {
            Vector3 scale = transform.localScale;
            scale.x = _baseScaleX * _dir;
            transform.localScale = scale;
        }
    }
}
