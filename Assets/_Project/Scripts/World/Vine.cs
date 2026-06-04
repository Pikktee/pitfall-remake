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

        public Vector2 PivotPosition => transform.position;
        public float Length => length;
    }
}
