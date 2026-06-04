using UnityEngine;
using UnityEngine.Rendering.Universal; // Light2D

namespace Pitfall.Visual
{
    /// <summary>
    /// Lässt ein <see cref="Light2D"/> organisch flackern (Feuerschein, Fackeln) –
    /// um die Basis-Intensität herum, kombiniert aus Perlin-Rauschen und einem
    /// schnellen Zucken. Rein kosmetisch. Perlin-Rauschen ist deterministisch.
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public class LightFlicker : MonoBehaviour
    {
        [Tooltip("Maximale Abweichung von der Basis-Intensität (0..1 vom Basiswert).")]
        [Range(0f, 1f)]
        [SerializeField] private float amount = 0.35f;
        [Tooltip("Geschwindigkeit des langsamen Flackerns.")]
        [SerializeField] private float speed = 6f;
        [Tooltip("Eigener Versatz, damit benachbarte Lichter unsynchron flackern.")]
        [SerializeField] private float seed = 0f;

        private Light2D _light;
        private float _baseIntensity;

        private void Awake()
        {
            _light = GetComponent<Light2D>();
            _baseIntensity = _light.intensity;
        }

        private void Update()
        {
            // Perlin (weich) gemischt mit einem schnellen Sinus-Zucken (lebendiger).
            float noise = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
            float twitch = Mathf.Sin(Time.time * speed * 3.7f + seed) * 0.3f;
            float factor = 1f + amount * (noise * 0.7f + twitch);
            _light.intensity = Mathf.Max(0f, _baseIntensity * factor);
        }
    }
}
