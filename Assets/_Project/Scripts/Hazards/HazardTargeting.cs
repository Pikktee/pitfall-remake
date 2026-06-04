using Pitfall.Core;
using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>Gemeinsame Spieler-Erkennung für Gefahren (Tag + lebendes IDamageable).</summary>
    internal static class HazardTargeting
    {
        public static IDamageable PlayerDamageable(Collider2D other)
        {
            if (!other.CompareTag("Player"))
                return null;
            var damageable = other.GetComponentInParent<IDamageable>();
            return (damageable != null && !damageable.IsDead) ? damageable : null;
        }
    }
}
