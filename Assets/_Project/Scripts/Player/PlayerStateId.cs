namespace Pitfall.Player
{
    /// <summary>Identifiziert die Spieler-States. Wird mit jedem Meilenstein erweitert (Swing, Climb, Hurt, Dead …).</summary>
    public enum PlayerStateId
    {
        Idle,
        Run,
        Jump,
        Fall,
        Swing,
        Climb,
        Dead
    }
}
