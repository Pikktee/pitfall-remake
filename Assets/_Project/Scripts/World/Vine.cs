using UnityEngine;

namespace Pitfall.World
{
    /// <summary>
    /// Liane in der Szene. Aufhängepunkt = eigene Transform-Position (oben); ein
    /// als Trigger markierter Collider entlang des Seils ist die Greifzone.
    /// Während der Spieler schwingt, folgt das Seil seinem (interpolierten)
    /// Transform; nach dem Loslassen schwingt es mit einer eigenen, gedämpften
    /// Pendel-Simulation aus. Gezeichnet wird ein leicht nachgezogenes (gebogenes)
    /// Seil über einen <see cref="LineRenderer"/>.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(LineRenderer))]
    public class Vine : MonoBehaviour, IVine
    {
        [SerializeField] private float length = 5.5f;

        [Header("Freischwingen (nach dem Loslassen)")]
        [SerializeField] private float restGravity = 16f;
        [SerializeField] private float restDamping = 1.2f;
        [Range(20f, 175f)]
        [SerializeField] private float maxSwingAngle = 85f;

        [Header("Optik")]
        [SerializeField] private int segments = 16;
        [SerializeField] private float ropeWidth = 0.12f;
        [Tooltip("Stärke des Nachziehens entgegen der Bewegung (0 = gerades Seil).")]
        [SerializeField] private float bendFactor = 0.08f;
        [SerializeField] private Color ropeColor = new Color(0.42f, 0.52f, 0.24f);

        private LineRenderer _line;
        private Transform _swinger;
        private bool _driven;
        private float _angle;            // rad, 0 = senkrecht nach unten
        private float _angularVelocity;  // rad/s
        private float _displayOmega;     // geglättet, nur für die Biegung

        public Vector2 PivotPosition => transform.position;
        public float Length => length;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            ConfigureLine();
            Redraw();
        }

        private void ConfigureLine()
        {
            _line.useWorldSpace = true;
            _line.positionCount = segments + 1;
            _line.startWidth = ropeWidth;
            _line.endWidth = ropeWidth;
            _line.numCapVertices = 2;
            _line.alignment = LineAlignment.View;
            _line.sortingOrder = 1;
            if (_line.sharedMaterial == null)
            {
                var shader = Shader.Find("Sprites/Default");
                if (shader != null)
                    _line.material = new Material(shader);
            }
            _line.startColor = ropeColor;
            _line.endColor = ropeColor;
        }

        private void FixedUpdate()
        {
            if (_driven)
                return;

            float dt = Time.fixedDeltaTime;
            float alpha = -(restGravity / length) * Mathf.Sin(_angle) - restDamping * _angularVelocity;
            _angularVelocity += alpha * dt;
            _angle += _angularVelocity * dt;
            ClampAngle();
            _displayOmega = _angularVelocity;
        }

        private void LateUpdate()
        {
            if (_driven && _swinger != null)
            {
                Vector2 local = (Vector2)_swinger.position - (Vector2)transform.position;
                if (local.sqrMagnitude > 1e-6f)
                {
                    float newAngle = Mathf.Atan2(local.x, -local.y);
                    float dt = Time.deltaTime;
                    if (dt > 1e-5f)
                    {
                        float estimate = (newAngle - _angle) / dt;
                        _displayOmega = Mathf.Lerp(_displayOmega, estimate, 0.4f);
                    }
                    _angle = newAngle;
                }
            }

            Redraw();
        }

        public void AttachSwinger(Transform swinger)
        {
            _swinger = swinger;
            _driven = true;
            _angularVelocity = 0f;
            _displayOmega = 0f;
        }

        public void ReleaseRope(float angularVelocity)
        {
            _driven = false;
            _swinger = null;
            _angularVelocity = angularVelocity;
            _displayOmega = angularVelocity;
        }

        private void ClampAngle()
        {
            float max = maxSwingAngle * Mathf.Deg2Rad;
            if (_angle > max) { _angle = max; if (_angularVelocity > 0f) _angularVelocity = 0f; }
            else if (_angle < -max) { _angle = -max; if (_angularVelocity < 0f) _angularVelocity = 0f; }
        }

        /// <summary>
        /// Zeichnet das Seil als quadratische Bézier-Kurve vom Pivot zur Spitze
        /// (im Schwung: zum Spieler). Der Kontrollpunkt zieht entgegen der Bewegung
        /// nach – das Seil „schleppt" hinter dem schwingenden Ende her.
        /// </summary>
        private void Redraw()
        {
            if (_line == null)
                return;

            Vector2 pivot = transform.position;
            var dir = new Vector2(Mathf.Sin(_angle), -Mathf.Cos(_angle)); // Einheitsrichtung zur Spitze
            Vector2 tip = (_driven && _swinger != null) ? (Vector2)_swinger.position : pivot + dir * length;

            Vector2 tangent = new Vector2(-dir.y, dir.x); // = Bewegungsrichtung bei ω > 0
            Vector2 mid = (pivot + tip) * 0.5f;
            float bow = Mathf.Clamp(bendFactor * _displayOmega, -0.3f, 0.3f) * length;
            Vector2 control = mid - tangent * bow; // entgegen der Bewegung -> Nachziehen

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float u = 1f - t;
                Vector2 point = u * u * pivot + 2f * u * t * control + t * t * tip;
                _line.SetPosition(i, new Vector3(point.x, point.y, 0f));
            }
        }
    }
}
