using Pitfall.Core;

namespace Pitfall.Hazards
{
    /// <summary>
    /// Gemeinsamer Vertrag aller Gefahren. Die <see cref="Hazard"/>-Basisklasse
    /// kümmert sich um die Spieler-Erkennung und ruft <see cref="Affect"/> auf.
    /// </summary>
    public interface IHazard
    {
        void Affect(IDamageable target);
    }
}
