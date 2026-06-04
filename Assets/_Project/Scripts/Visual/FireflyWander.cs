using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Lässt ein Deko-Objekt (Glühwürmchen) auf einer Lissajous-Bahn um seine
    /// Startposition treiben. Rein atmosphärisch für Dämmerungs-/Nacht-Level.
    /// </summary>
    public class FireflyWander : MonoBehaviour
    {
        [SerializeField] private Vector2 radius = new Vector2(1.6f, 1.0f);
        [SerializeField] private Vector2 speed = new Vector2(0.7f, 1.1f);
        [SerializeField] private float phase = 0f;

        private Vector3 _base;

        private void Start()
        {
            _base = transform.position;
        }

        private void Update()
        {
            float t = Time.time;
            float x = Mathf.Sin(t * speed.x + phase) * radius.x;
            float y = Mathf.Sin(t * speed.y + phase * 1.3f) * radius.y;
            transform.position = _base + new Vector3(x, y, 0f);
        }
    }
}
