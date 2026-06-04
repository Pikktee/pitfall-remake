namespace Pitfall.Player.States
{
    /// <summary>Aufsteigende Sprungphase. Wendet beim Eintritt den Sprung-Impuls an und geht in Fall über, sobald die Aufwärtsbewegung endet.</summary>
    public class JumpState : PlayerState
    {
        public JumpState(PlayerStateMachine machine) : base(machine) { }

        public override PlayerStateId Id => PlayerStateId.Jump;

        public override void Enter()
        {
            Ctx.SetVelocityY(Ctx.Config.jumpForce);
            Ctx.ConsumeJumpBuffer();
        }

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

            if (Ctx.Velocity.y <= 0f)
            {
                Machine.Change(PlayerStateId.Fall);
            }
        }

        public override void FixedTick(float dt)
        {
            ApplyHorizontalMovement(dt);
        }
    }
}
