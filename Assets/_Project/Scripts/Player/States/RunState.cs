using UnityEngine;

namespace Pitfall.Player.States
{
    /// <summary>Läuft am Boden. Geht in Idle, Jump oder Fall über.</summary>
    public class RunState : PlayerState
    {
        private const float StopSpeedThreshold = 0.05f;

        public RunState(PlayerStateMachine machine) : base(machine) { }

        public override PlayerStateId Id => PlayerStateId.Run;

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

            if (Ctx.MoveInput == 0f && Mathf.Abs(Ctx.Velocity.x) < StopSpeedThreshold)
            {
                Machine.Change(PlayerStateId.Idle);
            }
        }

        public override void FixedTick(float dt)
        {
            ApplyHorizontalMovement(dt);
        }
    }
}
