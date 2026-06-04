using UnityEngine;

namespace Pitfall.World
{
    /// <summary>Eine greifbare Liane: Aufhängepunkt (oben) und Seillänge.</summary>
    public interface IVine
    {
        Vector2 PivotPosition { get; }
        float Length { get; }

        /// <summary>Verbindet das Seil mit dem schwingenden Spieler; das Seil folgt dessen Transform.</summary>
        void AttachSwinger(Transform swinger);

        /// <summary>Gibt das Seil frei; es schwingt mit der übergebenen Winkelgeschwindigkeit eigenständig aus.</summary>
        void ReleaseRope(float angularVelocity);
    }
}
