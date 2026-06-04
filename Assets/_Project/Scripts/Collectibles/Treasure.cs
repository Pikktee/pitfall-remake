using System;
using UnityEngine;

namespace Pitfall.Collectibles
{
    /// <summary>
    /// Einsammelbarer Schatz: ein als Trigger markierter Collider erkennt den
    /// Spieler ("Player"-Tag), meldet das Einsammeln über <see cref="Collected"/>
    /// (der <see cref="Pitfall.Core.GameManager"/> bucht Punkte) und verschwindet.
    /// Wert pro Schatz ist datengetrieben einstellbar.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Treasure : MonoBehaviour
    {
        [Tooltip("Punkte, die das Einsammeln gutschreibt.")]
        [SerializeField] private int points = 1000;

        public int Points => points;

        /// <summary>Feuert beim Einsammeln (genau einmal pro Schatz).</summary>
        public event Action<Treasure> Collected;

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
