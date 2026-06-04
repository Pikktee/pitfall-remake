using Pitfall.World;
using UnityEngine;

namespace Pitfall.Player.States
{
    /// <summary>
    /// Lianen-Schwingen: Beim Eintritt wird der Körper kinematisch und ein
    /// <see cref="Pendulum"/> aus aktueller Position/Geschwindigkeit initialisiert.
    /// Pro Physik-Schritt folgt der Spieler dem Pendel; Move-Input pumpt den
    /// Schwung an. Sprungtaste löst den Griff und überträgt die Tangential-
    /// geschwindigkeit (Schwung) auf den dann wieder dynamischen Körper.
    /// </summary>
    public class SwingState : PlayerState
    {
        private IVine _vine;
        private Pendulum _pendulum;

        public SwingState(PlayerStateMachine machine) : base(machine) { }

        public override PlayerStateId Id => PlayerStateId.Swing;

        public override void Enter()
        {
            PlayerMovementConfig cfg = Ctx.Config;
            _vine = Ctx.ActiveVine;

            _pendulum = Pendulum.FromGrab(
                _vine.PivotPosition, Ctx.Position, Ctx.Velocity,
                _vine.Length, cfg.vineMinLength, cfg.swingDamping);

            Ctx.SetBodyKinematic(true);
            // Einen evtl. gepufferten Sprung (vom Heransprung) verwerfen,
            // damit nicht im selben Moment wieder losgelassen wird.
            Ctx.ConsumeJumpBuffer();
        }

        public override void Tick(float dt)
        {
            if (Ctx.JumpBuffered)
                Release(Ctx.Config);
        }

        public override void FixedTick(float dt)
        {
            PlayerMovementConfig cfg = Ctx.Config;
            float pump = Ctx.MoveInput * cfg.swingPumpAccel;
            _pendulum.Step(dt, cfg.vineGravity, pump);
            Ctx.SetPosition(_pendulum.PositionFrom(_vine.PivotPosition));
        }

        private void Release(PlayerMovementConfig cfg)
        {
            Vector2 launch = _pendulum.TangentialVelocity() * cfg.swingReleaseBoost;
            Ctx.ConsumeJumpBuffer();
            Ctx.SetBodyKinematic(false);
            Ctx.SetVelocity(launch);
            Ctx.StartVineCooldown();
            Machine.Change(PlayerStateId.Fall);
        }
    }
}
