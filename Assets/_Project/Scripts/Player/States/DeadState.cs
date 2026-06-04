using UnityEngine;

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

        public override void Enter()
        {
            // Stirbt der Spieler an einer Liane/Leiter, ist der Körper kinematisch.
            // Sofort auf Dynamic zurück und Geschwindigkeit nullen -> der Spieler
            // wird nicht durch eine Rest-Tangentialgeschwindigkeit nach oben
            // geschleudert und fällt sauber zu Boden.
            Ctx.SetBodyKinematic(false);
            Ctx.SetVelocity(Vector2.zero);
        }

        public override void FixedTick(float dt)
        {
            Ctx.SetVelocityX(0f);
        }
    }
}
