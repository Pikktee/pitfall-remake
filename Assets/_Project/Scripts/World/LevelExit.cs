using System;
using UnityEngine;

namespace Pitfall.World
{
    /// <summary>
    /// Levelziel: ein als Trigger markierter Collider am Levelende. Berührt der
    /// Spieler ihn, feuert <see cref="Reached"/> (genau einmal); der
    /// <see cref="Pitfall.Core.GameManager"/> löst daraufhin den Win aus.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExit : MonoBehaviour
    {
        /// <summary>Feuert, sobald der Spieler das Ziel erreicht (einmalig).</summary>
        public event Action Reached;

        private bool _reached;

        private void Reset()
        {
            var col = GetComponent<Collider2D>();
            if (col != null)
                col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_reached || !other.CompareTag("Player"))
                return;

            _reached = true;
            Reached?.Invoke();
        }
    }
}
