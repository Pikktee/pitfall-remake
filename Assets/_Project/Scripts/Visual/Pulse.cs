using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Pulsiert den Maßstab eines Objekts (Extra-Leben-Herz „schlägt"). Rein
    /// kosmetisch; arbeitet auf der lokalen Skalierung um deren Startwert.
    /// </summary>
    public class Pulse : MonoBehaviour
    {
        [Tooltip("Maximaler Skalierungs-Zuwachs (z. B. 0.12 = +12 %).")]
        [SerializeField] private float amount = 0.12f;
        [Tooltip("Schlag-Frequenz (Radiant/Sekunde).")]
        [SerializeField] private float speed = 9f;

        private Vector3 _base;

        private void Start()
        {
            _base = transform.localScale;
        }

        private void Update()
        {
            float f = 1f + amount * 0.5f * (Mathf.Sin(Time.time * speed) + 1f);
            transform.localScale = _base * f;
        }
    }
}
