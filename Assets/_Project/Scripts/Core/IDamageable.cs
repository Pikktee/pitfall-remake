namespace Pitfall.Core
{
    /// <summary>Etwas, das von Hazards getötet werden kann (vorerst nur der Spieler).</summary>
    public interface IDamageable
    {
        bool IsDead { get; }

        /// <summary>Tötet das Ziel sofort. Mehrfachaufrufe im toten Zustand sind wirkungslos.</summary>
        void Kill();
    }
}
