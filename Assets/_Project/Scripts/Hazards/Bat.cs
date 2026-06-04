using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Fledermaus: fliegt in einer Pendel-Patrouille horizontal hin und her und
    /// schwingt dabei vertikal auf und ab (Sinus). Tödlich bei Kontakt (geerbt von
    /// <see cref="LethalHazard"/>). Flattert kosmetisch mit den Flügeln (Y-Stauchung)
    /// und schaut in Flugrichtung. Kinematischer Rigidbody2D, damit
    /// Trigger-Kollisionen während der Bewegung sicher feuern.
    ///
    /// Bewegungs-/Höhenkurve liegt testbar in <see cref="BatPath"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class Bat : LethalHazard
    {
        [Header("Flug")]
        [Tooltip("Horizontale Patrouillen-Geschwindigkeit (Einheiten/Sekunde).")]
        [SerializeField] private float speed = 3f;
        [Tooltip("Linke Umkehrgrenze (Welt-X).")]
        [SerializeField] private float minX = -4f;
        [Tooltip("Rechte Umkehrgrenze (Welt-X).")]
        [SerializeField] private float maxX = 4f;
        [Tooltip("Vertikale Schwing-Amplitude (Einheiten).")]
        [SerializeField] private float bobAmplitude = 1.2f;
        [Tooltip("Vertikale Schwing-Frequenz (Radiant/Sekunde).")]
        [SerializeField] private float bobFrequency = 3.5f;
        [Tooltip("Start-Phasenversatz (Sekunden), damit mehrere Fledermäuse versetzt fliegen.")]
        [SerializeField] private float startPhase = 0f;

        [Header("Optik")]
        [Tooltip("Flügelschlag-Geschwindigkeit (Y-Stauchung).")]
        [SerializeField] private float flapSpeed = 14f;

        private Rigidbody2D _body;
        private float _t;
        private float _baseY;
        private float _lastX;
        private int _facing = 1;
        private Vector3 _baseScale;

        protected override void Reset()
        {
            base.Reset();
            GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
            _baseY = transform.position.y;
            _t = startPhase;
            _lastX = BatPath.Horizontal(_t, minX, maxX, speed);
            _baseScale = transform.localScale;
            _baseScale.x = Mathf.Abs(_baseScale.x);
            _baseScale.y = Mathf.Abs(_baseScale.y);
        }

        private void FixedUpdate()
        {
            _t += Time.fixedDeltaTime;
            float x = BatPath.Horizontal(_t, minX, maxX, speed);
            float y = BatPath.Vertical(_baseY, _t, bobAmplitude, bobFrequency);

            if (x > _lastX + 1e-4f) _facing = 1;
            else if (x < _lastX - 1e-4f) _facing = -1;
            _lastX = x;

            _body.MovePosition(new Vector2(x, y));
        }

        private void Update()
        {
            // Flügelschlag: Y leicht stauchen, X-Vorzeichen = Blickrichtung. Beide
            // Achsen unabhängig, daher kein Konflikt zwischen Flattern und Facing.
            float flap = 0.65f + 0.35f * Mathf.Abs(Mathf.Cos(Time.time * flapSpeed));
            transform.localScale = new Vector3(_baseScale.x * _facing, _baseScale.y * flap, _baseScale.z);
        }
    }
}
