using Pitfall.Core;
using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Basis für zeitgesteuerte Gefahren (Feuer, Krokodilmaul …): wechselt über
    /// einen <see cref="TimedToggle"/> zwischen aktiv (tödlich) und inaktiv (sicher).
    /// Tötet den überlappenden Spieler beim Betreten <i>und</i>, wenn die Gefahr
    /// aktiv wird, während er bereits drinsteht. Respawn-sicher: nach dem Tod wird
    /// die Referenz freigegeben, damit ein anderswo respawnter Spieler nicht
    /// weiter getötet wird. Unterklassen setzen die Optik in <see cref="ApplyPhase"/>.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public abstract class CyclicHazard : MonoBehaviour
    {
        [Header("Zyklus")]
        [Tooltip("Dauer der aktiven (tödlichen) Phase in Sekunden.")]
        [SerializeField] private float activeDuration = 1.2f;
        [Tooltip("Dauer der inaktiven (sicheren) Phase in Sekunden.")]
        [SerializeField] private float inactiveDuration = 1.2f;
        [Tooltip("Startet in der aktiven Phase?")]
        [SerializeField] private bool startActive = false;

        private TimedToggle _toggle;
        private IDamageable _player;

        protected bool IsActive => _toggle != null && _toggle.IsOn;

        protected virtual void Reset()
        {
            var col = GetComponent<Collider2D>();
            if (col != null)
                col.isTrigger = true;
        }

        protected virtual void Awake()
        {
            _toggle = new TimedToggle(activeDuration, inactiveDuration, startActive);
            ApplyPhase(_toggle.IsOn);
        }

        protected virtual void Update()
        {
            bool wasOn = _toggle.IsOn;
            _toggle.Tick(Time.deltaTime);
            if (_toggle.IsOn != wasOn)
                ApplyPhase(_toggle.IsOn);

            // Spieler nach Tod (Respawn anderswo) vergessen, sonst würde er weiter getötet.
            if (_player != null && _player.IsDead)
            {
                _player = null;
                return;
            }
            if (_toggle.IsOn && _player != null)
                _player.Kill();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            var target = HazardTargeting.PlayerDamageable(other);
            if (target == null)
                return;

            _player = target;
            if (IsActive)
                target.Kill();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
                _player = null;
        }

        /// <summary>Visualisiert die Phase (aktiv = tödlich). Von Unterklassen implementiert.</summary>
        protected abstract void ApplyPhase(bool active);
    }
}
