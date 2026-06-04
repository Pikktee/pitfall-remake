using UnityEngine;

namespace Pitfall.World
{
    /// <summary>
    /// Liane in der Szene. Der Aufhängepunkt ist die eigene Transform-Position
    /// (oben); ein als Trigger markierter Collider entlang des Seils dient als
    /// Greifzone. Das Greifen/Schwingen selbst steuert der Spieler-State.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Vine : MonoBehaviour, IVine
    {
        [SerializeField] private float length = 4.5f;

        private const float RopeWidth = 0.15f;
        private Transform _rope;

        public Vector2 PivotPosition => transform.position;
        public float Length => length;

        private void Awake()
        {
            _rope = transform.Find("Rope");
        }

        public void SetRopeTip(Vector2 worldTip)
        {
            if (_rope == null)
                return;

            // Vine-Transform: Position = Pivot, keine Rotation/Skalierung -> lokal == welt - pivot.
            Vector2 local = worldTip - (Vector2)transform.position;
            float dist = local.magnitude;
            if (dist < 0.0001f)
                return;

            Vector2 unit = local / dist;
            _rope.localPosition = (Vector3)(unit * (dist * 0.5f));
            // (0,-1) um Z gedreht ergibt (sin φ, -cos φ); φ = atan2(x, -y) zeigt das Seil zur Spitze.
            _rope.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(unit.x, -unit.y) * Mathf.Rad2Deg);
            _rope.localScale = new Vector3(RopeWidth, dist, 1f);
        }

        public void ReleaseRope()
        {
            if (_rope == null)
                return;

            _rope.localPosition = new Vector3(0f, -length * 0.5f, 0f);
            _rope.localRotation = Quaternion.identity;
            _rope.localScale = new Vector3(RopeWidth, length, 1f);
        }
    }
}
