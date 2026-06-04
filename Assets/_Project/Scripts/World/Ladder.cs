using UnityEngine;

namespace Pitfall.World
{
    /// <summary>
    /// Leiter in der Szene: ein als Trigger markierter Collider entlang des
    /// Schachts ist die Greifzone. Ober-/Unterkante sind als Welt-Y-Werte
    /// hinterlegt (Spieler-Ruhehöhen), der Schacht-X ergibt sich aus der
    /// Transform-Position. Reiner Daten-/Geometrie-Adapter; das Klettern selbst
    /// macht der <see cref="Pitfall.Player.States.ClimbState"/>.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Ladder : MonoBehaviour, ILadder
    {
        [Tooltip("Obere Ausstiegshöhe (Spieler-Ruhehöhe an der Oberkante, Welt-Y).")]
        [SerializeField] private float topY = 0.5f;
        [Tooltip("Untere Ausstiegshöhe (Spieler-Ruhehöhe am Schachtgrund, Welt-Y).")]
        [SerializeField] private float bottomY = -8.5f;

        public float CenterX => transform.position.x;
        public float TopY => topY;
        public float BottomY => bottomY;

        private void Reset()
        {
            // Komfort: Collider beim Hinzufügen direkt als Trigger markieren.
            var col = GetComponent<Collider2D>();
            if (col != null)
                col.isTrigger = true;
        }
    }
}
