using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Rollender Baumstamm: bewegt sich konstant nach links und springt am
    /// linken Rand zurück nach rechts. Tötet den Spieler bei Kontakt
    /// (geerbt von <see cref="LethalHazard"/>). Nutzt einen kinematischen
    /// Rigidbody2D, damit Trigger-Kollisionen während der Bewegung sicher feuern.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class RollingLog : LethalHazard
    {
        [Header("Bewegung")]
        [Tooltip("Geschwindigkeit nach links in Einheiten/Sekunde.")]
        [SerializeField] private float speed = 4f;
        [Tooltip("Linke Grenze: ab hier zurück nach rechts.")]
        [SerializeField] private float minX = -12f;
        [Tooltip("Rechte Grenze: Rücksprungziel.")]
        [SerializeField] private float maxX = 12f;

        [Header("Optik")]
        [Tooltip("Sichtbares Rollen (Grad/Sekunde), rein kosmetisch.")]
        [SerializeField] private float spinDegreesPerSecond = 360f;

        private Rigidbody2D _body;

        protected override void Reset()
        {
            base.Reset();
            GetComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        }

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.bodyType = RigidbodyType2D.Kinematic;
        }

        private void FixedUpdate()
        {
            Vector2 pos = _body.position;
            pos.x -= speed * Time.fixedDeltaTime;
            if (pos.x <= minX)
                pos.x = maxX;
            _body.MovePosition(pos);
        }

        private void Update()
        {
            if (!Mathf.Approximately(spinDegreesPerSecond, 0f))
                transform.Rotate(0f, 0f, -spinDegreesPerSecond * Time.deltaTime);
        }
    }
}
