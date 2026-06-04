using UnityEngine;

namespace Pitfall.World
{
    /// <summary>
    /// Liane in der Szene. Der Aufhängepunkt ist die eigene Transform-Position
    /// (oben); ein als Trigger markierter Collider entlang des Seils ist die
    /// Greifzone. Während der Spieler schwingt, wird das Seil über
    /// <see cref="SetRopeTip"/> getrieben; nach dem Loslassen schwingt es mit
    /// einer eigenen Pendel-Simulation gedämpft aus. Gezeichnet wird ein
    /// leicht gebogenes Seil über einen <see cref="LineRenderer"/>.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(LineRenderer))]
    public class Vine : MonoBehaviour, IVine
    {
        [SerializeField] private float length = 5.5f;

        [Header("Freischwingen (nach dem Loslassen)")]
        [Tooltip("Effektive Gravitation des leeren Seils.")]
        [SerializeField] private float restGravity = 16f;
        [Tooltip("Dämpfung des frei schwingenden Seils.")]
        [SerializeField] private float restDamping = 1.2f;
        [Range(20f, 175f)]
        [SerializeField] private float maxSwingAngle = 85f;

        [Header("Optik")]
        [SerializeField] private int segments = 16;
        [SerializeField] private float ropeWidth = 0.12f;
        [Tooltip("Stärke der Biegung beim Schwingen (0 = gerade).")]
        [SerializeField] private float bendFactor = 0.18f;
        [SerializeField] private Color ropeColor = new Color(0.42f, 0.52f, 0.24f);

        private LineRenderer _line;
        private float _angle;            // rad, 0 = senkrecht nach unten
        private float _angularVelocity;  // rad/s (nur im Freischwingen)
        private bool _driven;            // true, solange der Spieler schwingt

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
            _line.textureMode = LineTextureMode.Stretch;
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

            float max = maxSwingAngle * Mathf.Deg2Rad;
            if (_angle > max) { _angle = max; if (_angularVelocity > 0f) _angularVelocity = 0f; }
            else if (_angle < -max) { _angle = -max; if (_angularVelocity < 0f) _angularVelocity = 0f; }
        }

        private void LateUpdate()
        {
            Redraw();
        }

        public void SetRopeTip(Vector2 worldTip)
        {
            _driven = true;
            Vector2 local = worldTip - (Vector2)transform.position;
            if (local.sqrMagnitude > 0.000001f)
                _angle = Mathf.Atan2(local.x, -local.y);
        }

        public void ReleaseRope(float angularVelocity)
        {
            _driven = false;
            _angularVelocity = angularVelocity;
        }

        /// <summary>Zeichnet das Seil als quadratische Bézier-Kurve vom Pivot zur Spitze; die Biegung wächst mit der Auslenkung.</summary>
        private void Redraw()
        {
            if (_line == null)
                return;

            Vector2 pivot = transform.position;
            var dir = new Vector2(Mathf.Sin(_angle), -Mathf.Cos(_angle)); // Einheitsrichtung zur Spitze
            Vector2 tip = pivot + dir * length;

            Vector2 perpendicular = new Vector2(-dir.y, dir.x);
            Vector2 mid = (pivot + tip) * 0.5f;
            Vector2 control = mid + perpendicular * (length * bendFactor * Mathf.Sin(_angle));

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
