using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Lässt einen <see cref="SpriteRenderer"/> sanft funkeln (Alpha pulsiert mit
    /// einer Sinuskurve, pro Instanz versetzt). Rein kosmetisch – für Sterne und
    /// glitzernde Hintergrunddetails. Erzeugt KEIN Licht (anders als GlowPulse).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class Twinkle : MonoBehaviour
    {
        [Range(0f, 1f)] [SerializeField] private float amount = 0.6f;
        [SerializeField] private float speed = 2.5f;
        [SerializeField] private float phase = 0f;

        private SpriteRenderer _sr;
        private float _baseAlpha;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _baseAlpha = _sr.color.a;
        }

        private void Update()
        {
            float k = 1f - amount * 0.5f + amount * 0.5f * Mathf.Sin(Time.time * speed + phase);
            Color c = _sr.color;
            c.a = _baseAlpha * Mathf.Clamp01(k);
            _sr.color = c;
        }
    }
}
