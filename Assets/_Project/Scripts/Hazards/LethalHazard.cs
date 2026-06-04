using Pitfall.Core;

namespace Pitfall.Hazards
{
    /// <summary>Gefahr, die den Spieler bei Kontakt sofort tötet (Loch, Feuer, Teer …).</summary>
    public class LethalHazard : Hazard
    {
        public override void Affect(IDamageable target)
        {
            target.Kill();
        }
    }
}
