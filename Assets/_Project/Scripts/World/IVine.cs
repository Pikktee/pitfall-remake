using UnityEngine;

namespace Pitfall.World
{
    /// <summary>Eine greifbare Liane: Aufhängepunkt (oben) und Seillänge.</summary>
    public interface IVine
    {
        Vector2 PivotPosition { get; }
        float Length { get; }
    }
}
