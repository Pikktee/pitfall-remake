using Pitfall.Visual;
using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Feuerstelle: lodert im Takt auf (aktiv = tödlich) und brennt dann zur Glut
    /// herunter (inaktiv = passierbar). Man muss den Moment abpassen.
    ///
    /// Ist ein <see cref="SpriteFrameAnimator"/> verdrahtet, züngelt die aktive Phase
    /// als echte Frame-Animation und die Aus-Phase zeigt den Glut-Frame (Ruhe-Sprite).
    /// Ohne Animator greift der alte Fallback (Farbe + Y-Skalierung), damit bestehende
    /// Szenen/Tests unverändert funktionieren.
    /// </summary>
    public class Fire : CyclicHazard
    {
        [Header("Optik")]
        [SerializeField] private SpriteRenderer flame;
        [Tooltip("Optional: spielt die lodernden Frames; Glut über dessen Ruhe-Sprite.")]
        [SerializeField] private SpriteFrameAnimator flameAnimator;
        [SerializeField] private Color activeColor = new Color(1f, 0.55f, 0.12f);
        [SerializeField] private Color emberColor = new Color(0.4f, 0.14f, 0.06f);

        private float _baseFlameY = -1f;

        protected override void ApplyPhase(bool active)
        {
            if (flame == null)
                flame = GetComponentInChildren<SpriteRenderer>();
            if (flameAnimator == null)
                flameAnimator = GetComponentInChildren<SpriteFrameAnimator>();

            if (flameAnimator != null)
            {
                // Frame-Animation übernimmt die Darstellung; die Frame-Sprites sind
                // bereits vollfarbig -> Renderer-Tönung neutral lassen.
                if (active)
                    flameAnimator.Play();
                else
                    flameAnimator.Stop(showRest: true); // Glut-Sprite
                if (flame != null)
                    flame.color = Color.white;
                return;
            }

            // ----- Fallback ohne Animator: Farbe + Y-Skalierung -----
            if (flame == null)
                return;
            if (_baseFlameY < 0f)
                _baseFlameY = Mathf.Abs(flame.transform.localScale.y);

            flame.color = active ? activeColor : emberColor;
            Vector3 s = flame.transform.localScale;
            s.y = active ? _baseFlameY : _baseFlameY * 0.3f;
            flame.transform.localScale = s;
        }
    }
}
