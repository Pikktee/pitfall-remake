using System;
using Pitfall.Core;
using UnityEngine;

namespace Pitfall.Player
{
    /// <summary>
    /// Lebenszustand des Spielers. Hazards rufen <see cref="Kill"/> auf; der
    /// <see cref="GameManager"/> reagiert über das <see cref="Died"/>-Event mit
    /// Respawn oder Game-Over.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        public bool IsDead { get; private set; }

        /// <summary>Feuert einmal beim Übergang lebendig → tot.</summary>
        public event Action Died;

        public void Kill()
        {
            if (IsDead)
                return;
            IsDead = true;
            Died?.Invoke();
        }

        /// <summary>Macht den Spieler wieder lebendig (beim Respawn).</summary>
        public void Revive()
        {
            IsDead = false;
        }
    }
}
