namespace Pitfall.Player.States
{
    /// <summary>Fällt bzw. läuft über eine Kante. Erlaubt Coyote-/Buffer-Sprung und landet in Idle oder Run.</summary>
    public class FallState : PlayerState
    {
        public FallState(PlayerStateMachine machine) : base(machine) { }

        public override PlayerStateId Id => PlayerStateId.Fall;

        public override void Tick(float dt)
        {
            if (WantsClimb())
            {
                Machine.Change(PlayerStateId.Climb);
                return;
            }

            if (Ctx.ActiveVine != null)
            {
                Machine.Change(PlayerStateId.Swing);
                return;
            }

            // Zuerst Sprung prüfen: deckt Coyote-Sprung (gerade Kante verlassen)
            // und gepufferten Sprung im Landemoment ab.
            if (CanJump())
            {
                Machine.Change(PlayerStateId.Jump);
                return;
            }

            if (Ctx.IsGrounded)
            {
                Machine.Change(Ctx.MoveInput != 0f ? PlayerStateId.Run : PlayerStateId.Idle);
            }
        }

        public override void FixedTick(float dt)
        {
            ApplyHorizontalMovement(dt);
        }
    }
}
