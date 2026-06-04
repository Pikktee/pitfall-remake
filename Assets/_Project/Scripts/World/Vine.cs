using UnityEngine;

namespace Pitfall.World
{
    /// <summary>
    /// Liane in der Szene. Aufhängepunkt = eigene Transform-Position (oben); ein
    /// als Trigger markierter Collider entlang des Seils ist die Greifzone.
    ///
    /// Das sichtbare Seil ist eine <b>Verlet-Seilsimulation</b> (Punktkette mit
    /// Abstands-Constraints): oben am Pivot fixiert, beim Schwingen unten am
    /// Spieler. Das ergibt natürliches Durchhängen, dynamisches Nachziehen und
    /// einen Whip-Effekt; nach dem Loslassen schwingt die Kette unter Schwerkraft
    /// gedämpft aus. Rein visuell – die Spielphysik macht das analytische Pendel.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(LineRenderer))]
    public class Vine : MonoBehaviour, IVine
    {
        [SerializeField] private float length = 5.5f;

        [Header("Seil-Simulation (Verlet)")]
        [Tooltip("Anzahl der Seil-Knoten (mehr = glatter, weicher).")]
        [SerializeField] private int nodeCount = 14;
        [Tooltip("Constraint-Iterationen pro Schritt (mehr = straffer/weniger dehnbar).")]
        [SerializeField] private int constraintIterations = 40;
        [Tooltip("Schwerkraft des Seils (Optik).")]
        [SerializeField] private float ropeGravity = 22f;
        [Range(0f, 0.2f)]
        [Tooltip("Geschwindigkeitsverlust pro Schritt (Dämpfung des Ausschwingens).")]
        [SerializeField] private float ropeDamping = 0.006f;
        [Range(1f, 1.3f)]
        [Tooltip("Etwas Überlänge sorgt für sichtbares Durchhängen/Krümmung (1.0 = straff).")]
        [SerializeField] private float slack = 1.02f;

        [Header("Optik")]
        [SerializeField] private float ropeWidth = 0.1f;
        [SerializeField] private Color ropeColor = new Color(0.42f, 0.52f, 0.24f);

        private LineRenderer _line;
        private Transform _swinger;
        private bool _driven;
        private Vector2[] _pos;
        private Vector2[] _prev;
        private float _segment;

        public Vector2 PivotPosition => transform.position;
        public float Length => length;

        private void Awake()
        {
            _line = GetComponent<LineRenderer>();
            InitRope();
            ConfigureLine();
            Draw();
        }

        private void InitRope()
        {
            nodeCount = Mathf.Max(2, nodeCount);
            _pos = new Vector2[nodeCount];
            _prev = new Vector2[nodeCount];
            _segment = length * slack / (nodeCount - 1);

            Vector2 pivot = transform.position;
            for (int i = 0; i < nodeCount; i++)
            {
                Vector2 p = pivot + Vector2.down * (length / (nodeCount - 1) * i);
                _pos[i] = p;
                _prev[i] = p;
            }
        }

        private void ConfigureLine()
        {
            _line.useWorldSpace = true;
            _line.positionCount = nodeCount;
            _line.startWidth = ropeWidth;
            _line.endWidth = ropeWidth;
            _line.numCapVertices = 2;
            _line.numCornerVertices = 2;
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

        private void LateUpdate()
        {
            // Geklemmtes dt für stabile Verlet-Integration; an den interpolierten
            // Spieler gepinnt, damit Seilende und Spieler glatt zusammenbleiben.
            Simulate(Mathf.Min(Time.deltaTime, 0.02f));
            Draw();
        }

        private void Simulate(float dt)
        {
            if (_pos == null)
                return;

            Vector2 pivot = transform.position;
            Vector2 gravityStep = Vector2.down * (ropeGravity * dt * dt);

            for (int i = 0; i < nodeCount; i++)
            {
                Vector2 current = _pos[i];
                Vector2 velocity = (_pos[i] - _prev[i]) * (1f - ropeDamping);
                _pos[i] = current + velocity + gravityStep;
                _prev[i] = current;
            }

            bool pinBottom = _driven && _swinger != null;
            Vector2 bottomTarget = pinBottom ? (Vector2)_swinger.position : Vector2.zero;

            // Wird der Spieler gehalten, variiert der Abstand Pivot<->Spieler
            // (Greifen an beliebiger Stelle, Klettern am Seil). Die Zielsegment-
            // länge dynamisch daran ausrichten -> das Seil bleibt straff gespannt
            // statt zu bauschen, und es gibt keinen Erstgriff-Whip.
            float segLen = pinBottom
                ? Vector2.Distance(pivot, bottomTarget) / (nodeCount - 1)
                : _segment;

            for (int k = 0; k < constraintIterations; k++)
            {
                _pos[0] = pivot;
                if (pinBottom)
                    _pos[nodeCount - 1] = bottomTarget;

                for (int i = 0; i < nodeCount - 1; i++)
                {
                    Vector2 delta = _pos[i + 1] - _pos[i];
                    float dist = delta.magnitude;
                    if (dist <= 1e-6f)
                        continue;

                    Vector2 correction = delta * ((dist - segLen) / dist);
                    bool aPinned = i == 0;
                    bool bPinned = (i + 1 == nodeCount - 1) && pinBottom;

                    if (aPinned && bPinned)
                        continue;
                    if (aPinned)
                        _pos[i + 1] -= correction;
                    else if (bPinned)
                        _pos[i] += correction;
                    else
                    {
                        _pos[i] += correction * 0.5f;
                        _pos[i + 1] -= correction * 0.5f;
                    }
                }
            }
        }

        private void Draw()
        {
            if (_line == null || _pos == null)
                return;
            for (int i = 0; i < nodeCount; i++)
                _line.SetPosition(i, new Vector3(_pos[i].x, _pos[i].y, 0f));
        }

        public void AttachSwinger(Transform swinger)
        {
            _swinger = swinger;
            _driven = true;

            // Seil beim Greifen gerade zwischen Pivot und Spieler ausrichten und
            // Geschwindigkeit auf null setzen -> kein ruckartiger Whip beim Erstkontakt.
            if (swinger != null && _pos != null)
            {
                Vector2 a = transform.position;
                Vector2 b = swinger.position;
                for (int i = 0; i < nodeCount; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, (float)i / (nodeCount - 1));
                    _pos[i] = p;
                    _prev[i] = p;
                }
            }
        }

        public void ReleaseRope(float angularVelocity)
        {
            // Loslassen: unteres Ende wird frei – die Kette behält ihren Schwung
            // (über die Verlet-Vorpositionen) und schwingt gedämpft aus.
            _driven = false;
            _swinger = null;
        }
    }
}
