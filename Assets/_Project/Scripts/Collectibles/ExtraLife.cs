using System;
using UnityEngine;

namespace Pitfall.Collectibles
{
    /// <summary>
    /// Einsammelbares Extra-Leben (Power-Up): ein als Trigger markierter Collider
    /// erkennt den Spieler ("Player"-Tag), meldet das Einsammeln über
    /// <see cref="Collected"/> (der <see cref="Pitfall.Core.GameManager"/> schreibt
    /// die Leben gut) und verschwindet. Wird bewusst an schwer erreichbaren,
    /// bewachten Orten platziert.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ExtraLife : MonoBehaviour
    {
        [Tooltip("Anzahl Leben, die das Einsammeln gutschreibt.")]
        [SerializeField] private int lives = 1;
        [Tooltip("Zusätzliche Punkte beim Einsammeln (Bonus).")]
        [SerializeField] private int points = 0;

        public int Lives => lives;
        public int Points => points;

        /// <summary>Feuert beim Einsammeln (genau einmal).</summary>
        public event Action<ExtraLife> Collected;

        private bool _collected;

        private void Reset()
        {
            var col = GetComponent<Collider2D>();
            if (col != null)
                col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || !other.CompareTag("Player"))
                return;

            _collected = true;
            Collected?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
