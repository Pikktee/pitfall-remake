using UnityEngine;
using UnityEngine.Rendering.Universal; // Light2D

namespace Pitfall.Visual
{
    /// <summary>
    /// Lässt ein <see cref="Light2D"/> ruhig „atmen" (Schatz-/Ziel-/Herz-Glühen) –
    /// sanfter Sinus auf der Intensität. Rein kosmetisch, lockt den Blick.
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public class GlowPulse : MonoBehaviour
    {
        [Tooltip("Relative Amplitude (0..1) um die Basis-Intensität.")]
        [Range(0f, 1f)]
        [SerializeField] private float amount = 0.25f;
        [Tooltip("Atem-Frequenz (Radiant/Sekunde).")]
        [SerializeField] private float speed = 2f;
        [SerializeField] private float phase = 0f;

        private Light2D _light;
        private float _base;

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _base = _light.intensity;
        }

        private void Update()
        {
            float f = 1f + amount * Mathf.Sin(Time.time * speed + phase);
            _light.intensity = Mathf.Max(0f, _base * f);
        }
    }
}
