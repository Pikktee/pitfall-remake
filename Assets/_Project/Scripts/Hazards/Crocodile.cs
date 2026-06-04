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

        protected override void ApplyPhase(bool open)
        {
            if (mouth != null)
                mouth.enabled = open;
        }
    }
}
