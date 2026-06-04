using NUnit.Framework;
using Pitfall.Player;
using UnityEngine;

namespace Pitfall.Tests
{
    public class PlayerStateMachineTests
    {
        private FakePlayerContext _ctx;
        private PlayerStateMachine _sm;

        [SetUp]
        public void SetUp()
        {
            var config = ScriptableObject.CreateInstance<PlayerMovementConfig>();
            // Standardwerte aus dem Asset-Default sind ausreichend; coyoteTime > 0.
            _ctx = new FakePlayerContext
            {
                Config = config,
                IsGrounded = true,
                TimeSinceGrounded = 0f,
            };
            _sm = PlayerStateMachine.CreateDefault(_ctx);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_ctx.Config);
        }

        [Test]
        public void StartsInIdle()
        {
            _sm.Start(PlayerStateId.Idle);
            Assert.AreEqual(PlayerStateId.Idle, _sm.CurrentId);
        }

        [Test]
        public void Idle_To_Run_WhenMoveInput()
        {
            _sm.Start(PlayerStateId.Idle);
            _ctx.MoveInput = 1f;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Run, _sm.CurrentId);
        }

        [Test]
        public void Idle_To_Jump_WhenJumpBuffered()
        {
            _sm.Start(PlayerStateId.Idle);
            _ctx.JumpBuffered = true;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Jump, _sm.CurrentId);
        }

        [Test]
        public void Idle_To_Fall_WhenLeavingGround()
        {
            _sm.Start(PlayerStateId.Idle);
            _ctx.IsGrounded = false;
            _ctx.TimeSinceGrounded = 0.5f; // außerhalb der Coyote-Time

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Fall, _sm.CurrentId);
        }

        [Test]
        public void Run_To_Idle_WhenStoppedOnGround()
        {
            _sm.Start(PlayerStateId.Run);
            _ctx.MoveInput = 0f;
            _ctx.Velocity = Vector2.zero;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Idle, _sm.CurrentId);
        }

        [Test]
        public void Run_To_Fall_WhenLeavingGround()
        {
            _sm.Start(PlayerStateId.Run);
            _ctx.MoveInput = 1f;
            _ctx.IsGrounded = false;
            _ctx.TimeSinceGrounded = 0.5f;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Fall, _sm.CurrentId);
        }

        [Test]
        public void Jump_AppliesUpwardImpulse_AndConsumesBuffer_OnEnter()
        {
            _ctx.JumpBuffered = true;
            _sm.Start(PlayerStateId.Idle);

            _sm.Tick(0.016f); // Idle -> Jump (Enter)

            Assert.AreEqual(PlayerStateId.Jump, _sm.CurrentId);
            Assert.AreEqual(_ctx.Config.jumpForce, _ctx.Velocity.y, 0.0001f);
            Assert.IsFalse(_ctx.JumpBuffered);
            Assert.AreEqual(1, _ctx.JumpBufferConsumedCount);
        }

        [Test]
        public void Jump_To_Fall_WhenUpwardMotionEnds()
        {
            _ctx.JumpBuffered = true;
            _sm.Start(PlayerStateId.Idle);
            _sm.Tick(0.016f); // -> Jump, vy = jumpForce

            _ctx.Velocity = new Vector2(0f, 0f); // Scheitelpunkt erreicht
            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Fall, _sm.CurrentId);
        }

        [Test]
        public void Fall_To_Idle_OnLandingWithoutInput()
        {
            _sm.Start(PlayerStateId.Fall);
            _ctx.IsGrounded = true;
            _ctx.TimeSinceGrounded = 0f;
            _ctx.MoveInput = 0f;
            _ctx.JumpBuffered = false;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Idle, _sm.CurrentId);
        }

        [Test]
        public void Fall_To_Run_OnLandingWithInput()
        {
            _sm.Start(PlayerStateId.Fall);
            _ctx.IsGrounded = true;
            _ctx.TimeSinceGrounded = 0f;
            _ctx.MoveInput = -1f;
            _ctx.JumpBuffered = false;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Run, _sm.CurrentId);
        }

        [Test]
        public void Fall_To_Jump_WithCoyoteTime()
        {
            _sm.Start(PlayerStateId.Fall);
            _ctx.IsGrounded = false;
            _ctx.TimeSinceGrounded = _ctx.Config.coyoteTime * 0.5f; // noch im Fenster
            _ctx.JumpBuffered = true;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Jump, _sm.CurrentId);
        }

        [Test]
        public void Fall_StaysFalling_WhenCoyoteTimeExpired()
        {
            _sm.Start(PlayerStateId.Fall);
            _ctx.IsGrounded = false;
            _ctx.TimeSinceGrounded = _ctx.Config.coyoteTime + 0.1f; // Fenster vorbei
            _ctx.JumpBuffered = true;

            _sm.Tick(0.016f);

            Assert.AreEqual(PlayerStateId.Fall, _sm.CurrentId);
        }

        [Test]
        public void StateChanged_EventFires_WithPreviousAndNext()
        {
            _sm.Start(PlayerStateId.Idle);
            PlayerStateId from = PlayerStateId.Idle;
            PlayerStateId to = PlayerStateId.Idle;
            int count = 0;
            _sm.StateChanged += (a, b) => { from = a; to = b; count++; };

            _ctx.MoveInput = 1f;
            _sm.Tick(0.016f);

            Assert.AreEqual(1, count);
            Assert.AreEqual(PlayerStateId.Idle, from);
            Assert.AreEqual(PlayerStateId.Run, to);
        }
    }
}
