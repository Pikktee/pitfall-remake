using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Reine Flugbahn-Mathematik der Fledermaus (kein MonoBehaviour) – dadurch in
    /// EditMode-Tests prüfbar. Horizontale Pendel-Patrouille (Dreieckswelle) plus
    /// vertikales Auf-/Abschwingen (Sinus). <see cref="Bat"/> ist nur der Adapter.
    /// </summary>
    public static class BatPath
    {
        /// <summary>
        /// X-Position als Hin-und-Her zwischen <paramref name="minX"/> und
        /// <paramref name="maxX"/>; <paramref name="speed"/> = Einheiten/Sekunde.
        /// </summary>
        public static float Horizontal(float t, float minX, float maxX, float speed)
        {
            float span = Mathf.Abs(maxX - minX);
            if (span <= 1e-6f)
                return minX;
            return minX + Mathf.PingPong(t * speed, span);
        }

        /// <summary>Y-Position als Sinus-Schwingung um <paramref name="baseY"/>.</summary>
        public static float Vertical(float baseY, float t, float amplitude, float frequency)
        {
            return baseY + Mathf.Sin(t * frequency) * amplitude;
        }
    }
}
