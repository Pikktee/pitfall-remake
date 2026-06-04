namespace Pitfall.Player.States
{
    /// <summary>Steht am Boden still. Geht in Run, Jump oder Fall über.</summary>
    public class IdleState : PlayerState
    {
        public IdleState(PlayerStateMachine machine) : base(machine) { }

        public override PlayerStateId Id => PlayerStateId.Idle;

        public override void Tick(float dt)
        {
            if (WantsClimb())
            {
                Machine.Change(PlayerStateId.Climb);
                return;
            }

            if (!Ctx.IsGrounded)
            {
                Machine.Change(PlayerStateId.Fall);
                return;
            }

            if (CanJump())
            {
                Machine.Change(PlayerStateId.Jump);
                return;
            }

            if (Ctx.MoveInput != 0f)
            {
                Machine.Change(PlayerStateId.Run);
            }
        }

        public override void FixedTick(float dt)
        {
            ApplyHorizontalMovement(dt);
        }
    }
}
