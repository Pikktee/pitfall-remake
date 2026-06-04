using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Reiner An/Aus-Zyklus (kein MonoBehaviour) – schaltet nach Ablauf der
    /// jeweiligen Phasendauer um. Dadurch in EditMode-Tests deterministisch
    /// prüfbar. Dauern sollten &gt; 0 sein (0 = die Phase wird nie verlassen).
    /// </summary>
    public class TimedToggle
    {
        public float OnDuration { get; }
        public float OffDuration { get; }
        public bool IsOn { get; private set; }

        private float _elapsed;

        public TimedToggle(float onDuration, float offDuration, bool startOn = true)
        {
            OnDuration = Mathf.Max(0f, onDuration);
            OffDuration = Mathf.Max(0f, offDuration);
            IsOn = startOn;
        }

        /// <summary>Lässt die aktuelle Phase um dt fortschreiten und schaltet ggf. um.</summary>
        public void Tick(float dt)
        {
            if (dt <= 0f)
                return;

            _elapsed += dt;
            float current = IsOn ? OnDuration : OffDuration;
            // Mehrere Umschaltungen pro Tick möglich (sehr kurze Dauern / großes dt).
            while (current > 0f && _elapsed >= current)
            {
                _elapsed -= current;
                IsOn = !IsOn;
                current = IsOn ? OnDuration : OffDuration;
            }
        }
    }
}
