using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Verschiebt diese Ebene anteilig zur Kamerabewegung und erzeugt so einen
    /// Tiefeneindruck (Parallax). Dünner Adapter – die Mathematik liegt testbar in
    /// <see cref="ParallaxMath"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class ParallaxLayer : MonoBehaviour
    {
        [Range(0f, 1f)]
        [Tooltip("0 = bewegt sich mit der Welt (Vordergrund), 1 = mit der Kamera (wirkt am weitesten weg).")]
        [SerializeField] private float parallaxFactor = 0.5f;
        [Tooltip("Bezugskamera; leer = Camera.main.")]
        [SerializeField] private Transform target;

        private Vector3 _lastTargetPos;
        private bool _hasTarget;

        private void Start()
        {
            if (target == null && Camera.main != null)
                target = Camera.main.transform;
            _hasTarget = target != null;
            if (_hasTarget)
                _lastTargetPos = target.position;
        }

        private void LateUpdate()
        {
            if (!_hasTarget)
                return;

            Vector3 delta = target.position - _lastTargetPos;
            transform.position = ParallaxMath.Step(transform.position, delta, parallaxFactor);
            _lastTargetPos = target.position;
        }
    }
}
