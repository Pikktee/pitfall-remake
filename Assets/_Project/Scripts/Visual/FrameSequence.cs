using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Reine, testbare Frame-Index-Mathematik für Sprite-Animationen (kein MonoBehaviour).
    /// Wandelt Zeit + Bildrate in einen Frame-Index um – wahlweise als Loop oder Ping-Pong.
    /// Dadurch ist das Animations-Timing ohne Szene/Spiel als EditMode-Test prüfbar; der
    /// <see cref="SpriteFrameAnimator"/> ist nur der dünne Adapter darum.
    /// </summary>
    public static class FrameSequence
    {
        /// <summary>
        /// Frame-Index zum Zeitpunkt <paramref name="time"/> (Sekunden) bei
        /// <paramref name="fps"/> Bildern/Sekunde über <paramref name="frameCount"/> Frames.
        /// <paramref name="pingPong"/> = true läuft vor und zurück (0..n-1..1), sonst Loop
        /// (0..n-1, 0..). Robust gegen frameCount ≤ 1, fps ≤ 0 und negative Zeit (→ 0).
        /// </summary>
        public static int IndexAt(float time, float fps, int frameCount, bool pingPong = false)
        {
            if (frameCount <= 1 || fps <= 0f)
                return 0;

            int step = Mathf.FloorToInt(Mathf.Max(0f, time) * fps);

            if (!pingPong)
                return step % frameCount;

            // Ping-Pong: Dreieckswelle mit Periode 2*(n-1).
            int period = 2 * (frameCount - 1);
            int phase = step % period;
            return phase < frameCount ? phase : period - phase;
        }
    }
}
