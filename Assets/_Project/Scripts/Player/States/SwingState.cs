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

            // Feste Seillänge (= Lianenlänge): der Spieler hängt am Seilende,
            // das Seil schrumpft nicht. ω aus der tangentialen Geschwindigkeit.
            _pendulum = Pendulum.FromGrab(
                _vine.PivotPosition, Ctx.Position, Ctx.Velocity,
                _vine.Length, _vine.Length, cfg.swingDamping);
            _pendulum.MaxAngle = cfg.maxSwingAngle * Mathf.Deg2Rad;

            Ctx.SetBodyKinematic(true);
            Ctx.SetPosition(_pendulum.PositionFrom(_vine.PivotPosition));
            _vine.AttachSwinger(Ctx.PlayerTransform);
            // Einen evtl. gepufferten Sprung (vom Heransprung) verwerfen,
            // damit nicht im selben Moment wieder losgelassen wird.
            Ctx.ConsumeJumpBuffer();
        }

        public override void Exit()
        {
            // Liane schwingt mit der Restgeschwindigkeit eigenständig weiter.
            _vine.ReleaseRope(_pendulum.AngularVelocity);
        }

        public override void Tick(float dt)
        {
            if (Ctx.JumpBuffered)
                Release(Ctx.Config);
        }

        public override void FixedTick(float dt)
        {
            PlayerMovementConfig cfg = Ctx.Config;

            // Pumpen über ein Drehmoment in EINGABERICHTUNG. Im Takt mit dem
            // Schwung (am Umkehrpunkt in die kommende Richtung "lehnen") baut die
            // Amplitude auf; entgegen der Bewegung bremst. Die Stärke wird unter
            // das Gravitations-Rückstellmoment bei maxSwingAngle begrenzt -> der
            // Schwung kann nie am oberen Anschlag festkleben.
            float gravityLimit = (cfg.vineGravity / _vine.Length)
                                 * Mathf.Sin(cfg.maxSwingAngle * Mathf.Deg2Rad);
            float pumpCap = 0.9f * gravityLimit;
            float pump = Mathf.Clamp(Ctx.MoveInput * cfg.swingPumpAccel, -pumpCap, pumpCap);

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
