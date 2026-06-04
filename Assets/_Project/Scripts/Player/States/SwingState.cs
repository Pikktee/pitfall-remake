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

            // Greifen OHNE Positionssprung: die Seillänge ergibt sich aus dem
            // tatsächlichen Abstand zum Pivot (geklemmt zwischen swingMinLength und
            // Lianenlänge). Der Spieler bleibt exakt dort, wo er gegriffen hat ->
            // kein Teleport ans Seilende und damit kein Erstgriff-Whip.
            _pendulum = Pendulum.FromGrab(
                _vine.PivotPosition, Ctx.Position, Ctx.Velocity,
                _vine.Length, cfg.swingMinLength, cfg.swingDamping);
            _pendulum.MaxAngle = cfg.maxSwingAngle * Mathf.Deg2Rad;

            // Anti-Spike: tangentiale Greif-Geschwindigkeit begrenzen, damit ein
            // schneller Heransprung keinen schlagartig großen Ausschlag erzeugt.
            float maxOmega = cfg.swingMaxGrabSpeed / Mathf.Max(_pendulum.Length, 0.01f);
            _pendulum.AngularVelocity = Mathf.Clamp(_pendulum.AngularVelocity, -maxOmega, maxOmega);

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

        // Anteil der Pump-Stärke beim Bremsen (Eingabe gegen die Bewegung).
        private const float BrakeFactor = 0.6f;
        // Apex-Totzone: nahe ω≈0 wird nicht gepumpt -> keine verschobene Ruhelage,
        // kein Vorzeichen-Flackern am Umkehrpunkt.
        private const float ApexDeadzone = 0.05f;

        public override void FixedTick(float dt)
        {
            PlayerMovementConfig cfg = Ctx.Config;

            // Am Seil hoch/runter klettern: vertikale Eingabe (ClimbInput) verkürzt
            // bzw. verlängert das Seil zwischen swingMinLength und Lianenlänge.
            // ω bleibt unverändert (KEINE Drehimpuls-Erhaltung) -> kein Geschwindig-
            // keits-Spike beim Einholen, vorhersehbares Klettern während des Hängens.
            if (Ctx.ClimbInput != 0f)
            {
                float newLen = _pendulum.Length - Ctx.ClimbInput * cfg.climbOnVineSpeed * dt;
                _pendulum.Length = Mathf.Clamp(newLen, cfg.swingMinLength, _vine.Length);
            }

            // Tarzan-Bogen: ENERGIE-Pumpen statt konstantem Drehmoment.
            //   Eingabe MIT der Bewegung  -> Energie zuführen (Tarzan tritt vor),
            //   Eingabe GEGEN die Bewegung -> bremsen,
            //   am Scheitelpunkt (ω≈0)     -> nichts (keine verschobene Ruhelage,
            //                                  kein Festkleben oben).
            // Eine gehaltene Richtung baut so asymmetrisch einen großen Bogen in
            // diese Richtung auf. Begrenzt unter das Gravitations-Rückstellmoment
            // bei maxSwingAngle -> kein Überschlag, keine Über-Beschleunigung.
            float omega = _pendulum.AngularVelocity;
            float pump = 0f;
            if (Ctx.MoveInput != 0f && Mathf.Abs(omega) > ApexDeadzone)
            {
                bool withMotion = Mathf.Sign(Ctx.MoveInput) == Mathf.Sign(omega);
                float strength = cfg.swingPumpAccel * (withMotion ? 1f : BrakeFactor);
                pump = Mathf.Sign(omega) * (withMotion ? 1f : -1f) * strength;
            }

            // Pump-Begrenzung relativ zur AKTUELLEN Seillänge (sie ändert sich beim Klettern).
            float pumpCap = 0.9f * (cfg.vineGravity / _pendulum.Length)
                            * Mathf.Sin(cfg.maxSwingAngle * Mathf.Deg2Rad);
            pump = Mathf.Clamp(pump, -pumpCap, pumpCap);

            _pendulum.Step(dt, cfg.vineGravity, pump);
            Ctx.SetPosition(_pendulum.PositionFrom(_vine.PivotPosition));
        }

        private void Release(PlayerMovementConfig cfg)
        {
            // Schwung (Tangentialgeschwindigkeit) übertragen + ein kleiner Aufwärts-
            // Schub, damit sich das Loslassen wie ein echter Absprung anfühlt.
            Vector2 launch = _pendulum.TangentialVelocity() * cfg.swingReleaseBoost;
            launch.y += cfg.swingReleaseLift;
            Ctx.ConsumeJumpBuffer();
            Ctx.SetBodyKinematic(false);
            Ctx.SetVelocity(launch);
            Ctx.StartVineCooldown();
            Machine.Change(PlayerStateId.Fall);
        }
    }
}
