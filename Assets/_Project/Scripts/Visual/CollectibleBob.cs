using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Kleiner „Juice"-Effekt für Sammelobjekte (Schätze, Extra-Leben): sanftes
    /// Auf-/Abschweben um die Startposition plus optionale langsame Drehung – macht
    /// Pickups lebendig und sichtbar. Rein kosmetisch, keine Spiellogik.
    /// </summary>
    public class CollectibleBob : MonoBehaviour
    {
        [Tooltip("Schwebe-Amplitude (Einheiten).")]
        [SerializeField] private float amplitude = 0.18f;
        [Tooltip("Schwebe-Frequenz (Radiant/Sekunde).")]
        [SerializeField] private float frequency = 2.2f;
        [Tooltip("Drehgeschwindigkeit (Grad/Sekunde), 0 = keine Drehung.")]
        [SerializeField] private float spinDegreesPerSecond = 0f;
        [Tooltip("Phasenversatz (Sekunden), damit benachbarte Pickups versetzt schweben.")]
        [SerializeField] private float phase = 0f;

        private Vector3 _basePos;

        private void Start()
        {
            _basePos = transform.localPosition;
        }

        private void Update()
        {
            float y = Mathf.Sin((Time.time + phase) * frequency) * amplitude;
            transform.localPosition = _basePos + new Vector3(0f, y, 0f);

            if (!Mathf.Approximately(spinDegreesPerSecond, 0f))
                transform.Rotate(0f, 0f, spinDegreesPerSecond * Time.deltaTime);
        }
    }
}
