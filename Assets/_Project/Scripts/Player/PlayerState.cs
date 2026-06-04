using UnityEngine;

namespace Pitfall.Player
{
    /// <summary>Basisklasse aller Spieler-States.</summary>
    public abstract class PlayerState
    {
        protected readonly PlayerStateMachine Machine;
        protected IPlayerContext Ctx => Machine.Context;

        protected PlayerState(PlayerStateMachine machine)
        {
            Machine = machine;
        }

        public abstract PlayerStateId Id { get; }

        /// <summary>Beim Eintritt in den State (z. B. Sprung-Impuls anwenden).</summary>
        public virtual void Enter() { }

        /// <summary>Beim Verlassen des States.</summary>
        public virtual void Exit() { }

        /// <summary>Logik &amp; Übergänge (Update-Takt).</summary>
        public virtual void Tick(float dt) { }

        /// <summary>Physik (FixedUpdate-Takt).</summary>
        public virtual void FixedTick(float dt) { }

        /// <summary>
        /// Sprung erlaubt? Gepufferter Sprungdruck und innerhalb der Coyote-Time
        /// (am Boden ist TimeSinceGrounded == 0, also immer erfüllt).
        /// </summary>
        protected bool CanJump()
        {
            return Ctx.JumpBuffered && Ctx.TimeSinceGrounded <= Ctx.Config.coyoteTime;
        }

        /// <summary>An einer Leiter und vertikale Eingabe anliegend -> klettern.</summary>
        protected bool WantsClimb()
        {
            return Ctx.ActiveLadder != null && Ctx.ClimbInput != 0f;
        }

        /// <summary>Gemeinsame horizontale Bewegung: am Boden mit Accel/Decel, in der Luft mit Luftkontrolle.</summary>
        protected void ApplyHorizontalMovement(float dt)
        {
            PlayerMovementConfig cfg = Ctx.Config;
            float target = Ctx.MoveInput * cfg.moveSpeed;

            float accel;
            if (Ctx.IsGrounded)
                accel = Mathf.Approximately(target, 0f) ? cfg.groundDecel : cfg.groundAccel;
            else
                accel = cfg.airAccel;

            float newX = MovementMath.ApproachSpeed(Ctx.Velocity.x, target, accel, dt);
            Ctx.SetVelocityX(newX);
        }
    }
}
