using Pitfall.World;
using UnityEngine;

namespace Pitfall.Player
{
    /// <summary>
    /// Abstraktion des Spielers, auf der die States arbeiten. Entkoppelt die
    /// State-Logik vom konkreten MonoBehaviour, sodass States mit einem Fake-Context
    /// in EditMode-Tests deterministisch geprüft werden können.
    /// </summary>
    public interface IPlayerContext
    {
        PlayerMovementConfig Config { get; }

        /// <summary>Transform des Spielers (für die Liane, damit das Seil dem interpolierten Spieler folgt).</summary>
        Transform PlayerTransform { get; }

        Vector2 Position { get; }

        Vector2 Velocity { get; }

        /// <summary>Greifbare Liane, die der Spieler gerade berührt (null, wenn keine bzw. während des Regrab-Cooldowns).</summary>
        IVine ActiveVine { get; }

        /// <summary>Vertikale Eingabe (Klettern), bereits auf -1, 0 oder +1 normalisiert.</summary>
        float ClimbInput { get; }

        /// <summary>Leiter, deren Greifzone der Spieler gerade berührt (null, wenn keine).</summary>
        ILadder ActiveLadder { get; }

        /// <summary>True, solange der Boden-Check Bodenkontakt meldet.</summary>
        bool IsGrounded { get; }

        /// <summary>Horizontale Eingabe, bereits auf -1, 0 oder +1 normalisiert.</summary>
        float MoveInput { get; }

        /// <summary>True, wenn innerhalb des Buffer-Fensters ein Sprung gedrückt wurde.</summary>
        bool JumpBuffered { get; }

        /// <summary>True, solange die Sprungtaste gehalten wird (variable Sprunghöhe).</summary>
        bool JumpHeld { get; }

        /// <summary>Sekunden seit dem letzten Bodenkontakt (für Coyote-Time).</summary>
        float TimeSinceGrounded { get; }

        /// <summary>Verbraucht den gepufferten Sprung, damit er nicht doppelt auslöst.</summary>
        void ConsumeJumpBuffer();

        void SetVelocity(Vector2 velocity);
        void SetVelocityX(float x);
        void SetVelocityY(float y);

        /// <summary>Schaltet den Körper kinematisch (Schwingen) bzw. zurück auf dynamisch.</summary>
        void SetBodyKinematic(bool kinematic);

        /// <summary>Setzt die Position direkt (während des Schwingens, Körper ist kinematisch).</summary>
        void SetPosition(Vector2 position);

        /// <summary>Startet die Sperre, die ein sofortiges erneutes Greifen nach dem Loslassen verhindert.</summary>
        void StartVineCooldown();
    }
}
