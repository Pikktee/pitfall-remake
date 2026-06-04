using UnityEngine;

namespace Pitfall.World
{
    /// <summary>Eine greifbare Liane: Aufhängepunkt (oben) und Seillänge.</summary>
    public interface IVine
    {
        Vector2 PivotPosition { get; }
        float Length { get; }

        /// <summary>Richtet das sichtbare Seil vom Aufhängepunkt zur Spielerposition aus (beim Schwingen).</summary>
        void SetRopeTip(Vector2 worldTip);

        /// <summary>Gibt das Seil frei; es schwingt mit der übergebenen Winkelgeschwindigkeit eigenständig aus.</summary>
        void ReleaseRope(float angularVelocity);
    }
}
