using UnityEngine;

namespace Pitfall.Player
{
    /// <summary>
    /// Reine, seiteneffektfreie Bewegungsmathematik – bewusst von MonoBehaviour
    /// getrennt, damit sie in EditMode-Tests ohne Szene geprüft werden kann.
    /// </summary>
    public static class MovementMath
    {
        /// <summary>Bewegt die aktuelle Geschwindigkeit framerate-unabhängig Richtung Ziel.</summary>
        public static float ApproachSpeed(float current, float target, float accel, float dt)
        {
            return Mathf.MoveTowards(current, target, accel * dt);
        }
    }
}
