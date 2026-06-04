using Pitfall.Core;
using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Basisklasse für Gefahren: erkennt den Spieler über einen Trigger und das
    /// "Player"-Tag und delegiert die Wirkung an <see cref="Affect"/>.
    /// Erwartet einen als Trigger markierten Collider2D.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public abstract class Hazard : MonoBehaviour, IHazard
    {
        protected virtual void Reset()
        {
            // Komfort: Collider beim Hinzufügen direkt als Trigger markieren.
            var col = GetComponent<Collider2D>();
            if (col != null)
                col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player"))
                return;

            var target = other.GetComponentInParent<IDamageable>();
            if (target != null && !target.IsDead)
                Affect(target);
        }

        public abstract void Affect(IDamageable target);
    }
}
