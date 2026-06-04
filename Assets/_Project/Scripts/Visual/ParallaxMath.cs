using UnityEngine;

namespace Pitfall.Visual
{
    /// <summary>
    /// Reine Parallax-Mathematik (kein MonoBehaviour) – dadurch testbar. Verschiebt
    /// eine Position anteilig zur Kamerabewegung. <c>factor</c> = 0 bewegt sich mit
    /// der Welt (Vordergrund), = 1 bewegt sich mit der Kamera (wirkt unendlich weit).
    /// </summary>
    public static class ParallaxMath
    {
        public static Vector3 Step(Vector3 current, Vector3 cameraDelta, float factor)
        {
            return new Vector3(
                current.x + cameraDelta.x * factor,
                current.y + cameraDelta.y * factor,
                current.z);
        }
    }
}
