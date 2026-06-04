using UnityEngine;

namespace Pitfall.Player
{
    /// <summary>
    /// Prozedurale, „juicy" Spieler-Animation ohne Sprite-Sheets: liest Zustand
    /// (State-Maschine), Geschwindigkeit und Bodenkontakt aus dem
    /// <see cref="PlayerController"/> und überträgt sie auf Squash/Stretch, einen
    /// Lauf-Bob, einen Sprung-Stretch, einen Lande-Stauch-Impuls, ein ruhiges
    /// Idle-Atmen und eine Jubel-Animation am Levelende.
    ///
    /// Läuft auf einem KIND-Sprite des Spielers: der Wurzel-Transform spiegelt die
    /// Blickrichtung (localScale.x), dieses Kind macht nur Skalierung/Versatz – so
    /// kollidieren Facing und Animation nicht. Skalierung ist symmetrisch (keine
    /// Rotation), daher unabhängig von der Spiegelung.
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        [Header("Stärke")]
        [Tooltip("Wie stark Squash/Stretch insgesamt wirkt (0 = aus).")]
        [SerializeField] private float intensity = 1f;
        [Tooltip("Glättung: höher = schneller den Zielwerten folgen.")]
        [SerializeField] private float responsiveness = 14f;

        private PlayerController _controller;
        private Transform _t;
        private Vector3 _baseScale = Vector3.one;
        private Vector3 _basePos;

        private float _squash;       // <0 = gestaucht (breit/flach), >0 = gestreckt (hoch/schmal)
        private float _bob;          // vertikaler Versatz (Welteinheiten)
        private float _impact;       // transienter Lande-Stauch-Impuls (klingt ab)
        private bool _wasAirborne;
        private bool _celebrating;

        private void Awake()
        {
            _t = transform;
            _controller = GetComponentInParent<PlayerController>();
            _baseScale = _t.localScale;
            if (_baseScale == Vector3.zero) _baseScale = Vector3.one;
            _basePos = _t.localPosition;
        }

        private void Update()
        {
            if (_celebrating)
            {
                Celebrating(Time.unscaledDeltaTime);
                return;
            }

            float dt = Time.deltaTime;
            if (_controller == null || dt <= 0f)
                return;

            float vy = _controller.Velocity.y;
            float speedX = Mathf.Abs(_controller.Velocity.x);
            bool grounded = _controller.IsGrounded;
            PlayerStateId state = _controller.Machine != null ? _controller.Machine.CurrentId : PlayerStateId.Idle;

            // Lande-Stauch: Übergang Luft -> Boden mit Abwärtstempo.
            if (grounded && _wasAirborne)
                _impact = -Mathf.Clamp(0.10f + Mathf.Abs(Mathf.Min(vy, 0f)) * 0.012f, 0f, 0.32f);
            _wasAirborne = !grounded;
            _impact = Mathf.MoveTowards(_impact, 0f, dt * 1.6f);

            float targetSquash;
            float targetBob = 0f;
            float t = Time.time;

            switch (state)
            {
                case PlayerStateId.Jump:
                    targetSquash = 0.20f;                               // Aufsteigen: gestreckt
                    break;
                case PlayerStateId.Fall:
                    targetSquash = Mathf.Lerp(0.06f, 0.16f, Mathf.Clamp01(-vy / 18f));
                    break;
                case PlayerStateId.Run:
                {
                    float gait = Mathf.Clamp01(speedX / 7f);
                    float phase = t * (8f + gait * 6f);
                    targetSquash = Mathf.Sin(phase * 2f) * 0.05f * gait;  // leichtes Wippen
                    targetBob = Mathf.Abs(Mathf.Sin(phase)) * 0.06f * gait;
                    break;
                }
                case PlayerStateId.Swing:
                    // Im Bogen leicht gestreckt; Schwung-„Atmen" über die Geschwindigkeit.
                    targetSquash = 0.08f + Mathf.Clamp01(speedX / 12f) * 0.06f;
                    break;
                case PlayerStateId.Climb:
                {
                    float phase = t * 8f;
                    targetSquash = Mathf.Sin(phase) * 0.05f;               // abwechselndes Greifen
                    break;
                }
                case PlayerStateId.Dead:
                    targetSquash = -0.35f;                                  // flach am Boden
                    break;
                default: // Idle
                    targetSquash = Mathf.Sin(t * 2.2f) * 0.03f;            // ruhiges Atmen
                    break;
            }

            float follow = 1f - Mathf.Exp(-responsiveness * dt);
            _squash = Mathf.Lerp(_squash, (targetSquash + _impact) * intensity, follow);
            _bob = Mathf.Lerp(_bob, targetBob, follow);

            Apply();
        }

        private void Celebrating(float dt)
        {
            float ut = Time.unscaledTime;
            float bounce = Mathf.Abs(Mathf.Sin(ut * 7f));
            float target = 0.10f + bounce * 0.22f;     // freudiges Hüpfen
            float follow = 1f - Mathf.Exp(-18f * Mathf.Max(dt, 0.0001f));
            _squash = Mathf.Lerp(_squash, target * intensity, follow);
            _bob = bounce * 0.35f;
            Apply();
        }

        private void Apply()
        {
            float sx = _baseScale.x * (1f - _squash * 0.5f);
            float sy = _baseScale.y * (1f + _squash);
            _t.localScale = new Vector3(sx, sy, _baseScale.z);
            _t.localPosition = new Vector3(_basePos.x, _basePos.y + _bob, _basePos.z);
        }

        /// <summary>Startet die Jubel-Animation (Levelende) – läuft in Echtzeit weiter, auch wenn die Runde eingefroren ist.</summary>
        public void Celebrate() => _celebrating = true;
    }
}
