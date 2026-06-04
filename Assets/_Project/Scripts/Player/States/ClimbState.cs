using Pitfall.World;
using UnityEngine;

namespace Pitfall.Player.States
{
    /// <summary>
    /// Leiter-Klettern: Beim Eintritt wird der Körper kinematisch und auf die
    /// Schachtmitte eingerastet. Vertikale Eingabe bewegt den Spieler zwischen
    /// Unter- und Oberkante. Verlassen durch Sprung (Hop), seitliches Heraustreten
    /// an einem Ende oder Verlassen der Leiterzone (dann fällt der dynamische
    /// Körper). Wie der <see cref="SwingState"/> direkt positioniert (kinematisch),
    /// damit es nicht ruckelt.
    /// </summary>
    public class ClimbState : PlayerState
    {
        private const float EndEpsilon = 0.01f;

        private ILadder _ladder;

        public ClimbState(PlayerStateMachine machine) : base(machine) { }

        public override PlayerStateId Id => PlayerStateId.Climb;

        public override void Enter()
        {
            _ladder = Ctx.ActiveLadder;
            Ctx.SetBodyKinematic(true);
            Ctx.SetVelocity(Vector2.zero);

            if (_ladder != null)
            {
                float y = Mathf.Clamp(Ctx.Position.y, _ladder.BottomY, _ladder.TopY);
                Ctx.SetPosition(new Vector2(_ladder.CenterX, y));
            }
        }

        public override void Tick(float dt)
        {
            // Leiter weg (Zone verlassen/zerstört) -> fallen lassen.
            if (_ladder == null || Ctx.ActiveLadder == null)
            {
                Dismount(PlayerStateId.Fall);
                return;
            }

            PlayerMovementConfig cfg = Ctx.Config;
            bool atTop = Ctx.Position.y >= _ladder.TopY - EndEpsilon;
            bool atBottom = Ctx.Position.y <= _ladder.BottomY + EndEpsilon;

            // Absprung von der Leiter: richtungsgebunden (diagonal). Per Sprungtaste
            // jederzeit; oben zusätzlich per seitlicher Eingabe, weil der Leiterkopf
            // über dem Loch hängt (kein fester Boden zum bloßen Hintreten). So kommt
            // man von oben mit Schwung auf die Plattformen.
            if (Ctx.JumpBuffered || (atTop && Ctx.MoveInput != 0f))
            {
                Ctx.SetBodyKinematic(false);
                Ctx.SetVelocityX(Ctx.MoveInput * cfg.moveSpeed);
                // JumpState.Enter setzt die Aufwärtsgeschwindigkeit und verbraucht den Buffer.
                Machine.Change(PlayerStateId.Jump);
                return;
            }

            // Unten seitlich heraustreten: der Untergrund-Boden trägt direkt.
            if (atBottom && Ctx.MoveInput != 0f)
            {
                Ctx.SetBodyKinematic(false);
                Ctx.SetVelocity(new Vector2(Ctx.MoveInput * cfg.moveSpeed, 0f));
                Machine.Change(PlayerStateId.Run);
            }
        }

        public override void FixedTick(float dt)
        {
            if (_ladder == null)
                return;

            float y = Ctx.Position.y + Ctx.ClimbInput * Ctx.Config.climbSpeed * dt;
            y = Mathf.Clamp(y, _ladder.BottomY, _ladder.TopY);
            Ctx.SetPosition(new Vector2(_ladder.CenterX, y));
        }

        private void Dismount(PlayerStateId next)
        {
            Ctx.SetBodyKinematic(false);
            Machine.Change(next);
        }
    }
}
