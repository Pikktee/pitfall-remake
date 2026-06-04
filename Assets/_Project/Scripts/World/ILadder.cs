namespace Pitfall.World
{
    /// <summary>Eine kletterbare Leiter: senkrechter Schacht zwischen Ober- und Unterkante.</summary>
    public interface ILadder
    {
        /// <summary>X-Position des Schachts; der Spieler rastet beim Klettern darauf ein.</summary>
        float CenterX { get; }

        /// <summary>Obere Ausstiegshöhe (Spieler-Ruhehöhe an der Oberkante).</summary>
        float TopY { get; }

        /// <summary>Untere Ausstiegshöhe (Spieler-Ruhehöhe am Schachtgrund).</summary>
        float BottomY { get; }
    }
}
