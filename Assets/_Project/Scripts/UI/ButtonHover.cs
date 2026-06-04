using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Pitfall.UI
{
    /// <summary>
    /// Visuell ansprechender Hover-/Auswahl-Effekt für Buttons: vergrößert das
    /// Element sanft und hellt es auf, sobald die Maus darüber liegt ODER es per
    /// Tastatur/Gamepad ausgewählt ist (gleiche Reaktion -> Menüs sind voll per
    /// Tastatur bedienbar). Läuft in Echtzeit (<c>unscaledDeltaTime</c>), damit es
    /// auch auf End-Screens funktioniert, wenn die Runde eingefroren ist.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ButtonHover : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private float hoverScale = 1.08f;
        [SerializeField] private float speed = 12f;

        private RectTransform _rt;
        private Graphic _graphic;
        private Vector3 _baseScale;
        private Color _baseColor = Color.white;
        private bool _hot;

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _baseScale = _rt.localScale;
            _graphic = GetComponent<Graphic>();
            if (_graphic != null)
                _baseColor = _graphic.color;
        }

        private void OnDisable()
        {
            _hot = false;
            _rt.localScale = _baseScale;
            if (_graphic != null)
                _graphic.color = _baseColor;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float follow = 1f - Mathf.Exp(-speed * Mathf.Max(dt, 0.0001f));
            Vector3 target = _hot ? _baseScale * hoverScale : _baseScale;
            _rt.localScale = Vector3.Lerp(_rt.localScale, target, follow);
            if (_graphic != null)
            {
                Color targetCol = _hot
                    ? new Color(Mathf.Min(1f, _baseColor.r * 1.12f + 0.06f),
                                Mathf.Min(1f, _baseColor.g * 1.12f + 0.06f),
                                Mathf.Min(1f, _baseColor.b * 1.12f + 0.06f), _baseColor.a)
                    : _baseColor;
                _graphic.color = Color.Lerp(_graphic.color, targetCol, follow);
            }
        }

        public void OnPointerEnter(PointerEventData e) => _hot = true;
        public void OnPointerExit(PointerEventData e) => _hot = false;
        public void OnSelect(BaseEventData e) => _hot = true;
        public void OnDeselect(BaseEventData e) => _hot = false;
    }
}
