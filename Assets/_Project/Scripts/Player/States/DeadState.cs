namespace Pitfall.Player.States
{
    /// <summary>
    /// Spieler ist tot: keine Eingabe-getriebenen Übergänge mehr. Bleibt aktiv,
    /// bis der Respawn den State von außen zurücksetzt. Stoppt die horizontale
    /// Bewegung; die Gravitation wirkt weiter.
    /// </summary>
    public class DeadState : PlayerState
    {
        public DeadState(PlayerStateMachine machine) : base(machine) { }

        public override PlayerStateId Id => PlayerStateId.Dead;

        public override void FixedTick(float dt)
        {
            Ctx.SetVelocityX(0f);
        }
    }
}
