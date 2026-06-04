using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Schlange: ortsfeste, stets tödliche Gefahr (von <see cref="LethalHazard"/>
    /// geerbt) – man springt über sie hinweg. Wiegt sich rein kosmetisch hin und her.
    /// </summary>
    public class Snake : LethalHazard
    {
        [Header("Optik")]
        [Tooltip("Maximaler Schwenk in Grad.")]
        [SerializeField] private float swayDegrees = 8f;
        [Tooltip("Schwenk-Geschwindigkeit.")]
        [SerializeField] private float swaySpeed = 2.5f;

        private float _baseZ;

        private void Awake()
        {
            _baseZ = transform.eulerAngles.z;
        }

        private void Update()
        {
            float z = _baseZ + Mathf.Sin(Time.time * swaySpeed) * swayDegrees;
            transform.rotation = Quaternion.Euler(0f, 0f, z);
        }
    }
}
