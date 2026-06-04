using UnityEngine;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Feuerstelle: lodert im Takt auf (aktiv = tödlich) und brennt dann zur Glut
    /// herunter (inaktiv = passierbar). Man muss den Moment abpassen.
    /// </summary>
    public class Fire : CyclicHazard
    {
        [Header("Optik")]
        [SerializeField] private SpriteRenderer flame;
        [SerializeField] private Color activeColor = new Color(1f, 0.55f, 0.12f);
        [SerializeField] private Color emberColor = new Color(0.4f, 0.14f, 0.06f);

        private float _baseFlameY = -1f;

        protected override void ApplyPhase(bool active)
        {
            if (flame == null)
                flame = GetComponentInChildren<SpriteRenderer>();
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
