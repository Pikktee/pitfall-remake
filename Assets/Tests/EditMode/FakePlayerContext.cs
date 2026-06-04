using Pitfall.Player;
using UnityEngine;

namespace Pitfall.Tests
{
    /// <summary>
    /// Frei setzbarer <see cref="IPlayerContext"/> für deterministische State-Tests
    /// ohne Szene, Rigidbody oder Physik.
    /// </summary>
    public class FakePlayerContext : IPlayerContext
    {
        public PlayerMovementConfig Config { get; set; }
        public Vector2 Velocity { get; set; }
        public bool IsGrounded { get; set; }
        public float MoveInput { get; set; }
        public bool JumpBuffered { get; set; }
        public bool JumpHeld { get; set; }
        public float TimeSinceGrounded { get; set; }

        public int JumpBufferConsumedCount { get; private set; }

        public void ConsumeJumpBuffer()
        {
            JumpBuffered = false;
            JumpBufferConsumedCount++;
        }

        public void SetVelocity(Vector2 velocity) => Velocity = velocity;
        public void SetVelocityX(float x) => Velocity = new Vector2(x, Velocity.y);
        public void SetVelocityY(float y) => Velocity = new Vector2(Velocity.x, y);
    }
}
