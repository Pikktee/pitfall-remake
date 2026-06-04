using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Krokodil: öffnet im Takt das Maul (aktiv = tödlich) und schließt es wieder
    /// (inaktiv = passierbar). Das sichtbare Maul wird nur in der aktiven Phase
    /// eingeblendet.
    /// </summary>
    public class Crocodile : CyclicHazard
    {
        [Header("Optik")]
        [Tooltip("Sprite des geöffneten Mauls; nur in der aktiven (tödlichen) Phase sichtbar.")]
        [SerializeField] private SpriteRenderer mouth;

        private Vector3 _baseScale = Vector3.one;
        private float _mouthPop;

        protected override void Awake()
        {
            base.Awake();
            _baseScale = transform.localScale;
            if (_baseScale == Vector3.zero) _baseScale = Vector3.one;
        }

        protected override void Update()
        {
            base.Update();

            // Ruhiges Atmen des Körpers.
            float breathe = 1f + Mathf.Sin(Time.time * 2.2f) * 0.04f;
            transform.localScale = new Vector3(_baseScale.x, _baseScale.y * breathe, _baseScale.z);

            // Maul „schnappt" beim Öffnen schnell auf, statt hart zu erscheinen.
            if (mouth != null && mouth.enabled)
            {
                _mouthPop = Mathf.MoveTowards(_mouthPop, 1f, Time.deltaTime * 9f);
                float pop = Mathf.Lerp(0.35f, 1f, _mouthPop);
                mouth.transform.localScale = new Vector3(pop, pop, 1f);
            }
            else
            {
                _mouthPop = 0f;
            }
        }

        protected override void ApplyPhase(bool open)
        {
            if (mouth != null)
                mouth.enabled = open;
        }
    }
}
